using System.Collections.Generic;
using UnityEngine;
using Tianqi.Core.Battle;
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
        private string _statusLine = "点击格子查看信息";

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
            if (!Input.GetMouseButtonDown(0)) return;

            var cam = Camera.main;
            if (cam == null) return;

            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            int x = Mathf.RoundToInt(world.x);
            int y = Size - 1 - Mathf.RoundToInt(world.y);
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;

            var pos = new GridPos(x, y);
            _selected = pos;

            var occupant = _state.At(pos);
            _statusLine = occupant == null
                ? $"空格 {pos}"
                : $"{occupant.Def.Name}  HP {occupant.Hp}/{occupant.Panel.MaxHp}  攻 {occupant.EffectiveAttack}  速 {occupant.EffectiveSpeed}  朝向 {occupant.Facing}";

            HighlightCells();
        }

        private void HighlightCells()
        {
            foreach (var kv in _cellRenderers)
            {
                bool selected = kv.Key == Key(_selected);
                kv.Value.color = selected
                    ? new Color(0.35f, 0.35f, 0.48f)
                    : ((kv.Key % Size + kv.Key / Size) % 2 == 0
                        ? new Color(0.15f, 0.15f, 0.19f)
                        : new Color(0.12f, 0.12f, 0.16f));
            }
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                normal = { textColor = new Color(0.85f, 0.85f, 0.92f) }
            };

            GUI.Label(new Rect(16, 12, 700, 28), "天启：梦之乡 · 棋盘原型", style);
            GUI.Label(new Rect(16, 40, 700, 28), _statusLine, style);
            GUI.Label(new Rect(16, 68, 700, 28), "点击任意格子查看", style);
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
