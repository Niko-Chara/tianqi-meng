using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Tianqi.Core.Ai;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Client
{
    /// <summary>
    /// 棋盘表现层 + 最小对局循环。
    /// 玩家固定是 1 号，其余由 SimpleAi 驱动。
    /// 进入 Play 自动生成，不需要配场景。
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        private const int Size = 7;
        private const int PlayerId = 1;
        private const int SmallRoundsPerBig = 5;

        // ---- 2.5D 灰盒表现参数 ----

        /// <summary>正交相机俯角（度）。这版定为 35°，留成常量方便调</summary>
        private const float CameraPitch = 35f;

        /// <summary>相机到棋盘中心的距离。正交投影下只影响裁剪，不影响大小</summary>
        private const float CameraDistance = 12f;

        /// <summary>还没进战斗 / 还没适配时的默认正交大小</summary>
        private const float CameraDefaultOrthoSize = 4.8f;

        /// <summary>1 号座位基准偏航角：回正到 0°（水平不偏，俯角不跟着变）</summary>
        private const float SeatYawBase = 0f;

        /// <summary>
        /// 座位视角的偏航角：1 号 0°，2 号 180°（相对 180°），3、4 号按 90° 一档预留。
        /// 这轮只做 1v1，灰盒用 F2 临时切 1/2 号视角。
        /// </summary>
        private static readonly float[] SeatYaws =
        {
            SeatYawBase,
            SeatYawBase + 180f,
            SeatYawBase + 90f,
            SeatYawBase + 270f
        };

        /// <summary>F2 切座位时镜头绕棋盘中心旋转的时长（秒）</summary>
        private const float SeatTurnDuration = 0.5f;

        /// <summary>格子方块边长，格子之间留一条缝</summary>
        private const float CellVisualSize = 0.9f;

        /// <summary>普通格子的顶面高度</summary>
        private const float CellHeight = 0.08f;

        /// <summary>障碍格抬高的高度，明显高于普通格子</summary>
        private const float ObstacleHeight = 0.55f;

        /// <summary>格子顶面那一薄层的厚度</summary>
        private const float CellTopThickness = 0.025f;

        /// <summary>侧面基础压暗系数；方向光还会再叠一层法线明暗，避免侧面完全和顶面一样亮</summary>
        private const float CellBodyShade = 0.72f;

        /// <summary>单位立牌中心站在格子上方的高度</summary>
        private const float UnitCenterHeight = 0.62f;

        /// <summary>朝向条贴在棋盘 XZ 平面上的高度</summary>
        private const float FacingBarY = 0.12f;
        private const float FacingBarWidth = 0.10f;
        private const float FacingBarThickness = 0.045f;
        private const float FacingBarLength = 0.34f;
        private const float FacingBarOffset = 0.38f;

        /// <summary>手牌区左右留给槽位面板 / 开打按钮的宽度</summary>
        private const float HandLeftReserve = 210f;
        private const float HandRightReserve = 200f;

        /// <summary>顶部留给标题、状态、情感面板的高度</summary>
        private const float BattleTopUi = 158f;

        /// <summary>第二区翻页时每页几张</summary>
        private const int SecondZonePageSize = 3;

        /// <summary>展开卡弹层里牌与牌之间的空隙</summary>
        private const float ModalCardGap = 26f;

        private BattleState _state;
        private Combatant _player;
        private Sprite _unitSprite;

        /// <summary>灰盒方块共用的可受光材质，颜色走 MaterialPropertyBlock</summary>
        private Material _boxMaterial;
        private MaterialPropertyBlock _boxBlock;

        /// <summary>棋盘格子顶面（XZ，y = CellHeight），屏幕取格用射线和它求交</summary>
        private static readonly Plane BoardPlane = new Plane(Vector3.up, CellHeight);

        /// <summary>灰盒方块的 _Color 属性</summary>
        private static readonly int BoxColorId = Shader.PropertyToID("_Color");

        /// <summary>棋盘与单位在 XZ 平面上的格子贴图（顶面 + 侧面两块）</summary>
        private readonly Dictionary<int, CellVisual> _cellRenderers = new Dictionary<int, CellVisual>();
        private readonly Dictionary<int, GameObject> _unitObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> _facingObjects = new Dictionary<int, GameObject>();

        /// <summary>灰盒当前相机座位：0 = 1 号座位，1 = 2 号座位。3、4 号参数已留</summary>
        private int _seatIndex;

        /// <summary>当前实际相机偏航角（度）；座位过渡期间是插值中的角度</summary>
        private float _cameraYaw = SeatYawBase;

        /// <summary>座位视角过渡：起点 / 终点 yaw、已用时间和是否正在转</summary>
        private float _seatTurnFrom;
        private float _seatTurnTo;
        private float _seatTurnElapsed;
        private bool _seatTurning;

        /// <summary>最后一次手牌高度，F2 切座位后按它重算相机适配</summary>
        private float _lastHandHeight;

        /// <summary>有自定义立绘的单位，渲染方式跟色块不一样</summary>
        private readonly HashSet<int> _customSprites = new HashSet<int>();
        private readonly HashSet<int> _rangeCells = new HashSet<int>();

        private GridPos _selected = GridPos.Invalid;
        private string _statusLine = "点手牌出牌，点格子定方向，然后按「开打」";
        private string _hintLine = "";

        private int _bigRound = 1;
        private int _smallRound = 1;
        private bool _committing;
        private bool _gameOver;
        private bool _showLog;

        // ------------------------------------------------------------ 准备阶段

        private enum Phase
        {
            Setup,
            Battle
        }

        private const int TotalPoints = 11;

        private Phase _phase = Phase.Setup;
        private CharacterDef[] _roster;
        private int _rosterIndex;
        private readonly int[] _alloc = new int[4];
        private int _pointsLeft = TotalPoints;
        private bool[] _skillPicked = new bool[3];
        private List<PlannedAction> _playerPlan = new List<PlannedAction>();
        private CardDef _pendingCard;

        /// <summary>选中的是手牌里第几张。同名牌靠下标区分，靠引用会同时高亮两张</summary>
        private int _pendingIndex = -1;

        /// <summary>当前选中的牌来自二区。选中后弹层关闭，照常走方向/打出流程</summary>
        private bool _pendingFromSecondZone;

        /// <summary>选中移动牌时，能走到的格子</summary>
        private readonly HashSet<int> _moveCells = new HashSet<int>();

        /// <summary>手牌区里可点的矩形，用来拦掉穿过去点棋盘</summary>
        private readonly List<Rect> _uiBlockers = new List<Rect>();

        /// <summary>圆角矩形贴图缓存，key 是尺寸打包</summary>
        private readonly Dictionary<long, Texture2D> _roundTex = new Dictionary<long, Texture2D>();

        /// <summary>卡框贴图：key 是类别，折叠态 key 直接是类别，展开态加 _full</summary>
        private readonly Dictionary<string, Texture2D> _cardTex = new Dictionary<string, Texture2D>();

        /// <summary>手牌动画：当前横坐标和目标坐标，按牌下标一一对应</summary>
        private readonly List<float> _handAnimX = new List<float>();
        private readonly List<float> _handTargetX = new List<float>();

        /// <summary>选中牌的展开程度：0 折叠，1 整张</summary>
        private float _handOpen;

        /// <summary>最近的结算记录，右上角滚动显示</summary>
        private readonly List<string> _logLines = new List<string>();
        private const int MaxLogLines = 14;

        /// <summary>飘字：伤害、治疗之类的即时反馈</summary>
        private readonly List<FloatText> _floats = new List<FloatText>();

        /// <summary>正在逐行动轮播放结算</summary>
        private bool _resolving;

        /// <summary>跳过这次结算剩下的所有轮</summary>
        private bool _skipResolve;

        /// <summary>只跳过当前这一轮</summary>
        private bool _skipRound;

        /// <summary>当前播到第几个行动轮</summary>
        private int _resolveRound;

        /// <summary>弹反时等玩家点格子定方向的攻击，null 表示没在等</summary>
        private PlannedAction _awaitCounter;

        /// <summary>情感升级正在等玩家从候选里挑牌</summary>
        private bool _dreamPicking;
        private List<CardDef> _dreamOffer;
        private CardDef _dreamChoice;

        /// <summary>第二区翻页面板有没有开着，以及当前第几页</summary>
        private bool _secondZoneOpen;
        private int _secondZonePage;

        /// <summary>选牌后鼠标移动预览方向，像明日方舟那样能转</summary>
        private bool _previewActive;
        private Facing _previewFacing;

        /// <summary>当前行动轮的过程文字</summary>
        private readonly List<string> _roundLines = new List<string>();

        private class FloatText
        {
            public Vector3 World;
            public string Text;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        /// <summary>一格的两块：顶面跟选中/范围颜色，侧面压暗，抬高块才有体积感</summary>
        private class CellVisual
        {
            public MeshRenderer Top;
            public MeshRenderer Body;
        }

        private GUIStyle _labelStyle;
        private GUIStyle _unitStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _logTitleStyle;
        private GUIStyle _logLineStyle;
        private GUIStyle _floatStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _cardNameStyle;
        private GUIStyle _cardGlyphStyle;
        private GUIStyle _cardSubStyle;
        private GUIStyle _tipStyle;
        private GUIStyle _tipTitleStyle;
        private GUIStyle _chipStyle;
        private GUIStyle _cardFaceNameStyle;
        private GUIStyle _cardFaceGlyphStyle;
        private GUIStyle _cardFaceEffectStyle;
        private GUIStyle _cardFaceRangeStyle;

        private static readonly Color[] UnitColors =
        {
            new Color(0.35f, 0.55f, 0.95f),
            new Color(0.90f, 0.42f, 0.42f),
            new Color(0.36f, 0.78f, 0.55f),
            new Color(0.90f, 0.80f, 0.35f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindObjectOfType<BoardView>() != null) return;
            var go = new GameObject("BoardView");
            go.AddComponent<BoardView>();
        }

        private void Start()
        {
            _unitSprite = MakeCircleSprite(256);
            _boxMaterial = CreateBoxMaterial();
            SetupGreyboxLight();

            LoadCardTextures();
            SetupCamera();

            _roster = CharacterLibrary.All();
            _phase = Phase.Setup;
        }

        /// <summary>卡框 PNG 放 Resources/Cards：card_类别.png 是折叠态，card_类别_full.png 是展开态</summary>
        private void LoadCardTextures()
        {
            _cardTex.Clear();

            string[] keys = { "skill", "hand", "positive", "negative", "consumable" };
            for (int i = 0; i < keys.Length; i++)
            {
                _cardTex[keys[i]] = LoadResourceTexture("Cards/card_" + keys[i]);
                _cardTex[keys[i] + "_full"] = LoadResourceTexture("Cards/card_" + keys[i] + "_full");
            }
        }

        /// <summary>贴图导入成 Sprite 时也要能拿出来画</summary>
        private static Texture2D LoadResourceTexture(string path)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex != null) return tex;
            var sprite = Resources.Load<Sprite>(path);
            return sprite != null ? sprite.texture : null;
        }

        /// <summary>准备阶段结束，按选择摆好双方开始对局</summary>
        private void BuildBattle()
        {
            // 灰盒 F2 切座位只在当前对局有效，新局回到 1 号玩家视角
            _seatIndex = 0;
            SetupCamera();

            var template = _roster[_rosterIndex];

            _state = new BattleState(new GridMap(Size, Size));

            var playerDef = new CharacterDef
            {
                Id = template.Id,
                Name = template.Name,
                BaseStats = new Stats(_alloc[0], _alloc[1], _alloc[2], _alloc[3]),
                MoveDistance = template.MoveDistance,
                MoveCards = template.MoveCards,
                BasicAttack = template.BasicAttack,
                SkillPool = template.SkillPool,
                EmotionPool = template.EmotionPool
            };

            _player = new Combatant(1, playerDef)
            {
                Pos = new GridPos(1, 5),
                Facing = Facing.UpRight
            };

            for (int i = 0; i < template.SkillPool.Length && i < _skillPicked.Length; i++)
                if (_skillPicked[i]) _player.Skills.Add(template.SkillPool[i]);

            _state.Add(_player);

            var foeTemplate = _roster[(_rosterIndex + 1) % _roster.Length];
            var foe = new Combatant(2, foeTemplate)
            {
                Pos = new GridPos(5, 1),
                Facing = Facing.DownLeft
            };
            if (foeTemplate.SkillPool.Length > 0) foe.Skills.Add(foeTemplate.SkillPool[0]);
            _state.Add(foe);

            GenerateTerrain(_state, new System.Random());

            ClearBoard();

            foreach (var c in _state.Combatants) c.OnBigRoundStart();

            _bigRound = 1;
            _smallRound = 1;
            _gameOver = false;
            _logLines.Clear();
            _floats.Clear();

            BuildBoard();
            BuildUnits();
            BeginSmallRound();

            _phase = Phase.Battle;
        }

        /// <summary>随机撒几块障碍，避开双方出生点</summary>
        private static void GenerateTerrain(BattleState state, System.Random rng)
        {
            const int wanted = 4;
            int placed = 0;
            int guard = 0;

            while (placed < wanted && guard++ < 200)
            {
                int x = rng.Next(Size);
                int y = rng.Next(Size);
                var p = new GridPos(x, y);

                // 出生点 (1,5) 和 (5,1) 周围留空
                if (Mathf.Abs(x - 1) <= 1 && Mathf.Abs(y - 5) <= 1) continue;
                if (Mathf.Abs(x - 5) <= 1 && Mathf.Abs(y - 1) <= 1) continue;
                if (state.Map.IsBlocked(p)) continue;

                state.Map.SetBlocked(p, true);
                placed++;
            }
        }

        private void ClearBoard()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                child.SetActive(false); // Destroy 要等帧末，先藏起来避免和新棋盘叠一帧
                Destroy(child);
            }

            _unitObjects.Clear();
            _facingObjects.Clear();
            _cellRenderers.Clear();
            _customSprites.Clear();
        }

        // ------------------------------------------------------------ 初始化

        private void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = CameraDefaultOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);

            // 进 Play / 新局时对齐当前座位（新局由 BuildBattle 先把座位归到 1 号）
            _cameraYaw = SeatYaws[_seatIndex % SeatYaws.Length];
            _seatTurnElapsed = 0f;
            _seatTurning = false;

            // 斜俯视：后排座位绕着棋盘转，棋盘中心就是世界原点
            var rot = SeatRotation();
            cam.transform.rotation = rot;
            cam.transform.position = -(rot * Vector3.forward) * CameraDistance;
        }

        /// <summary>
        /// 灰盒方向光：只给素色方块做顶面/侧面明暗和投影，不新增网格、底座或地面。
        /// 灯挂在根节点，不随 ClearBoard 换局被清掉；重复进入时复用同名灯。
        /// </summary>
        private void SetupGreyboxLight()
        {
            var go = GameObject.Find("Greybox Directional Light");
            if (go == null) go = new GameObject("Greybox Directional Light");

            var light = go.GetComponent<Light>();
            if (light == null) light = go.AddComponent<Light>();

            light.type = LightType.Directional;
            light.renderMode = LightRenderMode.ForcePixel; // 低画质档也保底吃到主光
            light.color = new Color(1f, 0.96f, 0.9f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.8f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.2f;

            // 光从前上方偏左打下来：顶面最亮、左侧面次之、正面略暗、右侧面最暗；
            // 障碍阴影落在右后方格子上，厚度和遮挡关系能从棋盘上直接看出来。
            light.transform.rotation = Quaternion.LookRotation(new Vector3(0.65f, -0.75f, 0.3f), Vector3.up);
        }

        /// <summary>按当前实际 yaw 的相机旋转：俯角固定，只绕 Y 转；过渡中也是当前角度</summary>
        private Quaternion SeatRotation()
            => Quaternion.Euler(CameraPitch, _cameraYaw, 0f);

        /// <summary>灰盒验收临时功能：F2 在 1 号 / 2 号座位视角之间切换，以后可删</summary>
        private void ToggleGreyboxSeat()
        {
            _seatIndex = _seatIndex == 0 ? 1 : 0;

            // 不瞬切：从当前 yaw 绕棋盘中心转过去，俯角保持不变
            _seatTurnFrom = _cameraYaw;
            float targetYaw = SeatYaws[_seatIndex % SeatYaws.Length];
            float delta = Mathf.DeltaAngle(_seatTurnFrom, targetYaw);

            // 正好 180° 时定方向：去 2 号顺时针、回 1 号逆时针，来回切不会一直同向转
            if (Mathf.Abs(Mathf.Abs(delta) - 180f) < 0.01f)
                delta = _seatIndex == 1 ? 180f : -180f;

            _seatTurnTo = _seatTurnFrom + delta;
            _seatTurnElapsed = 0f;
            _seatTurning = true;

            ApplySeatView();
        }

        /// <summary>座位过渡：每帧只按当前 yaw 重算相机位置、朝向和适配，不插值相机位置</summary>
        private void TickSeatTurn()
        {
            if (!_seatTurning) return;

            _seatTurnElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_seatTurnElapsed / SeatTurnDuration);
            float eased = t * t * (3f - 2f * t); // 缓入缓出

            _cameraYaw = Mathf.LerpUnclamped(_seatTurnFrom, _seatTurnTo, eased);

            if (t >= 1f)
            {
                // 停到目标座位标准角度，连续切换也不会让 yaw 越积越大
                _cameraYaw = Mathf.Repeat(_seatTurnTo, 360f);
                _seatTurning = false;
            }

            ApplySeatView();
        }

        /// <summary>
        /// 按当前 yaw 摆相机和单位立牌朝向。战斗里按最后的手牌高度重算适配，
        /// 过渡扫过的每个角度都把棋盘收进安全区；结算/选牌等不走 DrawHand 时也照常转。
        /// </summary>
        private void ApplySeatView()
        {
            var cam = Camera.main;
            if (cam == null) return;

            if (_phase == Phase.Battle)
            {
                FitBattleCamera(_lastHandHeight);
            }
            else
            {
                cam.orthographic = true;
                var rot = SeatRotation();
                cam.transform.rotation = rot;
                cam.transform.position = -(rot * Vector3.forward) * CameraDistance;
            }

            FaceUnitsToCamera();
        }

        private static Combatant Spawn(int id, CharacterDef def, int x, int y, Facing facing)
            => new Combatant(id, def) { Pos = new GridPos(x, y), Facing = facing };

        private void BuildBoard()
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var pos = new GridPos(x, y);
                    bool blocked = _state != null && _state.Map.IsBlocked(pos);
                    float height = blocked ? ObstacleHeight : CellHeight;
                    float bodyHeight = height - CellTopThickness;

                    var body = CreateBox(
                        $"cell_body_{x}_{y}",
                        new Vector3(CellVisualSize, bodyHeight, CellVisualSize),
                        World(pos) + Vector3.up * (bodyHeight * 0.5f),
                        Dim(CellColor(pos), CellBodyShade));

                    var top = CreateBox(
                        $"cell_{x}_{y}",
                        new Vector3(CellVisualSize, CellTopThickness, CellVisualSize),
                        World(pos) + Vector3.up * (height - CellTopThickness * 0.5f),
                        CellColor(pos));

                    // 顶面薄片只受影不投影，避免薄片边缘产生细碎阴影；厚度由下面的身体投影
                    top.shadowCastingMode = ShadowCastingMode.Off;

                    _cellRenderers[Key(pos)] = new CellVisual { Top = top, Body = body };
                }
            }
        }

        /// <summary>
        /// 按 Id 尝试加载自定义立绘：Assets/Resources/Units/unit_N.png
        /// 找不到就退回纯色方块
        /// </summary>
        private static Sprite LoadUnitSprite(int id)
        {
            var tex = Resources.Load<Texture2D>($"Units/unit_{id}");
            if (tex == null) return null;

            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                tex.width); // PixelsPerUnit 取图宽，让一张图正好铺满一格
        }

        private void BuildUnits()
        {
            foreach (var c in _state.Combatants)
            {
                var go = new GameObject($"unit_{c.Id}");
                go.transform.SetParent(transform, false);
                go.transform.position = UnitWorld(c.Pos);
                go.transform.localScale = Vector3.one * 0.9f;

                var sr = go.AddComponent<SpriteRenderer>();

                var custom = LoadUnitSprite(c.Id);
                if (custom != null)
                {
                    sr.sprite = custom;
                    sr.color = Color.white;
                    _customSprites.Add(c.Id);
                }
                else
                {
                    sr.sprite = _unitSprite;
                    sr.color = UnitColors[(c.Id - 1) % UnitColors.Length];
                }

                sr.sortingOrder = 2;

                _unitObjects[c.Id] = go;

                // 朝向指示条贴在棋盘 XZ 平面上，不挂在单位下面，免得跟着 billboard 一起立起来
                var dirBar = CreateBox(
                    $"facing_{c.Id}",
                    new Vector3(FacingBarWidth, FacingBarThickness, FacingBarLength),
                    UnitWorld(c.Pos),
                    new Color(1f, 0.95f, 0.55f, 1f));
                dirBar.shadowCastingMode = ShadowCastingMode.Off;

                _facingObjects[c.Id] = dirBar.gameObject;
            }

            SyncUnits();
            FaceUnitsToCamera();
        }

        // ------------------------------------------------------------ 回合流程

        private void BeginSmallRound()
        {
            if (_gameOver) return;

            // AI 用回合数做抖动，这里得把视图的回合数同步给状态
            _state.BigRound = _bigRound;
            _state.SmallRound = _smallRound;

            foreach (var c in _state.Combatants) c.OnSmallRoundStart();

            _playerPlan = new List<PlannedAction>();
            _pendingCard = null;
            _pendingIndex = -1;
            _pendingFromSecondZone = false;
            _handOpen = 0f;
            _handAnimX.Clear();
            _handTargetX.Clear();
            _moveCells.Clear();
            _dreamPicking = false;
            _dreamOffer = null;
            _dreamChoice = null;
            _secondZoneOpen = false;
            _secondZonePage = 0;
            _committing = true;
            _hintLine = "";
            _statusLine = $"大回合 {_bigRound} · 小回合 {_smallRound}：点手牌，点格子定方向，出完点「开打」。Esc 取消选择，右键撤销";
            RefreshCells();
        }

        private void EndSmallRound()
        {
            if (!_committing || _resolving) return;

            _committing = false;
            _pendingCard = null;
            _pendingIndex = -1;
            _pendingFromSecondZone = false;
            _moveCells.Clear();
            _uiBlockers.Clear();
            _previewActive = false;

            // 收 AI 的动作
            var aiQueues = new Dictionary<int, Queue<PlannedAction>>();
            foreach (var c in _state.Combatants)
            {
                if (c.Id == PlayerId || !c.Alive) continue;
                var target = NearestEnemy(c);
                var plan = target == null
                    ? new List<PlannedAction>()
                    : SimpleAi.Plan(_state, c, target);
                aiQueues[c.Id] = new Queue<PlannedAction>(plan);
            }

            StartCoroutine(ResolveSmallRound(new Queue<PlannedAction>(_playerPlan), aiQueues));
        }

        /// <summary>一个行动轮一个行动轮地推进，中间留时间让玩家看清</summary>
        private IEnumerator ResolveSmallRound(Queue<PlannedAction> playerQueue, Dictionary<int, Queue<PlannedAction>> aiQueues)
        {
            _resolving = true;
            _skipResolve = false;
            _rangeCells.Clear();
            RefreshCells();

            int round = 1;
            var summary = new List<string>();
            var pending = new List<PlannedAction>();

            while (!_state.IsOver)
            {
                var actions = new List<PlannedAction>();
                bool extra = false;

                if (pending.Count > 0)
                {
                    // 弹反、放置物触发，单独成一轮
                    actions.AddRange(pending);
                    pending.Clear();
                    extra = true;
                }
                else
                {
                    if (playerQueue.Count > 0) actions.Add(playerQueue.Dequeue());
                    foreach (var q in aiQueues.Values)
                        if (q.Count > 0) actions.Add(q.Dequeue());

                    if (actions.Count == 0)
                    {
                        // 队列空了也要给放置物一次触发机会
                        var late = _state.CheckTriggers(round);
                        if (late.Count == 0) break;
                        pending.AddRange(late);
                        continue;
                    }
                }

                _state.ActionRound = round;

                // 这一轮谁在动，先摆出来
                _resolveRound = round;
                _roundLines.Clear();
                if (extra) _roundLines.Add("额外行动轮");
                _roundLines.Add(DescribeActions(actions));

                var hpBefore = new Dictionary<int, int>();
                foreach (var c in _state.Combatants) hpBefore[c.Id] = c.Hp;

                var starts = CapturePositions();
                var result = ActionRoundResolver.Resolve(_state, actions, round);

                _roundLines.AddRange(result.Log);
                summary.AddRange(result.Log);

                for (int i = 0; i < result.Attacks.Count; i++) PlayHitFx(result.Attacks[i]);
                SpawnDamageFloats(hpBefore);

                // 日志跟着一起走，Tab 面板能看到实时过程
                for (int i = 0; i < result.Log.Count; i++) _logLines.Add(result.Log[i]);
                while (_logLines.Count > MaxLogLines) _logLines.RemoveAt(0);

                SyncUnits(false);
                yield return AnimateMove(starts);
                yield return WaitResolve(0.45f);

                // 弹反由玩家自己定方向；AI 的弹沿用规则给的朝向
                for (int i = 0; i < result.ExtraActions.Count; i++)
                {
                    var ex = result.ExtraActions[i];
                    if (ex.Card == CardLibrary.Counter && ex.Actor != null && ex.Actor.Id == PlayerId)
                    {
                        _awaitCounter = ex;
                        _statusLine = "弹反：点一个格子定方向，Esc 保持原朝向";
                        while (_awaitCounter != null) yield return null;
                    }

                    pending.Add(ex);
                }

                // 放置物触发排到下一轮
                pending.AddRange(_state.CheckTriggers(round));

                round++;
            }

            _resolving = false;
            _roundLines.Clear();

            _statusLine = summary.Count == 0 ? "这一轮没人动" : string.Join("   ·   ", summary.ToArray());
            if (_statusLine.Length > 240) _statusLine = _statusLine.Substring(0, 240) + "…";

            if (!_player.Alive || _state.IsOver)
            {
                _gameOver = true;
                _hintLine = _player.Alive ? "你还活着，赢了" : "你被击倒了";
                RefreshCells();
                yield break;
            }

            // 小回合结束统一处理情感升级选牌。AI 从这里自动领，玩家在这里三选一
            yield return ResolveDreamPicks();

            _smallRound++;
            if (_smallRound > SmallRoundsPerBig)
            {
                _smallRound = 1;
                _bigRound++;
                foreach (var c in _state.Combatants) c.OnBigRoundStart();
                _hintLine = $"进入大回合 {_bigRound}，速度与消耗牌已重置";
            }

            BeginSmallRound();
        }

        /// <summary>
        /// 小回合结束统一处理情感升级。AI 自动领牌；玩家一张一张从三张候选里挑。
        /// 用协程暂停在选牌这一步，选完才进入下一个小回合
        /// </summary>
        private IEnumerator ResolveDreamPicks()
        {
            foreach (var c in _state.Combatants)
            {
                if (c.Id == PlayerId || !c.Alive) continue;

                int guard = 0;
                while (c.PendingEmotionCards > 0 && guard++ < 32)
                {
                    var pick = EmotionDeck.AutoPick(c);
                    if (pick == null) break;
                    AddLogLine($"{c.Def.Name} 领了梦境牌「{pick.Name}」");
                }
            }

            while (_player != null && _player.Alive && _player.PendingEmotionCards > 0)
            {
                var offer = EmotionDeck.BuildOffer(_player);
                if (offer.Count == 0) break;

                _dreamOffer = offer;
                _dreamChoice = null;
                _dreamPicking = true;
                _statusLine = "情感升级：选一张梦境牌";
                while (_dreamChoice == null) yield return null;

                var chosen = _dreamChoice;
                _dreamChoice = null;
                bool claimed = EmotionDeck.TryClaim(_player, offer, chosen);
                _dreamPicking = false;
                _dreamOffer = null;

                if (!claimed) break;
                AddLogLine($"你领了梦境牌「{chosen.Name}」");
                yield return null;
            }
        }

        private void AddLogLine(string line)
        {
            _logLines.Add(line);
            while (_logLines.Count > MaxLogLines) _logLines.RemoveAt(0);
        }

        /// <summary>这一轮谁做了什么，用一句话摆出来</summary>
        private static string DescribeActions(List<PlannedAction> actions)
        {
            var parts = new List<string>();
            for (int i = 0; i < actions.Count; i++)
            {
                var a = actions[i];
                if (a.Card == null) continue;
                parts.Add($"{a.Actor.Def.Name} {a.Card.Name}{FacingArrow(a.Facing)}");
            }

            return string.Join("   ", parts.ToArray());
        }

        private Dictionary<int, Vector3> CapturePositions()
        {
            var starts = new Dictionary<int, Vector3>();
            foreach (var c in _state.Combatants)
                if (_unitObjects.TryGetValue(c.Id, out var go)) starts[c.Id] = go.transform.position;

            return starts;
        }

        private void SpawnDamageFloats(Dictionary<int, int> hpBefore)
        {
            foreach (var c in _state.Combatants)
            {
                if (!hpBefore.TryGetValue(c.Id, out int before)) continue;

                int delta = c.Hp - before;
                if (delta == 0) continue;

                _floats.Add(new FloatText
                {
                    World = UnitWorld(c.Pos) + Vector3.up * 0.45f,
                    Text = delta.ToString(),
                    Life = 1.2f,
                    MaxLife = 1.2f,
                    Color = delta < 0 ? new Color(1f, 0.42f, 0.38f) : new Color(0.45f, 0.95f, 0.55f)
                });
            }
        }

        /// <summary>轮与轮之间的停顿，可以被跳过</summary>
        private IEnumerator WaitResolve(float seconds)
        {
            float t = 0f;

            while (!_skipResolve && !_skipRound && t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }

            _skipRound = false;
        }

        // ------------------------------------------------------------ 输入

        private bool TryPickCellUnderPointer(out GridPos cell)
            => TryPickCell(Input.mousePosition, out cell);

        /// <summary>
        /// 屏幕坐标 → 棋盘格：相机射线与棋盘格子顶面（XZ）求交，再按格子中心取整。
        /// 点击、选牌预览、弹反选方向都走这里，保证是同一个格。
        /// </summary>
        private bool TryPickCell(Vector3 screenPos, out GridPos cell)
        {
            cell = GridPos.Invalid;

            var cam = Camera.main;
            if (cam == null) return false;

            var ray = cam.ScreenPointToRay(screenPos);
            if (!BoardPlane.Raycast(ray, out float distance)) return false;

            var hit = ray.GetPoint(distance);
            int x = Mathf.RoundToInt(hit.x + (Size - 1) * 0.5f);
            int y = Mathf.RoundToInt((Size - 1) * 0.5f - hit.z);
            if (x < 0 || x >= Size || y < 0 || y >= Size) return false;

            cell = new GridPos(x, y);
            return true;
        }

        private void Update()
        {
            TickFloats();

            if (Input.GetKeyDown(KeyCode.Tab)) _showLog = !_showLog;

            // 灰盒验收临时功能：F2 在 1 号 / 2 号座位视角之间切换，以后可删
            if (Input.GetKeyDown(KeyCode.F2)) ToggleGreyboxSeat();

            // 座位切换的镜头过渡放在这些 UI 提前 return 之前继续走
            TickSeatTurn();

            if (_phase != Phase.Battle || _gameOver) return;

            // 情感选牌是强制流程，必须从候选里点一张
            if (_dreamPicking) return;

            // 第二区只是翻页看牌，开着的时候不接棋盘输入
            if (_secondZoneOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) _secondZoneOpen = false;
                return;
            }

            TickHandAnimation();

            // 镜头旋转期间锁住棋盘输入：点格、选牌方向预览、弹反方向，转完自动恢复
            if (_seatTurning) return;

            // 弹反在等玩家定方向：点格子选朝向，Esc 用默认朝向
            if (_awaitCounter != null)
            {
                UpdateCounterPreview();

                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))
                {
                    EndCounterChoice(null);
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    if (TryPickCellUnderPointer(out var cell))
                    {
                        if (cell == _player.Pos)
                        {
                            EndCounterChoice(null); // 点自己脚下 = 用默认朝向
                        }
                        else
                        {
                            int cdx = cell.X - _player.Pos.X;
                            int cdy = cell.Y - _player.Pos.Y;
                            EndCounterChoice(SnapToOrthogonal(cdx, cdy, _player.Facing));
                        }
                    }
                }

                return;
            }

            // 结算播放中：左键或空格跳过当前轮，Esc 跳掉剩下全部
            if (_resolving)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) _skipResolve = true;
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) _skipRound = true;
                return;
            }

            // 选牌的时候跟鼠标预览方向
            UpdateCardPreview();

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                if (_pendingCard != null)
                {
                    ClearPending("已取消选择");
                }
                else if (_playerPlan.Count > 0 && _committing)
                {
                    UndoLastAction();
                }
                return;
            }

            if (!Input.GetMouseButtonDown(0)) return;

            // 手牌和按钮压在屏幕下方，点在它们身上不能穿透到棋盘
            var guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            for (int i = 0; i < _uiBlockers.Count; i++)
                if (_uiBlockers[i].Contains(guiMouse)) return;

            if (!TryPickCellUnderPointer(out var picked)) return;
            OnCellClicked(picked);
        }

        private void OnCellClicked(GridPos pos)
        {
            _selected = pos;
            _rangeCells.Clear();

            var occupant = _state.At(pos);

            if (_pendingCard != null && _committing)
            {
                var card = _pendingCard;

                // 不用选方向的牌只走右下角按钮，棋盘点击不给方向
                if (!CardNeedsDirection(card))
                {
                    _statusLine = $"{card.Name} 不用选方向，点右下角「打出」";
                    RefreshCells();
                    return;
                }

                int ddx = pos.X - _player.Pos.X;
                int ddy = pos.Y - _player.Pos.Y;

                var dir = _player.Facing;
                if (pos != _player.Pos &&
                    Directions.TryFromOffset(ddx, ddy, out var d))
                {
                    dir = d;
                }

                // 移动牌和攻击都只有四个正方向：点到斜角就吸到最近的正方向
                bool moveNeedsSnap = card.Kind == CardKind.Move
                    && !(card.AllowsDiagonalMove || _player.Def.AllowsDiagonalMove)
                    && !Directions.IsOrthogonal(dir);

                bool attackNeedsSnap = CardUsesAttackFacing(card)
                    && !(card.AllowsDiagonalAttack || _player.Def.AllowsDiagonalAttack)
                    && !Directions.IsOrthogonal(dir);

                bool blockNeedsSnap = card.Kind == CardKind.Block && !Directions.IsOrthogonal(dir);

                if (moveNeedsSnap || attackNeedsSnap || blockNeedsSnap)
                    dir = SnapToOrthogonal(ddx, ddy, _player.Facing);

                GridPos? target = null;

                if (card.Kind == CardKind.Move)
                {
                    // 落点按实际方向重新算距离，斜角吸到正方向后也不会偏
                    int dist = Mathf.Max(Mathf.Abs(ddx), Mathf.Abs(ddy));
                    Directions.ToOffset(dir, out int tdx, out int tdy);
                    target = _player.Pos.Offset(tdx * dist, tdy * dist);
                }
                else if (card.Placable != null)
                {
                    target = pos;
                }

                TryPlanPending(dir, target);
            }
            else if (occupant == null)
            {
                _statusLine = $"空格 {pos}";
            }
            else
            {
                _statusLine = $"{occupant.Def.Name}  HP {occupant.Hp}/{occupant.Panel.MaxHp}  攻击伤害 {occupant.EffectiveAttack}  速 {occupant.EffectiveSpeed}  朝向 {occupant.Facing}";

                var cells = AttackResolver.ResolveShape(occupant.Pos, occupant.Facing, occupant.Def.BasicAttack, _state.Map);
                for (int i = 0; i < cells.Count; i++) _rangeCells.Add(Key(cells[i]));
            }

            RefreshCells();
        }

        private void OnCardClicked(CardDef card, int index)
        {
            if (!_committing) return;

            if (_pendingIndex == index && !_pendingFromSecondZone)
            {
                ClearPending("已取消选择");
                return;
            }

            SelectPendingCard(card, index, false);
        }

        /// <summary>选中一张牌。一区用下标高亮；二区下标给 -1，弹层关闭后照常选方向/打出</summary>
        private void SelectPendingCard(CardDef card, int index, bool fromSecondZone)
        {
            if (!_committing || card == null) return;

            _pendingCard = card;
            _pendingIndex = fromSecondZone ? -1 : index;
            _pendingFromSecondZone = fromSecondZone;
            _handOpen = 0f;
            _selected = GridPos.Invalid;
            _rangeCells.Clear();
            RebuildMoveHints(card);

            if (fromSecondZone) _secondZoneOpen = false;

            string label = (fromSecondZone ? "二区牌 " : "") + card.Name;

            if (CardNeedsDirection(card))
            {
                if (card.Kind == CardKind.Move)
                    _statusLine = $"已选 {label}，鼠标移过去调方向，点绿格走过去";
                else if (card.Placable != null)
                    _statusLine = $"已选 {label}，点一个格子放下";
                else if (card.Kind == CardKind.Block)
                    _statusLine = $"已选 {label}，鼠标移过去选朝向，点格子举盾";
                else
                    _statusLine = $"已选 {label}，鼠标移过去预览方向，点格子打出";
            }
            else
            {
                _statusLine = $"已选 {label}，点右下角「打出」";
            }

            RefreshCells();
        }

        /// <summary>把当前选中的牌按这个方向和落点排进去</summary>
        private bool TryPlanPending(Facing dir, GridPos? target = null)
        {
            if (_pendingCard == null || !_committing) return false;

            string name = _pendingCard.Name;

            if (!SimpleAi.AddCard(_playerPlan, _player, _pendingCard, dir, target, _pendingFromSecondZone))
            {
                _statusLine = "打不出：速度不够，或者槽位占满了";
                return false;
            }

            _pendingCard = null;
            _pendingIndex = -1;
            _pendingFromSecondZone = false;
            _handOpen = 0f;
            _moveCells.Clear();

            if (_previewActive)
            {
                _previewActive = false;
                _rangeCells.Clear();
                RestorePlayerFacingBar();
            }

            _statusLine = $"排入 {name}，朝 {dir}，剩余速度 {_player.SpeedLeft}/{_player.EffectiveSpeed}";
            RefreshCells();
            return true;
        }

        private void ClearPending(string why)
        {
            _pendingCard = null;
            _pendingIndex = -1;
            _pendingFromSecondZone = false;
            _handOpen = 0f;
            _moveCells.Clear();

            if (_previewActive)
            {
                _previewActive = false;
                _rangeCells.Clear();
                RestorePlayerFacingBar();
            }

            _statusLine = why;
            RefreshCells();
        }

        /// <summary>撤销最后排入的一张牌</summary>
        private void UndoLastAction()
        {
            if (_playerPlan.Count == 0) return;

            var last = _playerPlan[_playerPlan.Count - 1];
            _playerPlan.RemoveAt(_playerPlan.Count - 1);
            _player.RefundCard(last.Card, last.TakenSlots, last.FromSecondZone);

            ClearPending($"撤销 {last.Card.Name}，速度回到 {_player.SpeedLeft}/{_player.EffectiveSpeed}");
        }

        /// <summary>选中移动牌时点亮能走的格子</summary>
        private void RebuildMoveHints(CardDef card)
        {
            _moveCells.Clear();
            if (card == null || card.Kind != CardKind.Move || _player == null || _state == null) return;

            int steps = Mathf.Max(1, _player.Def.MoveDistance);
            bool diagonalOk = card.AllowsDiagonalMove || _player.Def.AllowsDiagonalMove;

            for (int i = 0; i < 8; i++)
            {
                var facing = (Facing)i;
                if (!diagonalOk && !Directions.IsOrthogonal(facing)) continue;

                Directions.ToOffset(facing, out int dx, out int dy);

                for (int s = 1; s <= steps; s++)
                {
                    var p = _player.Pos.Offset(dx * s, dy * s);
                    if (!_state.Map.IsWalkable(p)) break;
                    if (_state.At(p) != null) break;
                    _moveCells.Add(Key(p));
                }
            }
        }

        // ------------------------------------------------------------ 选牌预览

        /// <summary>
        /// 这张牌要不要先选方向。不要方向的那类（稍息、横扫、增益）走右下角按钮直接打，
        /// 不跟棋盘点击绑在一起
        /// </summary>
        private bool CardNeedsDirection(CardDef card)
        {
            if (card == null) return false;
            if (card.Kind == CardKind.Move || card.Kind == CardKind.Block) return true;
            if (card.Placable != null) return true;
            return CardUsesAttackFacing(card);
        }

        /// <summary>这张牌的方向是「攻击朝向」吗（移动、格挡、放置不算）</summary>
        private bool CardUsesAttackFacing(CardDef card)
        {
            if (card == null) return false;
            if (card.Kind == CardKind.Move || card.Kind == CardKind.Block) return false;
            if (card.Placable != null) return false;

            var profile = card.OwnAttack ?? _player.Def.BasicAttack;
            return profile != null && profile.RequiresFacing && card.UsesFacing;
        }

        /// <summary>
        /// 攻击只有四个正方向。鼠标斜着指过去，取偏移更大的那个轴。
        /// 正斜角时优先沿用当前朝向那一轴，免得预览乱跳
        /// </summary>
        private static Facing SnapToOrthogonal(int dx, int dy, Facing current)
            => Directions.SnapToOrthogonal(dx, dy, current);

        /// <summary>
        /// 选牌后鼠标跟到哪一格，预览就是哪个方向，跟明日方舟拖方向一样。
        /// 攻击类牌点亮这一朝向会打到的格子，移动牌点亮能走的格子
        /// </summary>
        private void UpdateCardPreview()
        {
            if (_pendingCard == null || !_committing || _player == null || _state == null)
            {
                if (_previewActive)
                {
                    _previewActive = false;
                    _rangeCells.Clear();
                    RestorePlayerFacingBar();
                    RefreshCells();
                }
                return;
            }

            Facing dir = _player.Facing;

            int mdx = 0;
            int mdy = 0;
            bool hasCell = false;

            if (TryPickCellUnderPointer(out var cell) && cell != _player.Pos)
            {
                mdx = cell.X - _player.Pos.X;
                mdy = cell.Y - _player.Pos.Y;
                hasCell = true;

                if (Directions.TryFromOffset(mdx, mdy, out var d)) dir = d;
            }

            // 移动牌斜着走不了的话，鼠标斜角也要吸到正方向
            if (_pendingCard.Kind == CardKind.Move
                && !(_pendingCard.AllowsDiagonalMove || _player.Def.AllowsDiagonalMove)
                && !Directions.IsOrthogonal(dir))
            {
                dir = hasCell ? SnapToOrthogonal(mdx, mdy, _player.Facing) : _player.Facing;
            }

            // 攻击只有四个正方向：鼠标斜着指过去就吸到最近的正方向
            if (hasCell
                && CardUsesAttackFacing(_pendingCard)
                && !(_pendingCard.AllowsDiagonalAttack || _player.Def.AllowsDiagonalAttack)
                && !Directions.IsOrthogonal(dir))
            {
                dir = SnapToOrthogonal(mdx, mdy, _player.Facing);
            }

            // 格挡也不能斜着
            if (hasCell && _pendingCard.Kind == CardKind.Block && !Directions.IsOrthogonal(dir))
            {
                dir = SnapToOrthogonal(mdx, mdy, _player.Facing);
            }

            _previewFacing = dir;
            _previewActive = true;

            if (CardNeedsDirection(_pendingCard)) MovePlayerFacingBar(dir);

            _rangeCells.Clear();

            // 攻击类牌才预览覆盖格；稍息、增益、格挡不显示
            bool previewsAttack = _pendingCard.Kind == CardKind.Attack || _pendingCard.OwnAttack != null;
            if (previewsAttack)
            {
                var cells = ActionRoundResolver.PreviewCells(_state, _player, _pendingCard, dir);
                for (int i = 0; i < cells.Count; i++)
                {
                    if (cells[i] == _player.Pos) continue; // 自己脚下不点亮
                    _rangeCells.Add(Key(cells[i]));
                }
            }

            RefreshCells();
        }

        /// <summary>棋盘方向 → 世界 XZ 方向。棋盘 Y 向下，这里的世界 Z 与它反向</summary>
        private static Vector3 FacingWorldDir(Facing facing)
        {
            Directions.ToOffset(facing, out int dx, out int dy);
            return new Vector3(dx, 0f, -dy);
        }

        /// <summary>把某个单位的朝向指示条摆到指定方向，条贴在棋盘 XZ 平面上</summary>
        private void PlaceFacingBar(int id, Facing facing)
        {
            if (!_facingObjects.TryGetValue(id, out var bar)) return;
            if (!_unitObjects.TryGetValue(id, out var unit)) return;

            var dir = FacingWorldDir(facing);
            var cursor = unit.transform.position;

            // 高度固定在盘面上方，只跟着单位的 X/Z 走
            bar.transform.position = new Vector3(cursor.x, FacingBarY, cursor.z) + dir * FacingBarOffset;
            bar.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        private void MovePlayerFacingBar(Facing facing) => PlaceFacingBar(PlayerId, facing);

        private void RestorePlayerFacingBar()
        {
            if (_player == null) return;
            MovePlayerFacingBar(_player.Facing);
        }

        /// <summary>弹反选方向的时候，也把这次弹反的范围画出来</summary>
        private void UpdateCounterPreview()
        {
            if (_awaitCounter == null || _player == null || _state == null) return;

            Facing dir = _awaitCounter.Facing;

            if (TryPickCellUnderPointer(out var cell) && cell != _player.Pos)
            {
                int dx = cell.X - _player.Pos.X;
                int dy = cell.Y - _player.Pos.Y;
                if (Directions.TryFromOffset(dx, dy, out var d)) dir = d;
                if (!Directions.IsOrthogonal(dir)) dir = SnapToOrthogonal(dx, dy, _awaitCounter.Facing);
            }

            _rangeCells.Clear();

            var cells = ActionRoundResolver.PreviewCells(_state, _player, _awaitCounter.Card, dir);
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i] == _player.Pos) continue;
                _rangeCells.Add(Key(cells[i]));
            }

            MovePlayerFacingBar(dir);
            RefreshCells();
        }

        private void EndCounterChoice(Facing? dir)
        {
            if (dir.HasValue && _awaitCounter != null) _awaitCounter.Facing = dir.Value;

            _awaitCounter = null;
            _rangeCells.Clear();
            RestorePlayerFacingBar();
            RefreshCells();
        }

        // ------------------------------------------------------------ 渲染

        /// <summary>单位立牌（自定义立绘或圆形色块）对齐相机朝向，保持正对镜头</summary>
        private void FaceUnitsToCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;

            var rot = cam.transform.rotation;
            foreach (var kv in _unitObjects)
                if (kv.Value != null) kv.Value.transform.rotation = rot;
        }

        private void SyncUnits(bool movePosition = true)
        {
            foreach (var c in _state.Combatants)
            {
                if (!_unitObjects.TryGetValue(c.Id, out var go)) continue;

                if (movePosition) go.transform.position = UnitWorld(c.Pos);

                bool custom = _customSprites.Contains(c.Id);
                go.transform.localScale = Vector3.one * (custom ? 0.92f : (c.Id == PlayerId ? 0.68f : 0.58f));

                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (custom)
                    {
                        sr.color = c.Alive ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.55f);
                    }
                    else
                    {
                        var color = UnitColors[(c.Id - 1) % UnitColors.Length];
                        sr.color = c.Alive ? color : new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 0.45f);
                    }

                    sr.sortingOrder = c.Id == PlayerId ? 3 : 2;
                }

                if (!_facingObjects.TryGetValue(c.Id, out var dirGo)) continue;

                if (!c.Alive)
                {
                    dirGo.SetActive(false);
                    continue;
                }

                dirGo.SetActive(true);
                PlaceFacingBar(c.Id, c.Facing);
            }
        }

        private void RefreshCells()
        {
            foreach (var kv in _cellRenderers)
            {
                int key = kv.Key;
                var p = new GridPos(key % Size, key / Size);

                Color color;
                if (key == Key(_selected)) color = new Color(0.42f, 0.42f, 0.58f);
                else if (_rangeCells.Contains(key)) color = new Color(0.55f, 0.26f, 0.28f);
                else if (_moveCells.Contains(key)) color = new Color(0.22f, 0.40f, 0.32f);
                else color = CellColor(p);

                // 顶面保留原来的格子颜色逻辑；侧面先压暗一层，方向光再叠法线明暗，抬高块更有厚度
                SetBoxColor(kv.Value.Top, color);
                SetBoxColor(kv.Value.Body, Dim(color, CellBodyShade));
            }
        }

        private Color CellColor(GridPos p)
        {
            if (_state != null && _state.Map.IsBlocked(p))
                return new Color(0.26f, 0.21f, 0.18f);

            return (p.X + p.Y) % 2 == 0
                ? new Color(0.15f, 0.15f, 0.19f)
                : new Color(0.12f, 0.12f, 0.16f);
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (_phase == Phase.Setup)
            {
                DrawSetup();
                return;
            }

            GUI.Label(new Rect(16, 10, 1200, 26), "天启：梦之乡 · 棋盘原型", _labelStyle);
            GUI.Label(new Rect(16, 36, 1200, 26), _statusLine, _labelStyle);
            GUI.Label(new Rect(16, 62, 1200, 26),
                $"大回合 {_bigRound} · 小回合 {_smallRound}/5" + (string.IsNullOrEmpty(_hintLine) ? "" : "    " + _hintLine) + "    Tab 看结算日志" +
                $" · 镜头 yaw {_cameraYaw:0}° · 俯角 {CameraPitch:0}°",
                _labelStyle);

            // 灰盒验收临时：键盘焦点/F2 不稳时的鼠标兜底，正式版删
            if (GUI.Button(new Rect(410f, 92f, 132f, 28f), "换视角", _buttonStyle))
                ToggleGreyboxSeat();

            if (_state != null && _player != null) DrawEmotionPanel();

            DrawUnitBars();
            DrawFloats();
            if (_showLog) DrawLog();
            if (_resolving) DrawResolveBanner();

            if (_dreamPicking)
            {
                DrawDreamChoice();
                return;
            }

            if (_secondZoneOpen)
            {
                DrawSecondZone();
                return;
            }

            if (!_gameOver) DrawHand();
            else DrawGameOver();
        }

        /// <summary>左上情感条：等级、正负情感和待选次数</summary>
        private void DrawEmotionPanel()
        {
            var c = _player;
            var rect = new Rect(16f, 92f, 380f, 58f);

            RoundRect(rect, new Color(0.08f, 0.08f, 0.12f, 0.92f), 10);

            GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, 52f, 18f), "情感", _logTitleStyle);

            // 五级小方块
            for (int i = 0; i < c.MaxEmotionLevel; i++)
            {
                var pip = new Rect(rect.x + 52f + i * 16f, rect.y + 8f, 11f, 11f);
                bool lit = i < c.EmotionLevel;
                RoundRect(pip, lit ? new Color(0.95f, 0.78f, 0.47f) : new Color(0.22f, 0.23f, 0.31f), 3);
            }

            GUI.Label(new Rect(rect.x + 140f, rect.y + 4f, 228f, 18f),
                $"等级 {c.EmotionLevel}/{c.MaxEmotionLevel}　　待选 {c.PendingEmotionCards}", _tipStyle);

            float max = Combatant.EmotionThresholds[Combatant.EmotionThresholds.Length - 1];
            DrawEmotionBar(rect.x + 10f, rect.y + 24f, rect.width - 20f, "美梦", c.PositiveEmotion,
                new Color(0.95f, 0.78f, 0.47f), max);
            DrawEmotionBar(rect.x + 10f, rect.y + 39f, rect.width - 20f, "噩梦", c.NegativeEmotion,
                new Color(0.76f, 0.61f, 1f), max);
        }

        private void DrawEmotionBar(float x, float y, float width, string label, int value, Color color, float max)
        {
            GUI.Label(new Rect(x, y - 2f, 66f, 18f), $"{label} {value}", _tipStyle);

            var bar = new Rect(x + 72f, y + 3f, width - 72f, 8f);
            RoundRect(bar, new Color(0.18f, 0.19f, 0.25f, 0.95f), 3);

            float ratio = max > 0f ? Mathf.Clamp01(value / max) : 0f;
            if (ratio > 0f)
                RoundRect(new Rect(bar.x, bar.y, Mathf.Max(4f, bar.width * ratio), bar.height), color, 3);
        }

        /// <summary>结算过程面板：现在是第几行动轮，这一轮发生了什么</summary>
        private void DrawResolveBanner()
        {
            const float w = 560f;
            const int maxLines = 6;

            int shown = Mathf.Min(_roundLines.Count, maxLines);
            float h = 44f + shown * 21f + 24f;

            var rect = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 22f, w, h);
            RoundRect(rect, new Color(0.06f, 0.06f, 0.10f, 0.95f), 12);
            RoundRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, 3f), new Color(0.95f, 0.78f, 0.36f), 2);

            GUI.Label(new Rect(rect.x, rect.y + 10f, w, 24f), $"第 {_resolveRound} 行动轮", _cardNameStyle);

            for (int i = 0; i < shown; i++)
            {
                GUI.Label(new Rect(rect.x + 16f, rect.y + 38f + i * 21f, w - 32f, 22f), _roundLines[i], _tipStyle);
            }

            GUI.Label(new Rect(rect.x, rect.yMax - 22f, w, 18f),
                _awaitCounter != null ? "弹反：点一个格子定方向　　Esc 保持原朝向" : "空格 跳过本轮　　Esc 跳过全部",
                _cardSubStyle);
        }

        /// <summary>选牌弹层的暗底，盖住后面的棋盘和手牌</summary>
        private static void DrawBackdrop()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.76f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>弹层里几张展开卡怎么摆：尽量大，但不超出屏幕</summary>
        private void LayoutModalCards(int count, float centerY, out float h, out float w, out float startX, out float y)
        {
            int n = Mathf.Max(1, count);
            float availW = Screen.width * 0.88f;
            float maxH = Screen.height * 0.56f;

            h = Mathf.Min(maxH, (availW - (n - 1) * ModalCardGap) / (n * 1.4f));
            h = Mathf.Clamp(h, 140f, 420f);
            w = h * 1.4f;

            float totalW = n * w + (n - 1) * ModalCardGap;
            startX = (Screen.width - totalW) * 0.5f;
            y = centerY - h * 0.5f;
        }

        /// <summary>情感升级三选一：点一张牌直接领走，不能跳过</summary>
        private void DrawDreamChoice()
        {
            if (_dreamOffer == null || _dreamOffer.Count == 0) return;

            DrawBackdrop();

            int count = _dreamOffer.Count;
            float h, w, startX, y;
            LayoutModalCards(count, Screen.height * 0.5f + 18f, out h, out w, out startX, out y);

            GUI.Label(new Rect(0f, y - 82f, Screen.width, 36f), "情感升级 · 三选一", _titleStyle);
            GUI.Label(new Rect(0f, y - 46f, Screen.width, 24f),
                $"选一张梦境牌，待选 {_player.PendingEmotionCards}", _chipStyle);

            for (int i = 0; i < count; i++)
            {
                var card = _dreamOffer[i];
                var rect = new Rect(startX + i * (w + ModalCardGap), y, w, h);
                DrawCardFace(rect, card, true, true);

                if (_dreamChoice == null && GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    _dreamChoice = card;
            }

            GUI.Label(new Rect(0f, y + h + 14f, Screen.width, 24f), "点击卡牌选择", _chipStyle);
        }

        /// <summary>第二区翻页：可以像一区一样点选，选完关掉弹层照常出牌</summary>
        private void DrawSecondZone()
        {
            if (_player == null) return;

            DrawBackdrop();

            var cards = _player.SecondZone;
            int pageCount = Mathf.Max(1, (cards.Count + SecondZonePageSize - 1) / SecondZonePageSize);
            int page = Mathf.Clamp(_secondZonePage, 0, pageCount - 1);
            int start = page * SecondZonePageSize;
            int count = Mathf.Min(SecondZonePageSize, cards.Count - start);

            GUI.Label(new Rect(0f, 40f, Screen.width, 36f), "第二区", _titleStyle);
            GUI.Label(new Rect(0f, 78f, Screen.width, 24f),
                $"第 {page + 1}/{pageCount} 页 · 共 {cards.Count} 张", _chipStyle);

            float h = 0f;
            float navY = Screen.height * 0.5f + 80f;

            if (cards.Count == 0)
            {
                GUI.Label(new Rect(0f, Screen.height * 0.5f - 12f, Screen.width, 24f), "第二区是空的", _chipStyle);
            }
            else
            {
                float w, startX, y;
                LayoutModalCards(count, Screen.height * 0.5f, out h, out w, out startX, out y);

                bool picked = false;
                for (int i = 0; i < count; i++)
                {
                    var card = cards[start + i];
                    var rect = new Rect(startX + i * (w + ModalCardGap), y, w, h);
                    DrawCardFace(rect, card, true, true);

                    if (!picked && _committing && GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    {
                        picked = true;
                        SelectPendingCard(card, -1, true);
                    }
                }

                if (picked) return;

                navY = Mathf.Min(y + h + 22f, Screen.height - 56f);
            }

            float center = Screen.width * 0.5f;

            GUI.enabled = page > 0;
            if (GUI.Button(new Rect(center - 250f, navY, 130f, 34f), "上一页", _buttonStyle))
                _secondZonePage = page - 1;
            GUI.enabled = page < pageCount - 1;
            if (GUI.Button(new Rect(center + 120f, navY, 130f, 34f), "下一页", _buttonStyle))
                _secondZonePage = page + 1;
            GUI.enabled = true;

            if (GUI.Button(new Rect(Screen.width - 130f, 34f, 100f, 32f), "关闭", _buttonStyle))
                _secondZoneOpen = false;

            GUI.Label(new Rect(0f, 112f, Screen.width, 22f), "点击一张牌选中；关闭后照常选方向或点「打出」", _chipStyle);
        }

        private void DrawGameOver()
        {
            const float w = 420f;
            const float h = 210f;
            var rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUI.color = new Color(0.05f, 0.05f, 0.07f, 0.95f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(rect.x, rect.y + 44f, w, 40f), _player.Alive ? "胜 利" : "败 北", _titleStyle);

            GUI.Label(new Rect(rect.x, rect.y + 92f, w, 26f),
                _player.Alive ? "对手倒下了" : "你倒下了", _labelStyle);

            GUI.backgroundColor = new Color(0.42f, 0.68f, 0.50f);
            if (GUI.Button(new Rect(rect.x + 110f, rect.y + 138f, 200f, 44f), "再来一局", _buttonStyle))
            {
                BackToSetup();
            }
            GUI.backgroundColor = Color.white;
        }

        private void BackToSetup()
        {
            // 结算协程还在跑的话先掐掉，否则它下一帧会摸到已经清空的 _state
            StopAllCoroutines();
            _resolving = false;
            _skipResolve = false;
            _skipRound = false;
            _awaitCounter = null;
            _roundLines.Clear();

            ClearBoard();
            _state = null;
            _player = null;
            _gameOver = false;
            _committing = false;
            _pendingCard = null;
            _pendingIndex = -1;
            _pendingFromSecondZone = false;
            _dreamPicking = false;
            _dreamOffer = null;
            _dreamChoice = null;
            _secondZoneOpen = false;
            _secondZonePage = 0;
            _bigRound = 1;
            _smallRound = 1;
            _floats.Clear();
            _logLines.Clear();
            _rangeCells.Clear();
            _handOpen = 0f;
            _handAnimX.Clear();
            _handTargetX.Clear();
            _skillPicked = new bool[3];
            System.Array.Clear(_alloc, 0, _alloc.Length);
            _pointsLeft = TotalPoints;
            _phase = Phase.Setup;
        }

        private void DrawSetup()
        {
            float cx = Screen.width * 0.5f;

            GUI.Label(new Rect(cx - 200f, 32f, 400f, 34f), "选择角色", _titleStyle);

            for (int i = 0; i < _roster.Length; i++)
            {
                var rect = new Rect(cx - 210f + i * 220f, 74f, 200f, 52f);
                GUI.backgroundColor = i == _rosterIndex
                    ? new Color(0.92f, 0.76f, 0.40f)
                    : new Color(0.30f, 0.34f, 0.46f);

                if (GUI.Button(rect, $"{_roster[i].Name}    移动 {_roster[i].MoveDistance} 格", _buttonStyle))
                {
                    _rosterIndex = i;
                    _skillPicked = new bool[3];
                }
            }

            GUI.backgroundColor = Color.white;

            GUI.Label(new Rect(cx - 200f, 144f, 400f, 30f), $"加点    剩余 {_pointsLeft} 点", _titleStyle);

            var names = new[] { "力量", "体质", "敏捷", "精神" };
            for (int i = 0; i < 4; i++)
            {
                float y = 182f + i * 42f;

                GUI.Label(new Rect(cx - 190f, y, 100f, 32f), names[i], _labelStyle);
                GUI.Label(new Rect(cx - 60f, y, 50f, 32f), _alloc[i].ToString(), _labelStyle);

                if (GUI.Button(new Rect(cx + 10f, y, 38f, 30f), "-", _buttonStyle) && _alloc[i] > 0)
                {
                    _alloc[i]--;
                    _pointsLeft++;
                }

                if (GUI.Button(new Rect(cx + 58f, y, 38f, 30f), "+", _buttonStyle) && _pointsLeft > 0)
                {
                    _alloc[i]++;
                    _pointsLeft--;
                }
            }

            var preview = Panel.FromStats(new Stats(_alloc[0], _alloc[1], _alloc[2], _alloc[3]));
            GUI.Label(new Rect(cx + 120f, 182f, 260f, 120f),
                $"攻击伤害 {preview.Attack}\n生命 {preview.MaxHp}\n速度 {preview.Speed}", _labelStyle);

            GUI.Label(new Rect(cx - 200f, 356f, 400f, 30f), "选两个技能", _titleStyle);

            var pool = _roster[_rosterIndex].SkillPool;
            for (int i = 0; i < pool.Length; i++)
            {
                var rect = new Rect(cx - 210f + i * 148f, 392f, 138f, 52f);
                GUI.backgroundColor = _skillPicked[i]
                    ? new Color(0.40f, 0.72f, 0.52f)
                    : new Color(0.30f, 0.34f, 0.46f);

                if (GUI.Button(rect, $"{pool[i].Name}\n{pool[i].SpeedCost} 速 · CD {pool[i].Cooldown}", _buttonStyle))
                {
                    _skillPicked[i] = !_skillPicked[i];
                }
            }

            GUI.backgroundColor = Color.white;

            int picked = _skillPicked.Count(x => x);
            bool ready = picked == 2 && _pointsLeft == 0;

            GUI.backgroundColor = ready
                ? new Color(0.42f, 0.74f, 0.50f)
                : new Color(0.34f, 0.34f, 0.40f);

            var hint = picked < 2 ? "还要选两个技能" : (_pointsLeft > 0 ? $"还有 {_pointsLeft} 点没用" : "开始战斗");

            if (GUI.Button(new Rect(cx - 100f, 476f, 200f, 46f), hint, _buttonStyle) && ready)
            {
                BuildBattle();
            }

            GUI.backgroundColor = Color.white;
        }

        private void TickFloats()
        {
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                f.Life -= Time.deltaTime;
                f.World += Vector3.up * (Time.deltaTime * 0.85f);
                if (f.Life <= 0f) _floats.RemoveAt(i);
            }
        }

        private void DrawFloats()
        {
            var cam = Camera.main;
            if (cam == null || _floats.Count == 0) return;

            for (int i = 0; i < _floats.Count; i++)
            {
                var f = _floats[i];
                var screen = cam.WorldToScreenPoint(f.World);
                float alpha = Mathf.Clamp01(f.Life / Mathf.Max(0.01f, f.MaxLife));

                _floatStyle.normal.textColor = new Color(f.Color.r, f.Color.g, f.Color.b, alpha);
                GUI.Label(new Rect(screen.x - 30f, Screen.height - screen.y, 60f, 24f), f.Text, _floatStyle);
            }
        }

        /// <summary>攻击特效：打中画红线，被挡画蓝线</summary>
        private void PlayHitFx(AttackEvent ev)
        {
            var from = UnitWorld(ev.From);
            var to = UnitWorld(ev.To);

            if (from == to) return;

            var color = ev.Blocked
                ? new Color(0.45f, 0.78f, 1f, 0.85f)
                : new Color(1f, 0.52f, 0.36f, 0.9f);

            StartCoroutine(Beam(from, to, color));
        }

        private IEnumerator Beam(Vector3 from, Vector3 to, Color color)
        {
            const float life = 0.26f;

            var go = new GameObject("beam");
            go.transform.SetParent(transform, false);

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startWidth = 0.09f;
            lr.endWidth = 0.03f;
            lr.numCapVertices = 2;
            lr.sortingOrder = 5;

            var shader = Shader.Find("Sprites/Default");
            if (shader != null) lr.material = new Material(shader);

            float t = 0f;
            while (t < life)
            {
                t += Time.deltaTime;
                float a = Mathf.Clamp01(1f - t / life);
                lr.startColor = new Color(color.r, color.g, color.b, color.a * a);
                lr.endColor = new Color(color.r, color.g, color.b, color.a * a);
                yield return null;
            }

            Destroy(go);
        }

        /// <summary>单位位置过渡，避免瞬移</summary>
        private IEnumerator AnimateMove(Dictionary<int, Vector3> starts)
        {
            const float duration = 0.24f;
            float t = 0f;

            var ends = new Dictionary<int, Vector3>();
            foreach (var c in _state.Combatants) ends[c.Id] = UnitWorld(c.Pos);

            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

                foreach (var c in _state.Combatants)
                {
                    if (!_unitObjects.TryGetValue(c.Id, out var go)) continue;
                    if (!starts.TryGetValue(c.Id, out var from)) continue;
                    if (!ends.TryGetValue(c.Id, out var to)) continue;

                    go.transform.position = Vector3.Lerp(from, to, k);

                    // 朝向条跟着本体一起走，别让它留在原地
                    PlaceFacingBar(c.Id, c.Facing);
                }

                yield return null;
            }

            SyncUnits();
        }

        private void DrawLog()
        {
            if (_logLines.Count == 0) return;

            const float w = 360f;
            float x = Screen.width - w - 16f;
            float y = 96f;
            float h = _logLines.Count * 19f + 40f;

            GUI.color = new Color(0.05f, 0.05f, 0.07f, 0.88f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 12f, y + 8f, w - 24f, 20f), "最近结算", _logTitleStyle);

            for (int i = 0; i < _logLines.Count; i++)
            {
                GUI.Label(new Rect(x + 12f, y + 28f + i * 19f, w - 24f, 20f), _logLines[i], _logLineStyle);
            }
        }

        private void DrawUnitBars()
        {
            var cam = Camera.main;
            if (cam == null || _state == null) return;

            foreach (var c in _state.Combatants)
            {
                // 血条跟着单位当前的实际位置走，移动动画过程中别提前跳到终点
                var anchor = _unitObjects.TryGetValue(c.Id, out var unitGo)
                    ? unitGo.transform.position
                    : UnitWorld(c.Pos);

                var screen = cam.WorldToScreenPoint(anchor + new Vector3(0f, 0.55f, 0f));
                float x = screen.x - 26f;
                float y = Screen.height - screen.y;

                GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.95f);
                GUI.DrawTexture(new Rect(x, y, 52, 7), Texture2D.whiteTexture);

                float ratio = Mathf.Clamp01((float)c.Hp / Mathf.Max(1, c.Panel.MaxHp));
                GUI.color = c.Alive
                    ? Color.Lerp(new Color(0.9f, 0.35f, 0.3f), new Color(0.4f, 0.85f, 0.5f), ratio)
                    : new Color(0.35f, 0.35f, 0.35f);
                GUI.DrawTexture(new Rect(x + 1, y + 1, 50f * ratio, 5), Texture2D.whiteTexture);

                // 护盾另画一条，压在血条上面
                if (c.Shield > 0)
                {
                    float shieldRatio = Mathf.Clamp01(c.Shield / 20f);
                    GUI.color = new Color(0.35f, 0.68f, 1f);
                    GUI.DrawTexture(new Rect(x, y - 6f, 52f * shieldRatio, 4), Texture2D.whiteTexture);
                }

                GUI.color = Color.white;
                GUI.Label(new Rect(x - 12f, y + 8f, 76f, 16f), $"{c.Def.Name} {c.Hp}", _unitStyle);
            }
        }

        private void DrawHand()
        {
            _uiBlockers.Clear();
            if (_player == null) return;

            if (!_committing || !_player.Alive) return;

            int count = _player.Hand.Count;
            float avail = Screen.width - HandLeftReserve - HandRightReserve;

            int layoutSel = _pendingIndex;
            if (layoutSel < 0 || layoutSel >= count) layoutSel = -1;

            float h, w, fullW;
            var targets = new float[count];
            ComputeHandLayout(count, avail, layoutSel, out h, out w, out fullW, targets);

            // 目标横坐标同步给 Update 里的平滑动画；数量变了就直接贴过去
            if (_handAnimX.Count != count || _handTargetX.Count != count)
            {
                _handAnimX.Clear();
                _handTargetX.Clear();
                for (int i = 0; i < count; i++)
                {
                    _handAnimX.Add(targets[i]);
                    _handTargetX.Add(targets[i]);
                }
            }
            else
            {
                for (int i = 0; i < count; i++) _handTargetX[i] = targets[i];
            }

            float y = Screen.height - 16f - h;
            _lastHandHeight = h;

            // 手牌变高后把棋盘收进手牌上方
            FitBattleCamera(h);

            // 重叠时右边的牌压住左边的牌，点中谁按最上面那张算
            var mouse = Event.current.mousePosition;
            int hovered = -1;
            for (int i = count - 1; i >= 0; i--)
            {
                float cw = i == layoutSel ? w + (fullW - w) * _handOpen : w;
                if (new Rect(_handAnimX[i], y, cw, h).Contains(mouse))
                {
                    hovered = i;
                    break;
                }
            }

            var slotRect = new Rect(16f, y + h * 0.5f - 60f, 178f, 120f);
            _uiBlockers.Add(slotRect);
            DrawSlotPanel(slotRect);

            DrawPlanStrip(y - 34f);

            for (int i = 0; i < count; i++)
            {
                var card = _player.Hand[i];
                float x = _handAnimX[i];
                bool selected = i == layoutSel;

                if (selected && _handOpen > 0f)
                {
                    float visibleW = w + (fullW - w) * _handOpen;
                    GUI.BeginGroup(new Rect(x, y, visibleW, h));
                    DrawCardFace(new Rect(0f, 0f, fullW, h), card, true);
                    GUI.EndGroup();
                    _uiBlockers.Add(new Rect(x, y, visibleW, h));
                }
                else
                {
                    DrawCardFace(new Rect(x, y, w, h), card, false);
                    _uiBlockers.Add(new Rect(x, y, w, h));
                }

                if (i == hovered && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    OnCardClicked(card, i);
                    Event.current.Use();
                }
            }

            bool canFire = _pendingCard == null;
            var fireRect = new Rect(Screen.width - 16f - 176f, y + h * 0.5f - 30f, 176f, 58f);
            _uiBlockers.Add(fireRect);

            // 不选方向的牌（稍息、横扫、增益）用按钮直接打，不跟棋盘点击绑死。
            // 这是占位按钮，以后换成正式卡牌交互
            if (_pendingCard != null && !CardNeedsDirection(_pendingCard))
            {
                var playRect = new Rect(fireRect.x, fireRect.y - 42f, 176f, 34f);
                _uiBlockers.Add(playRect);

                GUI.backgroundColor = new Color(0.52f, 0.42f, 0.74f);
                if (GUI.Button(playRect, "打出 " + _pendingCard.Name, _buttonStyle))
                    TryPlanPending(_player.Facing, null);
                GUI.backgroundColor = Color.white;
            }

            GUI.backgroundColor = canFire
                ? new Color(0.40f, 0.62f, 0.44f)
                : new Color(0.26f, 0.28f, 0.26f);

            if (GUI.Button(fireRect, "开 打", _buttonStyle) && canFire) EndSmallRound();
            GUI.backgroundColor = Color.white;

            if (_playerPlan.Count > 0)
            {
                var undoRect = new Rect(fireRect.x, fireRect.y + 64f, 176f, 28f);
                _uiBlockers.Add(undoRect);

                if (GUI.Button(undoRect, "撤销最后一张", _chipStyle)) UndoLastAction();
            }
            else if (_pendingCard != null)
            {
                GUI.Label(new Rect(fireRect.x - 4f, fireRect.y + 64f, 184f, 28f),
                    CardNeedsDirection(_pendingCard) ? "点格子定方向" : "点上面「打出」", _chipStyle);
            }

            DrawSelectedCardPreview();
        }

        /// <summary>
        /// 选中的牌在屏幕右上角显示完整放大卡面，和左上情感面板顶边对齐。
        /// 不进 _uiBlockers，不挡点格；Tab 看日志时让开。
        /// </summary>
        private void DrawSelectedCardPreview()
        {
            if (_showLog || _pendingCard == null) return;

            float h = Mathf.Clamp(Screen.height * 0.304f, 288f, 576f);
            float w = Mathf.Round(h * 1.4f);
            float x = Mathf.Max(16f, Screen.width - 18f - w);
            var rect = new Rect(x, 92f, w, h);

            // 轻微阴影，和棋盘分开
            RoundRect(new Rect(rect.x + 8f, rect.y + 8f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.32f), 18);
            DrawCardFace(rect, _pendingCard, true, true);
        }

        /// <summary>
        /// 手牌布局：平时互相重叠 10%；选中一张时它占整张宽，其余牌为它让位。
        /// 牌数多放不下时先加重重叠，还不够才把整手牌缩小。
        /// </summary>
        private void ComputeHandLayout(int count, float avail, int sel,
            out float h, out float w, out float fullW, float[] xs)
        {
            h = Mathf.Clamp(Screen.height * 0.26f, 150f, 520f);
            w = 0f;
            fullW = 0f;

            for (int attempt = 0; attempt < 24; attempt++)
            {
                w = Mathf.Round(h * 0.70f);
                fullW = w * 2f;

                float restStep = w * 0.90f;
                if (count > 1 && w + (count - 1) * restStep > avail)
                    restStep = Mathf.Max(w * 0.15f, (avail - w) / (count - 1));

                bool fits = true;
                var trial = new float[count];

                if (sel >= 0 && sel < count)
                {
                    int left = sel;
                    int right = count - 1 - sel;
                    int cW = (left > 0 ? 1 : 0) + (right > 0 ? 1 : 0);
                    int cStep = Mathf.Max(0, count - 1 - cW);
                    float fixedW = fullW + cW * w;

                    float selStep = restStep;
                    if (cStep > 0)
                        selStep = Mathf.Clamp((avail - fixedW) / cStep, w * 0.15f, restStep);

                    float leftSpan = left > 0 ? w + (left - 1) * selStep : 0f;
                    float rightSpan = right > 0 ? w + (right - 1) * selStep : 0f;
                    float total = leftSpan + fullW + rightSpan;

                    if (total > avail + 0.5f) fits = false;

                    float startX = HandLeftReserve + (avail - total) * 0.5f;
                    for (int i = 0; i < count; i++)
                    {
                        if (i < sel) trial[i] = startX + i * selStep;
                        else if (i == sel) trial[i] = startX + leftSpan;
                        else trial[i] = startX + leftSpan + fullW + (i - sel - 1) * selStep;
                    }
                }
                else
                {
                    float total = count > 0 ? w + Mathf.Max(0, count - 1) * restStep : 0f;
                    if (total > avail + 0.5f) fits = false;

                    float startX = HandLeftReserve + (avail - total) * 0.5f;
                    for (int i = 0; i < count; i++) trial[i] = startX + i * restStep;
                }

                if (fits || h <= 96f || attempt == 23)
                {
                    for (int i = 0; i < count && i < xs.Length; i++) xs[i] = trial[i];
                    return;
                }

                h *= 0.92f;
                if (h < 96f) h = 96f;
            }
        }

        /// <summary>
        /// 跟着手牌高度把棋盘收进顶部 UI 和手牌之间。
        /// 相机是斜俯视，用相机自身的右/上轴算棋盘投影范围，再摆位置和正交大小，
        /// 不假设屏幕横纵轴等于棋盘横纵轴。
        /// </summary>
        private void FitBattleCamera(float h)
        {
            var cam = Camera.main;
            if (cam == null) return;

            var rot = SeatRotation();
            cam.orthographic = true;
            cam.transform.rotation = rot;

            float H = Screen.height;
            float handTop = 16f + h;
            float boardBottom = handTop + 40f; // 给「已排」条留位置
            float regionHeight = Mathf.Max(120f, H - BattleTopUi - boardBottom);
            float regionCenterFromBottom = (boardBottom + (H - BattleTopUi)) * 0.5f;

            // 旋转期间固定使用整圈 yaw 的最大投影尺寸：正交大小不随 yaw 变化，
            // 避免每帧重新适配导致转动时上下抖动
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;
            float half = Size * 0.5f;
            float halfBlock = ObstacleHeight * 0.5f;
            float sinPitch = Mathf.Sin(CameraPitch * Mathf.Deg2Rad);
            float cosPitch = Mathf.Cos(CameraPitch * Mathf.Deg2Rad);
            float boardHalfW = Mathf.Sqrt(2f) * half;
            float boardHalfH = Mathf.Sqrt(2f) * sinPitch * half + cosPitch * halfBlock;

            const float margin = 18f;
            float availW = Mathf.Max(160f, Screen.width - margin * 2f);
            float availH = Mathf.Max(80f, regionHeight - margin * 2f);
            float pixelsPerUnit = Mathf.Min(
                availH / (2f * boardHalfH),
                availW / (2f * boardHalfW));
            if (pixelsPerUnit <= 0f) pixelsPerUnit = 1f;

            cam.orthographicSize = H / (2f * pixelsPerUnit);

            // 把棋盘视觉中心摆在顶部 UI 和手牌之间的区域中心；横向区域是整屏，已经在屏幕中心
            Vector3 boardCenter = Vector3.up * halfBlock;
            float offsetRight = 0f;
            float offsetUp = (regionCenterFromBottom - H * 0.5f) / pixelsPerUnit;

            cam.transform.position = boardCenter
                - rot * Vector3.forward * CameraDistance
                - right * offsetRight
                - up * offsetUp;
        }

        /// <summary>手牌位置和选中牌展开程度平滑过渡</summary>
        private void TickHandAnimation()
        {
            if (_player == null)
            {
                _handOpen = 0f;
                return;
            }

            bool hasSel = _pendingIndex >= 0 && _pendingIndex < _player.Hand.Count;
            _handOpen = Mathf.MoveTowards(_handOpen, hasSel ? 1f : 0f, Time.deltaTime * 9f);

            if (_handAnimX.Count != _handTargetX.Count) return;

            float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
            for (int i = 0; i < _handAnimX.Count; i++)
                _handAnimX[i] = Mathf.Lerp(_handAnimX[i], _handTargetX[i], k);
        }

        // ------------------------------------------------------------ 卡牌绘制

        private void DrawCardFace(Rect rect, CardDef card, bool open, bool bright = false)
        {
            bool affordable = _player.CanPaySpeed(card.SpeedCost);
            bool fits = TryPreviewPattern(_player, card, out var taken);
            bool playable = affordable && fits;

            string key = CardFrameKey(card);
            Texture2D tex;
            if (!_cardTex.TryGetValue(open ? key + "_full" : key, out tex) || tex == null)
            {
                DrawCardFallback(rect, card);
                return;
            }

            float s = rect.height / 2000f;
            bool lit = playable || bright;
            float k = lit ? 1f : 0.55f;
            Color accent = CardFrameColor(key);

            GUI.color = lit ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f);
            GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;

            // 牌型圆
            var glyphRect = CardRect(rect, s, 120f, 140f, 160f, 160f);
            _cardFaceGlyphStyle.fontSize = Mathf.Max(7, Mathf.RoundToInt(110f * s));
            _cardFaceGlyphStyle.normal.textColor = Dim(accent, k);
            GUI.Label(glyphRect, GlyphOf(card), _cardFaceGlyphStyle);

            // 名字条：字多了自动缩，不硬挤
            var nameRect = CardRect(rect, s, 350f, 130f, 700f, 180f);
            int nameFont = Mathf.Max(7, Mathf.RoundToInt(120f * s));
            float nameWidth = 700f * s - 6f;
            _cardFaceNameStyle.wordWrap = false;
            while (nameFont > 6)
            {
                _cardFaceNameStyle.fontSize = nameFont;
                if (_cardFaceNameStyle.CalcSize(new GUIContent(card.Name)).x <= nameWidth) break;
                nameFont--;
            }
            _cardFaceNameStyle.normal.textColor = Dim(new Color(0.96f, 0.97f, 1f), k);
            GUI.Label(nameRect, card.Name, _cardFaceNameStyle);

            // 速度圆
            var speedRect = CardRect(rect, s, 1110f, 135f, 170f, 170f);
            _cardFaceGlyphStyle.fontSize = Mathf.Max(7, Mathf.RoundToInt(100f * s));
            _cardFaceGlyphStyle.normal.textColor = Dim(accent, k);
            GUI.Label(speedRect, card.SpeedCost.ToString(), _cardFaceGlyphStyle);

            // 槽位点亮
            for (int i = 0; i < 4; i++)
            {
                if ((taken & (SlotMask)(1 << i)) == 0) continue;
                var pip = CardRect(rect, s, 514f + i * 100f, 1684f, 72f, 72f);
                RoundRect(pip, Dim(accent, k), Mathf.Max(1, Mathf.RoundToInt(12f * s)));
            }

            if (!open) return;

            // 展开态的右半是一个统一信息区：有攻击范围就画在顶部，效果文字跟着往下走
            var profile = CardAttackProfile(card);
            float contentTop = 180f;

            if (profile != null)
                contentTop = DrawAttackRangeGrid(rect, s, profile, accent, k, contentTop);

            bool hasPlacable = card.Placable != null;
            float contentBottom = hasPlacable ? 1630f : 1840f;

            if (contentBottom > contentTop + 16f)
            {
                var lines = DescribeCard(card);
                var effectRect = CardRect(rect, s, 1570f, contentTop, 1060f, contentBottom - contentTop);
                _cardFaceEffectStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(96f * s), 7, 18);
                _cardFaceEffectStyle.normal.textColor = Dim(new Color(0.88f, 0.92f, 1f), k);
                GUI.Label(effectRect, string.Join("\n", lines.ToArray()), _cardFaceEffectStyle);
            }

            if (hasPlacable)
            {
                var place = CardRect(rect, s, 1570f, 1660f, 520f, 190f);
                var trigger = CardRect(rect, s, 2110f, 1660f, 520f, 190f);
                DrawRangePlate(place, $"放置 {card.Placable.PlaceRange} 格", accent, k, s);
                DrawRangePlate(trigger, $"触发 {card.Placable.TriggerRange} 格", accent, k, s);
            }
        }

        /// <summary>在右半统一信息区里画攻击范围格；返回下面内容的顶部（卡面坐标）</summary>
        private float DrawAttackRangeGrid(Rect rect, float s, AttackProfile profile, Color accent, float k, float top)
        {
            var cells = new HashSet<GridPos>();
            cells.Add(new GridPos(0, 0));
            int n = 1;

            switch (profile.Shape)
            {
                case ShapeKind.Forward:
                    n = Mathf.Max(1, profile.Distance);
                    for (int d = 1; d <= profile.Distance; d++) cells.Add(new GridPos(0, -d));
                    break;

                case ShapeKind.Around:
                    n = Mathf.Max(1, profile.Distance);
                    for (int y = -n; y <= n; y++)
                        for (int x = -n; x <= n; x++) cells.Add(new GridPos(x, y));
                    break;

                case ShapeKind.Custom:
                    n = 1;
                    if (profile.Pattern != null)
                    {
                        foreach (var p in profile.Pattern)
                        {
                            cells.Add(p);
                            n = Mathf.Max(n, Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Y)));
                        }
                    }
                    break;
            }

            int side = n * 2 + 1;
            float cell = Mathf.Min(140f, 1040f / side);
            float grid = side * cell;
            float x0 = 2100f - grid * 0.5f;
            float y0 = top;

            // 亮格
            Color cellColor = new Color(accent.r, accent.g, accent.b, 0.32f * k);
            GUI.color = cellColor;
            foreach (var p in cells)
            {
                float cx = x0 + (p.X + n) * cell + 2f;
                float cy = y0 + (p.Y + n) * cell + 2f;
                GUI.DrawTexture(CardRect(rect, s, cx, cy, cell - 4f, cell - 4f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;

            // 格子线，至少 1 像素
            float lineCard = Mathf.Max(8f, 1.2f / s);
            GUI.color = Dim(accent, k * 0.9f);
            for (int i = 0; i <= side; i++)
            {
                float lx = x0 + i * cell - lineCard * 0.5f;
                GUI.DrawTexture(CardRect(rect, s, lx, y0, lineCard, grid), Texture2D.whiteTexture);
                float ly = y0 + i * cell - lineCard * 0.5f;
                GUI.DrawTexture(CardRect(rect, s, x0, ly, grid, lineCard), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;

            // 源点
            if (cells.Contains(new GridPos(0, 0)))
            {
                float mx = x0 + (n + 0.5f) * cell;
                float my = y0 + (n + 0.5f) * cell;
                float mr = Mathf.Max(2f, cell * 0.14f);
                GUI.color = new Color(1f, 1f, 1f, 0.92f * k);
                GUI.DrawTexture(CardRect(rect, s, mx - mr, my - mr, mr * 2f, mr * 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            return y0 + grid + 40f;
        }

        private void DrawRangePlate(Rect r, string text, Color accent, float k, float s)
        {
            float radius = Mathf.Max(1f, 30f * s);
            RoundRect(r, Dim(accent, k * 0.85f), Mathf.Max(1, Mathf.RoundToInt(radius)));
            var inner = new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f);
            RoundRect(inner, new Color(0.04f, 0.07f, 0.11f, 0.96f), Mathf.Max(1, Mathf.RoundToInt(radius) - 1));

            _cardFaceRangeStyle.fontSize = Mathf.Max(6, Mathf.RoundToInt(86f * s));
            _cardFaceRangeStyle.normal.textColor = Dim(new Color(0.90f, 0.95f, 1f), k);
            GUI.Label(r, text, _cardFaceRangeStyle);
        }

        /// <summary>卡框图丢了也别让手牌消失，退回纯色卡面</summary>
        private void DrawCardFallback(Rect rect, CardDef card)
        {
            bool affordable = _player.CanPaySpeed(card.SpeedCost);
            bool fits = TryPreviewPattern(_player, card, out var taken);
            bool playable = affordable && fits;

            float dim = playable ? 1f : 0.45f;
            var kind = KindColor(card.Kind);

            RoundRect(rect, new Color(0.20f, 0.21f, 0.28f), 12);

            var inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            RoundRect(inner, Dim(new Color(0.14f, 0.15f, 0.20f), dim), 10);

            float bh = Mathf.Round(inner.height * 0.40f);
            var banner = new Rect(inner.x + 4f, inner.y + 4f, inner.width - 8f, bh);
            RoundRect(banner, Dim(kind, dim), 8);

            GUI.color = new Color(1f, 1f, 1f, playable ? 1f : 0.55f);
            GUI.Label(banner, GlyphOf(card), _cardGlyphStyle);
            GUI.color = Color.white;

            GUI.color = new Color(0.94f, 0.94f, 1f, playable ? 1f : 0.5f);
            GUI.Label(new Rect(inner.x + 4f, banner.yMax + 2f, inner.width - 8f, 22f), card.Name, _cardNameStyle);

            GUI.color = new Color(0.74f, 0.76f, 0.86f, playable ? 1f : 0.4f);
            GUI.Label(new Rect(inner.x + 4f, banner.yMax + 24f, inner.width - 8f, 34f), ShortLine(card), _cardSubStyle);
            GUI.color = Color.white;

            float bottom = inner.yMax - 22f;
            GUI.color = new Color(0.74f, 0.76f, 0.86f, playable ? 1f : 0.4f);
            GUI.Label(new Rect(inner.x + 6f, bottom, 38f, 18f), $"{card.SpeedCost}速", _cardSubStyle);
            GUI.color = Color.white;

            var pipArea = new Rect(inner.xMax - 10f - 44f, bottom + 4f, 44f, 12f);
            DrawSlotPips(pipArea, card, taken, dim);

            if (!playable) RoundRect(inner, new Color(0.04f, 0.04f, 0.06f, 0.45f), 10);
        }

        private static string CardFrameKey(CardDef card)
        {
            if (card.Emotion == EmotionTag.Positive) return "positive";
            if (card.Emotion == EmotionTag.Negative) return "negative";
            if (card.Kind == CardKind.Consumable) return "consumable";
            if (card.Kind == CardKind.Skill) return "skill";
            return "hand";
        }

        private static Color CardFrameColor(string key)
        {
            switch (key)
            {
                case "skill": return new Color(0.62f, 0.82f, 0.89f);
                case "positive": return new Color(0.95f, 0.78f, 0.47f);
                case "negative": return new Color(0.76f, 0.61f, 1f);
                case "consumable": return new Color(0.35f, 0.84f, 0.66f);
                default: return new Color(0.77f, 0.80f, 0.84f);
            }
        }

        private static Rect CardRect(Rect card, float s, float x, float y, float w, float h)
            => new Rect(card.x + x * s, card.y + y * s, w * s, h * s);

        /// <summary>选中后展开的整张牌：左边对齐原位置，右边不压到按钮列</summary>
        private Rect OpenCardRect(float startX, float y, float w, float h, float gap, int index)
        {
            float fullW = Mathf.Round(h * 1.4f);
            float fullX = startX + index * (w + gap);
            float maxRight = Screen.width - 16f - 176f - 8f;
            if (fullX + fullW > maxRight) fullX = maxRight - fullW;
            if (fullX < 16f) fullX = 16f;
            return new Rect(fullX, y - 14f, fullW, h);
        }

        /// <summary>卡面中间那行短说明</summary>
        private string ShortLine(CardDef card)
        {
            if (card.Kind == CardKind.Skill && card.OwnAttack == null)
            {
                if (card.SelfStatus != null) return "增益";
                if (card.Placable != null) return "放置";
                if (card.ChargesOnAttack) return "冲锋";
            }

            switch (card.Kind)
            {
                case CardKind.Move:
                    return $"走 {Mathf.Max(1, _player.Def.MoveDistance)} 格";

                case CardKind.Block:
                    return "免伤 + 弹反";

                case CardKind.Rest:
                    return "空过一轮";

                case CardKind.Attack:
                case CardKind.Skill:
                {
                    var p = card.OwnAttack ?? _player.Def.BasicAttack;
                    if (p == null) return "";

                    string shape = p.Shape == ShapeKind.Around ? $"周围 {p.Distance}" : $"{p.Distance} 格";
                    return $"伤 {_player.EffectiveAttack + card.DamageBonus}\n{shape}";
                }

                case CardKind.Consumable:
                    return $"剩 {_player.ConsumableLeft} 张";

                case CardKind.Place:
                    return "放东西";

                default:
                    return "";
            }
        }

        private void DrawSlotPips(Rect area, CardDef card, SlotMask taken, float dim)
        {
            if (card.SlotPatterns == null || card.SlotPatterns.Length == 0)
            {
                GUI.color = new Color(0.52f, 0.72f, 0.60f, dim);
                GUI.Label(new Rect(area.x - 8f, area.y - 3f, area.width + 10f, 16f), "不占槽", _cardSubStyle);
                GUI.color = Color.white;
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                var pip = new Rect(area.x + i * 11f, area.y + 3f, 8f, 8f);
                bool on = (taken & (SlotMask)(1 << i)) != 0;

                GUI.color = on
                    ? new Color(0.97f, 0.82f, 0.42f, dim)
                    : new Color(0.30f, 0.31f, 0.40f, dim * 0.85f);

                GUI.DrawTexture(pip, Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
        }

        private void DrawSlotPanel(Rect rect)
        {
            RoundRect(rect, new Color(0.10f, 0.10f, 0.14f, 0.92f), 12);

            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 18f), "槽位", _cardSubStyle);

            for (int i = 0; i < 4; i++)
            {
                var pip = new Rect(rect.x + 12f + i * 38f, rect.y + 26f, 32f, 26f);
                bool used = (_player.UsedSlots & (SlotMask)(1 << i)) != 0;

                RoundRect(pip, used ? new Color(0.95f, 0.80f, 0.42f) : new Color(0.21f, 0.22f, 0.29f), 6);

                GUI.color = used ? new Color(0.10f, 0.09f, 0.05f) : new Color(0.60f, 0.62f, 0.72f);
                GUI.Label(pip, (i + 1).ToString(), _cardSubStyle);
                GUI.color = Color.white;
            }

            GUI.Label(new Rect(rect.x + 12f, rect.y + 60f, rect.width - 24f, 22f),
                $"速度 {_player.SpeedLeft}/{_player.EffectiveSpeed}", _chipStyle);

            if (GUI.Button(new Rect(rect.x + 10f, rect.y + 86f, rect.width - 20f, 26f),
                    $"二区 {_player.SecondZone.Count} 张 翻页", _buttonStyle))
            {
                _secondZoneOpen = true;
                _secondZonePage = 0;
            }
        }

        private void DrawPlanStrip(float y)
        {
            if (_playerPlan == null || _playerPlan.Count == 0) return;

            const float cw = 86f;
            const float ch = 26f;
            const float cgap = 6f;

            int n = _playerPlan.Count;
            float total = n * cw + (n - 1) * cgap;
            float x = (Screen.width - total) * 0.5f;

            RoundRect(new Rect(x - 10f, y - 3f, total + 20f, ch + 8f), new Color(0.09f, 0.09f, 0.13f, 0.88f), 8);

            for (int i = 0; i < n; i++)
            {
                var a = _playerPlan[i];
                var rect = new Rect(x + i * (cw + cgap), y + 1f, cw, ch);
                RoundRect(rect, Dim(KindColor(a.Card.Kind), 0.9f), 6);

                GUI.Label(rect, a.Card.Name + FacingArrow(a.Facing), _chipStyle);
            }
        }

        private AttackProfile CardAttackProfile(CardDef card)
        {
            if (card == null || _player == null) return null;
            if (card.Kind == CardKind.Attack) return card.OwnAttack ?? _player.Def.BasicAttack;
            if (card.OwnAttack != null) return card.OwnAttack;
            if (card.Placable != null) return card.Placable.Attack;
            return null;
        }

        /// <summary>
        /// 悬停手牌时在牌上方弹一张放大的展开态卡，字才看得清。
        /// 鼠标离开手牌就消失，不会挡住选目标。
        /// </summary>
        private void DrawCardPreview(Rect cardRect, CardDef card)
        {
            float ph = Mathf.Clamp(Screen.height * 0.38f, 280f, 600f);
            float pw = Mathf.Round(ph * 1.4f);
            float x = Mathf.Clamp(cardRect.center.x - pw * 0.5f, 16f, Screen.width - pw - 16f);
            float y = Mathf.Max(16f, cardRect.y - ph - 18f);
            var rect = new Rect(x, y, pw, ph);

            // 轻轻垫一层暗底，和棋盘分开
            RoundRect(new Rect(rect.x + 8f, rect.y + 8f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f), 18);
            DrawCardFace(rect, card, true, true);
        }

        private void DrawCardTip(CardDef card, Rect cardRect)
        {
            var lines = DescribeCard(card);

            const float w = 272f;
            float h = 34f + lines.Count * 19f + 6f;

            float x = Mathf.Clamp(cardRect.center.x - w * 0.5f, 8f, Screen.width - w - 8f);
            float y = Mathf.Max(8f, cardRect.y - h - 10f);

            var rect = new Rect(x, y, w, h);
            RoundRect(rect, new Color(0.06f, 0.06f, 0.09f, 0.97f), 10);
            RoundRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 3f), KindColor(card.Kind), 2);

            GUI.Label(new Rect(rect.x + 12f, rect.y + 7f, rect.width - 24f, 22f), card.Name, _tipTitleStyle);

            for (int i = 0; i < lines.Count; i++)
            {
                GUI.Label(new Rect(rect.x + 12f, rect.y + 31f + i * 19f, rect.width - 24f, 20f),
                    lines[i], _tipStyle);
            }
        }

        private List<string> DescribeCard(CardDef card)
        {
            var lines = new List<string>
            {
                $"速度 {card.SpeedCost}" + (card.Cooldown > 0 ? $"　冷却 {card.Cooldown} 小回合" : ""),
                SlotText(card)
            };

            switch (card.Kind)
            {
                case CardKind.Move:
                    lines.Add($"朝选定方向走 {Mathf.Max(1, _player.Def.MoveDistance)} 格");
                    lines.Add("撞人或撞障碍就停");
                    break;

                case CardKind.Block:
                    lines.Add("对上敌人攻击方向：完全免伤");
                    lines.Add("且本轮无敌，并弹反一次");
                    lines.Add("没对上：吃全额伤害，格挡结束");
                    break;

                case CardKind.Rest:
                    lines.Add("占一个行动轮，什么都不做");
                    lines.Add("不位移、不改朝向、不断格挡");
                    lines.Add("把后面的牌往后推，用来错开对手的预判");
                    break;

                case CardKind.Attack:
                    AddAttackLines(lines, card.OwnAttack ?? _player.Def.BasicAttack, card.DamageBonus);
                    break;

                case CardKind.Skill:
                    if (card.OwnAttack != null) AddAttackLines(lines, card.OwnAttack, card.DamageBonus);
                    else if (card.SelfStatus != null) lines.Add($"给自己挂「{card.SelfStatus.Name}」");
                    else if (card.ChargesOnAttack) lines.Add("本小回合攻击冲到最远格");
                    else if (card.Placable != null) lines.Add($"放置「{card.Placable.Name}」");
                    else lines.Add("增益类，不产生位移");
                    break;

                case CardKind.Consumable:
                    lines.Add($"本大回合还剩 {_player.ConsumableLeft} 张");
                    break;

                case CardKind.Place:
                    if (card.Placable != null) lines.Add($"放置 {card.Placable.Name}");
                    break;
            }

            return lines;
        }

        private void AddAttackLines(List<string> lines, AttackProfile profile, int bonus)
        {
            if (profile == null) return;

            lines.Add($"{AttackKindName(profile.Kind)}　{ShapeText(profile)}");
            lines.Add($"伤害 {_player.EffectiveAttack + bonus}");
        }

        private static string AttackKindName(AttackKind kind)
        {
            switch (kind)
            {
                case AttackKind.Melee: return "近战";
                case AttackKind.SmallProjectile: return "小型飞行物";
                case AttackKind.LargeProjectile: return "大型飞行物";
                case AttackKind.Thrown: return "投掷物";
                case AttackKind.Spell: return "法术";
                default: return "未知";
            }
        }

        private static string ShapeText(AttackProfile p)
        {
            switch (p.Shape)
            {
                case ShapeKind.Forward: return $"{p.Distance} 格直线";
                case ShapeKind.Around: return $"周围 {p.Distance} 格";
                case ShapeKind.Custom: return $"自定义 {p.Pattern?.Length ?? 0} 格";
                default: return "";
            }
        }

        private static string SlotText(CardDef card)
        {
            if (card.SlotPatterns == null || card.SlotPatterns.Length == 0) return "不占槽位";

            var parts = new List<string>();
            foreach (var p in card.SlotPatterns)
            {
                var nums = new List<string>();
                for (int i = 0; i < 4; i++)
                    if ((p & (SlotMask)(1 << i)) != 0) nums.Add((i + 1).ToString());
                parts.Add(string.Join("+", nums.ToArray()));
            }

            return "占槽 " + string.Join(" 或 ", parts.ToArray());
        }

        /// <summary>预览这张牌会占哪些槽，逻辑跟 TryReserveSlots 一致但不改状态</summary>
        private static bool TryPreviewPattern(Combatant c, CardDef card, out SlotMask taken)
        {
            taken = SlotMask.None;
            if (card.SlotPatterns == null || card.SlotPatterns.Length == 0) return true;

            foreach (var pattern in card.SlotPatterns)
            {
                if ((c.UsedSlots & pattern) == 0)
                {
                    taken = pattern;
                    return true;
                }
            }

            return false;
        }

        private static Color KindColor(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Move: return new Color(0.26f, 0.56f, 0.40f);
                case CardKind.Attack: return new Color(0.72f, 0.29f, 0.29f);
                case CardKind.Block: return new Color(0.26f, 0.45f, 0.74f);
                case CardKind.Rest: return new Color(0.34f, 0.35f, 0.42f);
                case CardKind.Skill: return new Color(0.52f, 0.34f, 0.70f);
                case CardKind.Consumable: return new Color(0.22f, 0.58f, 0.62f);
                case CardKind.Place: return new Color(0.62f, 0.48f, 0.24f);
                default: return new Color(0.35f, 0.36f, 0.44f);
            }
        }

        private static string GlyphOf(CardDef card)
        {
            switch (card.Kind)
            {
                case CardKind.Move: return "移";
                case CardKind.Attack: return "攻";
                case CardKind.Block: return "挡";
                case CardKind.Rest: return "息";
                case CardKind.Consumable: return "耗";
                case CardKind.Place: return "置";
                default: return string.IsNullOrEmpty(card.Name) ? "技" : card.Name.Substring(0, 1);
            }
        }

        private static string FacingArrow(Facing f)
        {
            switch (f)
            {
                case Facing.Up: return " ↑";
                case Facing.UpRight: return " ↗";
                case Facing.Right: return " →";
                case Facing.DownRight: return " ↘";
                case Facing.Down: return " ↓";
                case Facing.DownLeft: return " ↙";
                case Facing.Left: return " ←";
                case Facing.UpLeft: return " ↖";
                default: return "";
            }
        }

        private static Color Dim(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);

        /// <summary>圆角矩形，缓存的贴图按尺寸出，不拉伸</summary>
        private void RoundRect(Rect r, Color color, int radius)
        {
            int w = Mathf.Max(4, Mathf.RoundToInt(r.width));
            int h = Mathf.Max(4, Mathf.RoundToInt(r.height));

            GUI.color = color;
            GUI.DrawTexture(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), w, h), GetRoundTexture(w, h, radius));
            GUI.color = Color.white;
        }

        private Texture2D GetRoundTexture(int w, int h, int radius)
        {
            long key = ((long)w << 40) | ((long)h << 20) | (long)radius;
            if (_roundTex.TryGetValue(key, out var cached) && cached != null) return cached;

            // 缓存别无限涨。尺寸其实很稳定，能走到这里说明窗口被反复拉过
            if (_roundTex.Count > 96)
            {
                foreach (var t in _roundTex.Values) if (t != null) Destroy(t);
                _roundTex.Clear();
            }

            var tex = MakeRoundTexture(w, h, radius);
            _roundTex[key] = tex;
            return tex;
        }

        /// <summary>画一个抗锯齿圆角矩形，白色，靠 GUI.color 上色</summary>
        private static Texture2D MakeRoundTexture(int w, int h, int radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            radius = Mathf.Clamp(radius, 0, Mathf.Min(w, h) / 2);

            var px = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                float cy = dy > 0f ? dy : 0f;

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                    float cx = dx > 0f ? dx : 0f;

                    // 圆角矩形的有向距离，负数在内部
                    float d = Mathf.Sqrt(cx * cx + cy * cy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float a = Mathf.Clamp01(0.5f - d);

                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null) return;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                normal = { textColor = new Color(0.85f, 0.85f, 0.92f) }
            };

            _unitStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.9f, 0.9f, 0.95f) }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };

            _logTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.58f, 0.58f, 0.70f) }
            };

            _logLineStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                clipping = TextClipping.Clip,
                normal = { textColor = new Color(0.82f, 0.82f, 0.90f) }
            };

            _floatStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.92f, 0.98f) }
            };

            _cardNameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };

            _cardGlyphStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };

            _cardSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };

            _tipTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.95f, 0.95f, 1f) }
            };

            _tipStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                normal = { textColor = new Color(0.80f, 0.82f, 0.90f) }
            };

            _chipStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                normal = { textColor = new Color(0.88f, 0.90f, 0.98f) }
            };

            _cardFaceNameStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                wordWrap = false
            };

            _cardFaceGlyphStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };

            _cardFaceEffectStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                clipping = TextClipping.Clip
            };

            _cardFaceRangeStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip
            };
        }

        // ------------------------------------------------------------ 工具

        private Combatant NearestEnemy(Combatant self)
        {
            Combatant best = null;
            int bestD = int.MaxValue;

            foreach (var other in _state.Combatants)
            {
                if (!other.Alive || other.Id == self.Id) continue;
                int d = self.Pos.ChebyshevDistance(other.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = other;
                }
            }

            return best;
        }

        private static int Key(GridPos p) => p.Y * Size + p.X;

        /// <summary>棋盘坐标 → 世界坐标。棋盘铺在 XZ 平面：X 向右，棋盘 Y 向下对应世界 -Z</summary>
        private static Vector3 World(GridPos p)
            => new Vector3(p.X - (Size - 1) * 0.5f, 0f, (Size - 1) * 0.5f - p.Y);

        /// <summary>单位立牌中心：站在格子上方，血条 / 飘字 / 攻击连线都从这上面起</summary>
        private static Vector3 UnitWorld(GridPos p) => World(p) + Vector3.up * UnitCenterHeight;

        /// <summary>
        /// 灰盒统一材质：优先 Standard 可受光材质，配合方向光才有顶面/侧面明暗和投影；
        /// 找不到可受光 shader 时退回无光照材质，靠侧面压暗保底。
        /// </summary>
        private static Material CreateBoxMaterial()
        {
            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            var material = new Material(shader);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.08f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            return material;
        }

        /// <summary>建一个素色方块当棋盘 / 障碍 / 朝向条，去掉自带的碰撞体</summary>
        private MeshRenderer CreateBox(string name, Vector3 size, Vector3 center, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);

            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (_boxMaterial != null) mr.sharedMaterial = _boxMaterial;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            go.transform.localScale = size;
            go.transform.position = center;
            SetBoxColor(mr, color);
            return mr;
        }

        private void SetBoxColor(Renderer r, Color color)
        {
            if (r == null) return;
            if (_boxBlock == null) _boxBlock = new MaterialPropertyBlock();

            r.GetPropertyBlock(_boxBlock);
            _boxBlock.SetColor(BoxColorId, color);
            r.SetPropertyBlock(_boxBlock);
        }

        /// <summary>圆形，给单位用</summary>
        private static Sprite MakeCircleSprite(int size)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float r = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    pixels[y * size + x] = (dx * dx + dy * dy) <= r * r ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
