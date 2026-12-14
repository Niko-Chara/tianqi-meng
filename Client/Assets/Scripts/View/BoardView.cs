using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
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

        private BattleState _state;
        private Combatant _player;
        private Sprite _cellSprite;
        private Sprite _unitSprite;
        private Sprite _barSprite;

        private readonly Dictionary<int, GameObject> _unitObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> _facingObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, SpriteRenderer> _cellRenderers = new Dictionary<int, SpriteRenderer>();

        /// <summary>有自定义立绘的单位，渲染方式跟色块不一样</summary>
        private readonly HashSet<int> _customSprites = new HashSet<int>();
        private readonly HashSet<int> _rangeCells = new HashSet<int>();

        private GridPos _selected = GridPos.Invalid;
        private string _statusLine = "点单位看攻击范围，点手牌出牌，然后按「开打」";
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

        /// <summary>最近的结算记录，右上角滚动显示</summary>
        private readonly List<string> _logLines = new List<string>();
        private const int MaxLogLines = 14;

        /// <summary>飘字：伤害、治疗之类的即时反馈</summary>
        private readonly List<FloatText> _floats = new List<FloatText>();

        /// <summary>本轮结算产生的攻击事件，结算完统一播放特效</summary>
        private readonly List<AttackEvent> _pendingFx = new List<AttackEvent>();

        private class FloatText
        {
            public Vector3 World;
            public string Text;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        private GUIStyle _labelStyle;
        private GUIStyle _unitStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _logTitleStyle;
        private GUIStyle _logLineStyle;
        private GUIStyle _floatStyle;
        private GUIStyle _titleStyle;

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
            _cellSprite = MakeRoundSprite(48, 9);
            _unitSprite = MakeCircleSprite(48);
            _barSprite = MakeSprite();

            SetupCamera();

            _roster = CharacterLibrary.All();
            _phase = Phase.Setup;
        }

        /// <summary>准备阶段结束，按选择摆好双方开始对局</summary>
        private void BuildBattle()
        {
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
                SkillPool = template.SkillPool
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
            cam.orthographicSize = 4.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
            cam.transform.position = new Vector3((Size - 1) * 0.5f, (Size - 1) * 0.5f - 0.4f, -10f);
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
                    var go = new GameObject($"cell_{x}_{y}");
                    go.transform.SetParent(transform, false);
                    go.transform.position = World(pos);
                    go.transform.localScale = Vector3.one * 0.9f;

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _cellSprite;
                    sr.color = CellColor(pos);

                    _cellRenderers[Key(pos)] = sr;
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
                go.transform.position = World(c.Pos);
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

                // 朝向指示条，不挂在单位下面，免得被父级缩放带歪
                var dirGo = new GameObject($"facing_{c.Id}");
                dirGo.transform.SetParent(transform, false);
                dirGo.transform.localScale = new Vector3(0.1f, 0.34f, 1f);

                var dirSr = dirGo.AddComponent<SpriteRenderer>();
                dirSr.sprite = _barSprite;
                dirSr.color = new Color(1f, 0.95f, 0.55f, 0.85f);
                dirSr.sortingOrder = 1;

                _facingObjects[c.Id] = dirGo;
            }

            SyncUnits();
        }

        /// <summary>朝向映射成 Z 轴旋转角。Unity 2D 里 Up 是 0°，顺时针为负</summary>
        private static float FacingAngle(Facing f)
        {
            switch (f)
            {
                case Facing.Up: return 0f;
                case Facing.UpRight: return -45f;
                case Facing.Right: return -90f;
                case Facing.DownRight: return -135f;
                case Facing.Down: return 180f;
                case Facing.DownLeft: return 135f;
                case Facing.Left: return 90f;
                case Facing.UpLeft: return 45f;
                default: return 0f;
            }
        }

        // ------------------------------------------------------------ 回合流程

        private void BeginSmallRound()
        {
            if (_gameOver) return;

            foreach (var c in _state.Combatants) c.OnSmallRoundStart();

            _playerPlan = new List<PlannedAction>();
            _pendingCard = null;
            _committing = true;
            _hintLine = "";
            _statusLine = $"大回合 {_bigRound} · 小回合 {_smallRound}：点手牌出牌，点格子定方向，出完点「开打」";
            RefreshCells();
        }

        private void EndSmallRound()
        {
            if (!_committing) return;
            _committing = false;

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

            // 记下结算前的血量，用来生成飘字
            var hpBefore = new Dictionary<int, int>();
            foreach (var c in _state.Combatants) hpBefore[c.Id] = c.Hp;

            var playerQueue = new Queue<PlannedAction>(_playerPlan);
            int round = 1;
            var summary = new List<string>();

            while (true)
            {
                var actions = new List<PlannedAction>();
                if (playerQueue.Count > 0) actions.Add(playerQueue.Dequeue());
                foreach (var q in aiQueues.Values)
                    if (q.Count > 0) actions.Add(q.Dequeue());

                if (actions.Count == 0) break;

                var result = ActionRoundResolver.Resolve(_state, actions, round);
                summary.AddRange(result.Log);
                _pendingFx.AddRange(result.Attacks);
                round++;
            }

            // 攻击连线
            for (int i = 0; i < _pendingFx.Count; i++) PlayHitFx(_pendingFx[i]);
            _pendingFx.Clear();

            // 血量变化转成飘字
            foreach (var c in _state.Combatants)
            {
                if (!hpBefore.TryGetValue(c.Id, out int before)) continue;
                int delta = c.Hp - before;
                if (delta == 0) continue;

                _floats.Add(new FloatText
                {
                    World = World(c.Pos) + new Vector3(0f, 0.45f, 0f),
                    Text = delta.ToString(),
                    Life = 1.2f,
                    MaxLife = 1.2f,
                    Color = delta < 0 ? new Color(1f, 0.42f, 0.38f) : new Color(0.45f, 0.95f, 0.55f)
                });
            }

            // 先把非位置的状态更新掉，位置留给协程做过渡
            var starts = new Dictionary<int, Vector3>();
            foreach (var c in _state.Combatants)
            {
                if (_unitObjects.TryGetValue(c.Id, out var go)) starts[c.Id] = go.transform.position;
            }

            SyncUnits(false);
            StartCoroutine(AnimateMove(starts));

            _rangeCells.Clear();

            _statusLine = summary.Count == 0 ? "这一轮没人动" : string.Join("   ·   ", summary.ToArray());
            if (_statusLine.Length > 240) _statusLine = _statusLine.Substring(0, 240) + "…";

            // 结算过程同步进右侧面板，方便回看
            for (int i = 0; i < summary.Count; i++) _logLines.Add(summary[i]);
            while (_logLines.Count > MaxLogLines) _logLines.RemoveAt(0);

            if (!_player.Alive || _state.IsOver)
            {
                _gameOver = true;
                _hintLine = _player.Alive ? "你还活着，赢了" : "你被击倒了";
                RefreshCells();
                return;
            }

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

        // ------------------------------------------------------------ 输入

        private void Update()
        {
            TickFloats();

            if (Input.GetKeyDown(KeyCode.Tab)) _showLog = !_showLog;

            if (_phase != Phase.Battle || _gameOver) return;

            if (!Input.GetMouseButtonDown(0)) return;

            var cam = Camera.main;
            if (cam == null) return;

            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            int x = Mathf.RoundToInt(world.x);
            int y = Size - 1 - Mathf.RoundToInt(world.y);
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;

            OnCellClicked(new GridPos(x, y));
        }

        private void OnCellClicked(GridPos pos)
        {
            _selected = pos;
            _rangeCells.Clear();

            var occupant = _state.At(pos);

            if (_pendingCard != null && _committing)
            {
                var dir = _player.Facing;
                if (pos != _player.Pos &&
                    Directions.TryFromOffset(pos.X - _player.Pos.X, pos.Y - _player.Pos.Y, out var d))
                {
                    dir = d;
                }

                // 移动牌把落点一起传下去，点一格就走一格，点两格就走两格
                GridPos? target = _pendingCard.Kind == CardKind.Move ? (GridPos?)pos : null;

                if (SimpleAi.AddCard(_playerPlan, _player, _pendingCard, dir, target))
                {
                    _statusLine = $"排入 {_pendingCard.Name}，朝 {dir}，剩余速度 {_player.SpeedLeft}/{_player.EffectiveSpeed}";
                    _pendingCard = null;
                }
                else
                {
                    _statusLine = "打不出：速度不够，或者槽位占满了";
                }
            }
            else if (occupant == null)
            {
                _statusLine = $"空格 {pos}";
            }
            else
            {
                _statusLine = $"{occupant.Def.Name}  HP {occupant.Hp}/{occupant.Panel.MaxHp}  攻 {occupant.EffectiveAttack}  速 {occupant.EffectiveSpeed}  朝向 {occupant.Facing}";

                var cells = AttackResolver.ResolveShape(occupant.Pos, occupant.Facing, occupant.Def.BasicAttack, _state.Map);
                for (int i = 0; i < cells.Count; i++) _rangeCells.Add(Key(cells[i]));
            }

            RefreshCells();
        }

        private void OnCardClicked(CardDef card)
        {
            if (!_committing) return;
            _pendingCard = card;
            _statusLine = $"已选 {card.Name}，点一个格子决定方向";
        }

        // ------------------------------------------------------------ 渲染

        private void SyncUnits(bool movePosition = true)
        {
            foreach (var c in _state.Combatants)
            {
                if (!_unitObjects.TryGetValue(c.Id, out var go)) continue;

                if (movePosition) go.transform.position = World(c.Pos);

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

                Directions.ToOffset(c.Facing, out int dx, out int dy);

                // Grid 的 y 向下，Unity 的 y 向上，取负
                var basePos = go.transform.position;
                dirGo.transform.position = basePos + new Vector3(dx * 0.38f, -dy * 0.38f, 0f);
                dirGo.transform.rotation = Quaternion.Euler(0f, 0f, FacingAngle(c.Facing));
            }
        }

        private void RefreshCells()
        {
            foreach (var kv in _cellRenderers)
            {
                int key = kv.Key;
                var p = new GridPos(key % Size, key / Size);

                if (key == Key(_selected)) kv.Value.color = new Color(0.42f, 0.42f, 0.58f);
                else if (_rangeCells.Contains(key)) kv.Value.color = new Color(0.55f, 0.26f, 0.28f);
                else kv.Value.color = CellColor(p);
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
                $"大回合 {_bigRound} · 小回合 {_smallRound}/5" + (string.IsNullOrEmpty(_hintLine) ? "" : "    " + _hintLine) + "    Tab 看结算日志",
                _labelStyle);

            DrawUnitBars();
            DrawFloats();
            if (_showLog) DrawLog();
            if (!_gameOver) DrawHand();
            else DrawGameOver();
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
            ClearBoard();
            _state = null;
            _player = null;
            _gameOver = false;
            _committing = false;
            _bigRound = 1;
            _smallRound = 1;
            _floats.Clear();
            _logLines.Clear();
            _rangeCells.Clear();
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
                $"攻击 {preview.Attack}\n生命 {preview.MaxHp}\n速度 {preview.Speed}", _labelStyle);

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
            var from = World(ev.From);
            var to = World(ev.To);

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
            foreach (var c in _state.Combatants) ends[c.Id] = World(c.Pos);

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
                var screen = cam.WorldToScreenPoint(World(c.Pos) + new Vector3(0f, 0.55f, 0f));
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
            if (!_committing || _player == null || !_player.Alive) return;

            const int w = 112;
            const int h = 46;
            const int gap = 6;

            int count = _player.Hand.Count;
            int total = count * (w + gap) - gap;
            int startX = (Screen.width - total) / 2;
            int y = Screen.height - 92;

            for (int i = 0; i < count; i++)
            {
                var card = _player.Hand[i];
                var rect = new Rect(startX + i * (w + gap), y, w, h);
                var text = $"{card.Name}\n{card.SpeedCost} 速" + (card == _pendingCard ? "\n选中" : "");

                bool affordable = _player.CanPaySpeed(card.SpeedCost);
                GUI.backgroundColor = card == _pendingCard
                    ? new Color(0.95f, 0.78f, 0.38f)
                    : (affordable ? new Color(0.30f, 0.36f, 0.52f) : new Color(0.24f, 0.24f, 0.28f));

                if (GUI.Button(rect, text, _buttonStyle)) OnCardClicked(card);
            }

            GUI.backgroundColor = new Color(0.36f, 0.52f, 0.40f);

            if (GUI.Button(new Rect((Screen.width - 150) / 2, Screen.height - 40, 150, 32), "开打", _buttonStyle))
            {
                EndSmallRound();
            }

            GUI.backgroundColor = Color.white;

            GUI.Label(new Rect(16, Screen.height - 40, 260, 26),
                $"速度 {_player.SpeedLeft}/{_player.EffectiveSpeed}    槽位 {_player.UsedSlots}", _labelStyle);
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

        private static Vector3 World(GridPos p) => new Vector3(p.X, Size - 1 - p.Y, 0f);

        private static Sprite MakeSprite()
        {
            const int n = 8;
            var tex = new Texture2D(n, n) { filterMode = FilterMode.Point };
            var pixels = new Color[n * n];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        /// <summary>圆角方块，给格子用</summary>
        private static Sprite MakeRoundSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f;
                    float dy = 0f;

                    if (x < radius) dx = radius - x;
                    else if (x >= size - radius) dx = x - (size - radius - 1);

                    if (y < radius) dy = radius - y;
                    else if (y >= size - radius) dy = y - (size - radius - 1);

                    bool outside = dx * dx + dy * dy > radius * radius;
                    pixels[y * size + x] = outside ? Color.clear : Color.white;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
