using System.Collections.Generic;
using UnityEngine;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Client
{
    /// <summary>
    /// 最小棋盘表现层：7×7 格子、四个单位、点选高亮。
    /// 不依赖场景文件，进入 Play 自动生成，方便快速看效果。
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        private const int Size = 7;

        private BattleState _state;
        private Sprite _cellSprite;
        private Sprite _unitSprite;

        private readonly Dictionary<int, GameObject> _unitObjects = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, SpriteRenderer> _cellRenderers = new Dictionary<int, SpriteRenderer>();

        private GridPos _selected = GridPos.Invalid;
        private string _statusLine = "点击单位看攻击范围，按 R 推演一轮";
        private int _round = 1;

        private readonly HashSet<int> _rangeCells = new HashSet<int>();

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
            _cellSprite = MakeSprite();
            _unitSprite = MakeSprite();

            SetupCamera();
            SetupState();
            BuildBoard();
            BuildUnits();
        }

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
            cam.orthographicSize = 4.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
            cam.transform.position = new Vector3((Size - 1) * 0.5f, (Size - 1) * 0.5f, -10f);
        }

        private void SetupState()
        {
            _state = new BattleState(new GridMap(Size, Size));

            var swordsmanDef = MakeChar("swordsman", "剑士", 4, 3, AttackProfile.Melee());
            var archerDef = MakeChar("archer", "弓手", 2, 4, AttackProfile.Line(3));
            var brawlerDef = MakeChar("brawler", "剑士B", 4, 3, AttackProfile.Melee());
            var archer2Def = MakeChar("archer2", "弓手B", 2, 4, AttackProfile.Line(3));

            _state.Add(Spawn(1, swordsmanDef, 1, 1, Facing.DownRight));
            _state.Add(Spawn(2, archerDef, 5, 1, Facing.DownLeft));
            _state.Add(Spawn(3, brawlerDef, 1, 5, Facing.UpRight));
            _state.Add(Spawn(4, archer2Def, 5, 5, Facing.UpLeft));
        }

        private static CharacterDef MakeChar(string id, string name, int strength, int agility, AttackProfile attack)
            => new CharacterDef
            {
                Id = id,
                Name = name,
                BaseStats = new Stats(strength, 3, agility, 0),
                BasicAttack = attack
            };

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
                    sr.color = (x + y) % 2 == 0
                        ? new Color(0.15f, 0.15f, 0.19f)
                        : new Color(0.12f, 0.12f, 0.16f);

                    _cellRenderers[Key(pos)] = sr;
                }
            }
        }

        private void BuildUnits()
        {
            foreach (var c in _state.Combatants)
            {
                var go = new GameObject($"unit_{c.Id}");
                go.transform.SetParent(transform, false);
                go.transform.position = World(c.Pos);
                go.transform.localScale = Vector3.one * 0.62f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _unitSprite;
                sr.color = UnitColors[(c.Id - 1) % UnitColors.Length];
                sr.sortingOrder = 2;

                _unitObjects[c.Id] = go;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                StepRound();
                return;
            }

            if (!Input.GetMouseButtonDown(0)) return;

            var cam = Camera.main;
            if (cam == null) return;

            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            int x = Mathf.RoundToInt(world.x);
            int y = Size - 1 - Mathf.RoundToInt(world.y);
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;

            var pos = new GridPos(x, y);
            _selected = pos;
            _rangeCells.Clear();

            var occupant = _state.At(pos);
            if (occupant == null)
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

        /// <summary>按一下推演一个行动轮，所有人同时出招</summary>
        private void StepRound()
        {
            var actions = new List<PlannedAction>();

            foreach (var c in _state.Combatants)
            {
                if (!c.Alive) continue;
                var action = SimplePlan(c);
                if (action != null) actions.Add(action);
            }

            if (actions.Count == 0)
            {
                _statusLine = "没有可执行的动作";
                return;
            }

            var result = ActionRoundResolver.Resolve(_state, actions, _round);
            _round++;

            SyncUnits();
            _rangeCells.Clear();

            _statusLine = string.Join("   ·   ", result.Log);
            if (_statusLine.Length > 220) _statusLine = _statusLine.Substring(0, 220) + "…";

            RefreshCells();
        }

        /// <summary>够得着就打，够不着就朝最近的人走</summary>
        private PlannedAction SimplePlan(Combatant c)
        {
            var target = NearestEnemy(c);
            if (target == null) return null;

            var profile = c.Def.BasicAttack;

            if (Directions.TryFromOffset(target.Pos.X - c.Pos.X, target.Pos.Y - c.Pos.Y, out var toward))
            {
                var cells = AttackResolver.ResolveShape(c.Pos, toward, profile, _state.Map);
                for (int i = 0; i < cells.Count; i++)
                {
                    if (cells[i] == target.Pos)
                    {
                        return new PlannedAction
                        {
                            Actor = c,
                            Card = CardLibrary.Attack,
                            Facing = toward,
                            Priority = ActionPriority.Attack
                        };
                    }
                }

                return new PlannedAction
                {
                    Actor = c,
                    Card = CardLibrary.Move,
                    Facing = toward,
                    Priority = ActionPriority.Move
                };
            }

            return null;
        }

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

        private void SyncUnits()
        {
            foreach (var c in _state.Combatants)
            {
                if (!_unitObjects.TryGetValue(c.Id, out var go)) continue;
                go.transform.position = World(c.Pos);

                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    var color = UnitColors[(c.Id - 1) % UnitColors.Length];
                    sr.color = c.Alive ? color : new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 0.5f);
                }
            }
        }

        private void RefreshCells()
        {
            foreach (var kv in _cellRenderers)
            {
                int key = kv.Key;
                Color color;

                if (key == Key(_selected))
                    color = new Color(0.40f, 0.40f, 0.55f);
                else if (_rangeCells.Contains(key))
                    color = new Color(0.52f, 0.26f, 0.28f);
                else if ((key % Size + key / Size) % 2 == 0)
                    color = new Color(0.15f, 0.15f, 0.19f);
                else
                    color = new Color(0.12f, 0.12f, 0.16f);

                kv.Value.color = color;
            }
        }

        private GUIStyle _labelStyle;
        private GUIStyle _unitStyle;

        private void OnGUI()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    normal = { textColor = new Color(0.85f, 0.85f, 0.92f) }
                };

                _unitStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.9f, 0.9f, 0.95f) }
                };
            }

            GUI.Label(new Rect(16, 12, 900, 28), "天启：梦之乡 · 棋盘原型", _labelStyle);
            GUI.Label(new Rect(16, 40, 900, 28), _statusLine, _labelStyle);
            GUI.Label(new Rect(16, 68, 900, 28), $"第 {_round} 行动轮    点击单位看攻击范围（红），按 R 推演一轮", _labelStyle);

            DrawUnitBars();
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

                GUI.color = Color.white;
                GUI.Label(new Rect(x - 12f, y + 8f, 76f, 16f), $"{c.Def.Name} {c.Hp}", _unitStyle);
            }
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
    }
}
