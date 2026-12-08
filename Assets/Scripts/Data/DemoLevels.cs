using System;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using UnityEngine;

namespace MemoryShop.Data
{
    /// <summary>
    /// The playable levels and the map order. They are read from Assets/Resources/LevelData/levels.json,
    /// which the HTML level editor (Tools/LevelEditor/LevelEditor.html, menu Memory Shop > Level Editor) writes.
    /// The list order in that file is the play order: a main order unlocks after the main order before it,
    /// a bonus order unlocks after its "unlockAfter" order (default: the main order before it).
    /// If the file is missing or broken, the 13 built-in demo levels below are used (BuiltIn()).
    /// </summary>
    public static class DemoLevels
    {
        static List<Vector2Int> C(params int[] v) { var l = new List<Vector2Int>(); for (int i = 0; i + 1 < v.Length; i += 2) l.Add(new Vector2Int(v[i], v[i + 1])); return l; }
        static List<Vector2Int> Rect(int w, int h) { var l = new List<Vector2Int>(); for (int i = 0; i < w * h; i++) l.Add(new Vector2Int(i % w, i / w)); return l; }
        static List<List<Vector2Int>> L(params List<Vector2Int>[] parts) => new List<List<Vector2Int>>(parts);
        static DemoLevel Make(int id, int difficulty, bool optional, string name, string title, string brief, int w, int h,
            List<Vector2Int> board, List<List<Vector2Int>> templatesRaw, List<List<Vector2Int>> solution, int row, string provenance)
        {
            return new DemoLevel { id = id, difficulty = difficulty, optional = optional, name = name, title = title, brief = brief, width = w, height = h,
                board = board, bank = DemoEngine.Templates(templatesRaw), solution = solution, sourceRow = row, provenance = provenance };
        }

        static List<DemoLevel> BuiltIn()
        {
            var list = new List<DemoLevel>();
            list.Add(Make(1, 1, false, "Picnic Blanket", "Learn the core loop (fill the frame with the pattern)", "Fill the frame with one square pattern.", 4, 4,
                C(1,0,2,0,1,1,2,1,0,2,1,2,2,2,3,2,0,3,1,3,2,3,3,3),
                L(C(1,0,1,1,2,1,2,0),C(0,2,0,3,1,3,1,2),C(2,2,2,3,3,3,3,2)),
                L(C(1,0,1,1,2,1,2,0),C(0,2,0,3,1,3,1,2),C(2,2,2,3,3,3,3,2)), 2, "excel-image"));
            list.Add(Make(2, 1, false, "Teddy's Ear", "Get used to Zoom, Undo and Restart", "Use the 3-cell L pattern to cover the frame. Try zoom, undo and restart.", 4, 4,
                C(2,0,3,0,1,1,2,1,3,1,0,2,1,2,2,2,1,3),
                L(C(2,0,3,0,3,1),C(1,1,2,1,2,2),C(0,2,1,2,1,3)),
                L(C(2,0,3,0,3,1),C(1,1,2,1,2,2),C(0,2,1,2,1,3)), 3, "excel-image"));
            list.Add(Make(3, 2, false, "Window Curtain", "Trace a route along the given frame", "Bigger area, few patterns: the trick is to follow the frame's edge.", 5, 5,
                C(0,0,2,0,3,0,0,1,1,1,2,1,3,1,4,1,1,2,3,2,4,2,1,3,2,3,3,3,4,3,0,4,1,4,2,4,3,4,4,4),
                L(C(0,0,0,1,1,1,2,1),C(2,0,3,0,3,1,3,2),C(4,1,4,2,4,3,3,3),C(1,2,1,3,1,4,0,4),C(2,3,2,4,3,4,4,4)),
                L(C(0,0,0,1,1,1,2,1),C(2,0,3,0,3,1,3,2),C(4,1,4,2,4,3,3,3),C(1,2,1,3,1,4,0,4),C(2,3,2,4,3,4,4,4)), 4, "excel-image"));
            list.Add(Make(4, 2, false, "One More Patch", "Trace a route along the given frame", "One more pattern to place than the previous order.", 5, 4,
                C(0,0,1,0,2,0,3,0,4,0,2,1,4,1,2,2,3,2,4,2,0,3,1,3,2,3,3,3,4,3),
                L(C(0,0,1,0,2,0),C(3,0,4,0,4,1),C(2,1,2,2,3,2),C(4,2,4,3,3,3),C(0,3,1,3,2,3)),
                L(C(0,0,1,0,2,0),C(3,0,4,0,4,1),C(2,1,2,2,3,2),C(4,2,4,3,3,3),C(0,3,1,3,2,3)), 5, "excel-image"));
            list.Add(Make(5, 2, false, "A Wider Frame", "Trace a route along the given frame", "Use the 2 x 3 rectangle six times. Rotate it to fit each part of the frame.", 7, 7,
                C(0,0,1,0,2,0,3,0,4,0,5,0,6,0,0,1,1,1,2,1,3,1,4,1,5,1,6,1,1,2,2,2,3,2,4,2,5,2,6,2,1,3,2,3,3,3,4,3,5,3,1,4,2,4,3,4,4,4,5,4,2,5,3,5,4,5,2,6,3,6,4,6),
                L(C(0,0,0,1,1,1,2,1,2,0,1,0),C(3,0,3,1,3,2,4,2,4,1,4,0),C(5,0,5,1,5,2,6,2,6,1,6,0),C(1,2,1,3,1,4,2,4,2,3,2,2),C(3,3,3,4,4,4,5,4,5,3,4,3),C(2,5,2,6,3,6,4,6,4,5,3,5)),
                L(C(0,0,0,1,1,1,2,1,2,0,1,0),C(3,0,3,1,3,2,4,2,4,1,4,0),C(5,0,5,1,5,2,6,2,6,1,6,0),C(1,2,1,3,1,4,2,4,2,3,2,2),C(3,3,3,4,4,4,5,4,5,3,4,3),C(2,5,2,6,3,6,4,6,4,5,3,5)), 6, "excel-image"));
            list.Add(Make(6, 3, false, "Turning Corners", "A new difficulty step: get comfortable rotating patterns", "Large area with a single pattern; the frame hints where to rotate.", 6, 6,
                C(0,0,1,0,2,0,3,0,4,0,5,0,0,1,2,1,3,1,5,1,1,2,2,2,3,2,4,2,1,3,2,3,4,3,5,3,0,4,2,4,3,4,5,4,0,5,1,5,2,5,3,5,4,5,5,5),
                L(C(0,0,1,0,2,0,0,1,2,1,1,2,2,2),C(3,0,4,0,5,0,3,1,5,1,3,2,4,2),C(1,3,2,3,0,4,2,4,0,5,1,5,2,5),C(4,3,5,3,3,4,5,4,3,5,4,5,5,5)),
                L(C(0,0,1,0,2,0,0,1,2,1,1,2,2,2),C(3,0,4,0,5,0,3,1,5,1,3,2,4,2),C(1,3,2,3,0,4,2,4,0,5,1,5,2,5),C(4,3,5,3,3,4,5,4,3,5,4,5,5,5)), 7, "excel-image"));
            list.Add(Make(7, 3, false, "Familiar Lines", "Follow the frame and rotate with confidence", "Large area with a single pattern; the frame hints the direction.", 5, 7,
                C(0,0,1,0,0,1,1,1,2,1,3,1,4,1,0,2,1,2,2,2,3,2,4,2,0,3,1,3,2,3,3,3,1,4,2,4,3,4,1,5,2,5,3,5,1,6,2,6),
                L(C(0,0,0,1,0,2,0,3,1,2,1,0),C(1,1,2,1,2,2,3,1,4,1,4,2),C(3,2,3,3,3,4,3,5,2,5,2,3),C(1,3,1,4,1,5,1,6,2,6,2,4)),
                L(C(0,0,0,1,0,2,0,3,1,2,1,0),C(1,1,2,1,2,2,3,1,4,1,4,2),C(3,2,3,3,3,4,3,5,2,5,2,3),C(1,3,1,4,1,5,1,6,2,6,2,4)), 8, "excel-image"));
            list.Add(Make(8, 3, false, "End of the Line", "Follow the frame and rotate with confidence", "Large area with a single pattern; the frame hints the direction.", 5, 7,
                C(0,0,1,0,0,1,1,1,2,1,3,1,4,1,0,2,1,2,2,2,3,2,4,2,0,3,1,3,2,3,3,3,1,4,2,4,3,4,1,5,2,5,3,5,1,6,2,6),
                L(C(0,0,0,1,1,1,2,1,2,2,1,0),C(3,1,3,2,3,3,2,3,4,2,4,1),C(0,2,0,3,1,3,1,4,2,4,1,2),C(3,4,3,5,2,5,2,6,1,6,1,5)),
                L(C(0,0,0,1,1,1,2,1,2,2,1,0),C(3,1,3,2,3,3,2,3,4,2,4,1),C(0,2,0,3,1,3,1,4,2,4,1,2),C(3,4,3,5,2,5,2,6,1,6,1,5)), 9, "excel-image"));
            list.Add(Make(9, 4, true, "A Testing Thread", "Predict pattern positions on a large frame", "A larger area with one complex pattern.", 11, 9,
                C(4,0,6,0,3,1,4,1,5,1,6,1,7,1,9,1,3,2,4,2,5,2,6,2,7,2,8,2,9,2,10,2,1,3,2,3,3,3,4,3,5,3,6,3,7,3,8,3,9,3,0,4,1,4,2,4,3,4,4,4,5,4,6,4,7,4,8,4,9,4,1,5,2,5,3,5,4,5,5,5,6,5,7,5,8,5,1,6,2,6,3,6,4,6,5,6,6,6,7,6,8,6,2,7,6,7,7,7,8,7,6,8),
                L(C(4,0,4,1,4,2,5,1,6,1,6,0,7,1,3,1),C(9,1,9,2,9,3,10,2,8,2,7,2,7,3,6,2),C(3,2,3,3,4,3,5,3,5,4,5,2,6,3,2,3),C(1,3,1,4,1,5,2,4,3,4,3,5,4,4,0,4),C(8,3,8,4,8,5,8,6,8,7,7,6,9,4,7,4),C(6,4,6,5,6,6,6,7,6,8,7,7,7,5,5,5),C(2,5,2,6,2,7,3,6,4,6,4,5,5,6,1,6)),
                L(C(4,0,4,1,4,2,5,1,6,1,6,0,7,1,3,1),C(9,1,9,2,9,3,10,2,8,2,7,2,7,3,6,2),C(3,2,3,3,4,3,5,3,5,4,5,2,6,3,2,3),C(1,3,1,4,1,5,2,4,3,4,3,5,4,4,0,4),C(8,3,8,4,8,5,8,6,8,7,7,6,9,4,7,4),C(6,4,6,5,6,6,6,7,6,8,7,7,7,5,5,5),C(2,5,2,6,2,7,3,6,4,6,4,5,5,6,1,6)), 10, "excel-image"));
            list.Add(Make(10, 5, true, "The Whole Quilt", "Use every skill learned so far", "Large area, small pattern.", 11, 11,
                C(4,0,6,0,7,0,8,0,9,0,3,1,4,1,5,1,6,1,7,1,8,1,9,1,0,2,1,2,2,2,3,2,4,2,5,2,6,2,7,2,8,2,9,2,0,3,1,3,2,3,3,3,4,3,5,3,6,3,8,3,9,3,10,3,0,4,1,4,2,4,3,4,4,4,5,4,6,4,7,4,8,4,9,4,10,4,0,5,1,5,2,5,3,5,5,5,6,5,7,5,8,5,9,5,10,5,0,6,1,6,2,6,3,6,4,6,5,6,8,6,9,6,10,6,0,7,2,7,3,7,4,7,7,7,8,7,9,7,0,8,1,8,2,8,3,8,4,8,5,8,7,8,8,8,9,8,0,9,1,9,2,9,3,9,5,9,6,9,7,9,8,9,2,10,3,10,4,10,5,10,6,10,7,10,8,10),
                L(C(4,0,4,1,4,2),C(6,0,7,0,8,0),C(9,0,9,1,9,2),C(3,1,3,2,3,3),C(5,1,6,1,7,1),C(8,1,8,2,8,3),C(0,2,1,2,2,2),C(5,2,6,2,7,2),C(0,3,1,3,2,3),C(4,3,5,3,6,3),C(9,3,9,4,9,5),C(10,3,10,4,10,5),C(0,4,0,5,0,6),C(1,4,1,5,1,6),C(2,4,3,4,4,4),C(5,4,5,5,5,6),C(6,4,7,4,8,4),C(2,5,2,6,2,7),C(3,5,3,6,3,7),C(6,5,7,5,8,5),C(4,6,4,7,4,8),C(8,6,9,6,10,6),C(0,7,0,8,0,9),C(7,7,8,7,9,7),C(1,8,2,8,3,8),C(5,8,5,9,5,10),C(7,8,8,8,9,8),C(1,9,2,9,3,9),C(6,9,7,9,8,9),C(2,10,3,10,4,10),C(6,10,7,10,8,10)),
                L(C(4,0,4,1,4,2),C(6,0,7,0,8,0),C(9,0,9,1,9,2),C(3,1,3,2,3,3),C(5,1,6,1,7,1),C(8,1,8,2,8,3),C(0,2,1,2,2,2),C(5,2,6,2,7,2),C(0,3,1,3,2,3),C(4,3,5,3,6,3),C(9,3,9,4,9,5),C(10,3,10,4,10,5),C(0,4,0,5,0,6),C(1,4,1,5,1,6),C(2,4,3,4,4,4),C(5,4,5,5,5,6),C(6,4,7,4,8,4),C(2,5,2,6,2,7),C(3,5,3,6,3,7),C(6,5,7,5,8,5),C(4,6,4,7,4,8),C(8,6,9,6,10,6),C(0,7,0,8,0,9),C(7,7,8,7,9,7),C(1,8,2,8,3,8),C(5,8,5,9,5,10),C(7,8,8,8,9,8),C(1,9,2,9,3,9),C(6,9,7,9,8,9),C(2,10,3,10,4,10),C(6,10,7,10,8,10)), 11, "excel-image"));

            var l11 = Make(11, 1, false, "Dividing Wall", "Dividing wall", "A patch must lie entirely on one side of the wall.", 4, 2,
                Rect(4, 2), L(C(0,0,1,0,0,1,1,1)), L(Rect(2, 2), C(2,0,3,0,2,1,3,1)), 0, "demo-authored");
            l11.walls.Add(new EdgeMark(new Vector2Int(1, 0), new Vector2Int(2, 0), "wall"));
            l11.walls.Add(new EdgeMark(new Vector2Int(1, 1), new Vector2Int(2, 1), "wall"));
            list.Add(l11);
            var l21 = Make(21, 1, false, "The Delta Thread", "The Delta thread", "The two patches touching a Delta line must be different shapes.", 3, 2,
                Rect(3, 2), L(Rect(2, 2), C(0,0,0,1)), L(Rect(2, 2), C(2,0,2,1)), 0, "demo-authored");
            l21.marks.Add(new EdgeMark(new Vector2Int(1, 0), new Vector2Int(2, 0), "delta"));
            list.Add(l21);
            var l31 = Make(31, 1, false, "The Ohm Thread", "The Ohm thread", "The two patches touching an Ohm line must be the same shape, even rotated or flipped.", 3, 2,
                Rect(3, 2), L(C(0,0,1,0,0,1)), L(C(0,0,1,0,0,1), C(2,0,2,1,1,1)), 0, "demo-authored");
            l31.marks.Add(new EdgeMark(new Vector2Int(1, 0), new Vector2Int(1, 1), "ohm"));
            list.Add(l31);
            return list;
        }

        // ------------------------------------------------------------------ levels.json
        [Serializable] sealed class LevelFile { public int version; public string[] chapterNames; public LevelJson[] levels; }
        [Serializable] sealed class LevelJson
        {
            public int id, difficulty, unlockAfter, chapter, mapX, mapY, width, height, sourceRow;
            public string name, title, brief, provenance;
            public bool bonus;
            public string[] grid, walls, delta, ohm;
        }

        public const string ResourcePath = "LevelData/levels";
        static readonly string[] DefaultChapterNames = { "First Stitches", "The Big Quilt", "Odd Threads" };
        static readonly Vector2[] DefaultNodes =
        {
            new Vector2(150, 470), new Vector2(225, 345), new Vector2(340, 430), new Vector2(430, 315), new Vector2(470, 470),
            new Vector2(610, 560), new Vector2(705, 440), new Vector2(805, 570), new Vector2(880, 450), new Vector2(945, 610),
            new Vector2(1140, 480), new Vector2(1275, 370), new Vector2(1395, 480),
        };

        // Route data of the last loaded list (play order).
        sealed class Stop { public int id, unlockAfter, difficulty; public bool bonus; }
        static List<Stop> route;
        static int[][] chapters;
        static string[] chapterNames;
        static Vector2[] mapNodes;

        /// <summary>Level ids per map chapter (at least 3 chapters, more when levels.json uses them), in play order.</summary>
        public static int[][] Chapters { get { Ensure(); return chapters; } }
        public static string[] ChapterNames { get { Ensure(); return chapterNames; } }
        /// <summary>Map position (1600 × 900 design px, y down) of each slot, slots ordered chapter by chapter.</summary>
        public static Vector2[] MapNodes { get { Ensure(); return mapNodes; } }
        /// <summary>True when the last load came from levels.json (false = built-in fallback).</summary>
        public static bool FromJson { get; private set; }
        public static string LoadMessage { get; private set; }

        static void Ensure() { if (route == null) Create(); }

        public static List<DemoLevel> Create()
        {
            try
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset != null)
                {
                    var list = FromJsonText(asset.text, out var problem);
                    if (list != null) { FromJson = true; LoadMessage = "levels.json: " + list.Count + " levels"; return list; }
                    Debug.LogWarning("[Levels] levels.json ignored, using the built-in levels: " + problem);
                    LoadMessage = problem;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Levels] levels.json could not be read, using the built-in levels: " + e.Message); LoadMessage = e.Message; }
            FromJson = false;
            var builtIn = BuiltIn();
            route = builtIn.Select(l => new Stop { id = l.id, bonus = l.optional, difficulty = l.difficulty }).ToList();
            chapterNames = (string[])DefaultChapterNames.Clone();
            chapters = new[] { new[] { 1, 2, 3, 4, 5 }, new[] { 6, 7, 8, 9, 10 }, new[] { 11, 21, 31 } };
            mapNodes = (Vector2[])DefaultNodes.Clone();
            return builtIn;
        }

        /// <summary>Parses the editor's JSON. Returns null (and a reason) when the file can't be played.</summary>
        static List<DemoLevel> FromJsonText(string text, out string problem)
        {
            problem = null;
            var file = JsonUtility.FromJson<LevelFile>(text);
            if (file == null || file.levels == null || file.levels.Length == 0) { problem = "no levels in the file"; return null; }
            var list = new List<DemoLevel>(); var ids = new HashSet<int>();
            var stops = new List<Stop>();
            int chapterCount = Mathf.Clamp(Math.Max(3, Math.Max(file.chapterNames?.Length ?? 0, file.levels.Max(l => l.chapter) + 1)), 3, 20);
            var perChapter = Enumerable.Range(0, chapterCount).Select(_ => new List<(int id, Vector2 at)>()).ToArray();
            foreach (var j in file.levels)
            {
                if (!ids.Add(j.id)) { problem = "level id " + j.id + " is used twice"; return null; }
                var level = new DemoLevel
                {
                    id = j.id, difficulty = Mathf.Clamp(j.difficulty, 1, 5), optional = j.bonus,
                    name = j.name ?? "", title = j.title ?? "", brief = j.brief ?? "", provenance = j.provenance ?? "editor",
                    width = j.width, height = j.height, sourceRow = j.sourceRow,
                };
                var pieces = new Dictionary<char, List<Vector2Int>>(); var order = new List<char>();
                var rows = j.grid ?? new string[0];
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        char ch = rows[y][x]; if (ch == '.' || ch == ' ') continue;
                        var c = new Vector2Int(x, y); level.board.Add(c);
                        if (ch == '#') continue; // frame cell not yet given to a patch
                        if (!pieces.TryGetValue(ch, out var p)) { pieces[ch] = p = new List<Vector2Int>(); order.Add(ch); }
                        p.Add(c);
                    }
                level.width = Mathf.Max(level.width, rows.Length == 0 ? 0 : rows.Max(r => r.Length));
                level.height = Mathf.Max(level.height, rows.Length);
                if (level.board.Count == 0) { problem = "level " + j.id + " has an empty frame"; return null; }
                level.solution = order.Select(ch => pieces[ch]).ToList();
                if (level.solution.Count == 0) { problem = "level " + j.id + " has no patches"; return null; }
                level.bank = DemoEngine.Templates(level.solution);
                AddEdges(level.walls, j.walls, "wall"); AddEdges(level.marks, j.delta, "delta"); AddEdges(level.marks, j.ohm, "ohm");
                list.Add(level);
                stops.Add(new Stop { id = j.id, bonus = j.bonus, unlockAfter = j.unlockAfter, difficulty = level.difficulty });
                perChapter[Mathf.Clamp(j.chapter, 0, chapterCount - 1)].Add((j.id, new Vector2(j.mapX, j.mapY)));
            }
            route = stops;
            chapterNames = Enumerable.Range(0, chapterCount).Select(i => file.chapterNames != null && i < file.chapterNames.Length && !string.IsNullOrWhiteSpace(file.chapterNames[i]) ? file.chapterNames[i] : i < DefaultChapterNames.Length ? DefaultChapterNames[i] : "Chapter " + (i + 1)).ToArray();
            chapters = perChapter.Select(c => c.Select(e => e.id).ToArray()).ToArray();
            mapNodes = perChapter.SelectMany(c => c.Select(e => e.at)).ToArray();
            return list;
        }

        static void AddEdges(List<EdgeMark> into, string[] edges, string type)
        {
            if (edges == null) return;
            foreach (var e in edges)
            {
                var parts = e.Split('|'); if (parts.Length != 2) continue;
                into.Add(new EdgeMark(DemoEngine.Parse(parts[0].Trim()), DemoEngine.Parse(parts[1].Trim()), type));
            }
        }

        /// <summary>The rule line on the order card, from the special lines the level uses.</summary>
        public static string RuleText(DemoLevel item)
        {
            var lines = new List<string>();
            if (item.walls.Count > 0) lines.Add("A golden wall splits the frame: no patch may cross it.");
            if (item.marks.Any(m => m.type == "delta")) lines.Add("Delta line: the patches on either side must be different shapes.");
            if (item.marks.Any(m => m.type == "ohm")) lines.Add("Ohm line: the patches on either side must be the same shape.");
            if (lines.Count == 0) return "Cover every cell of the frame with the patterns in the tray.";
            if (lines.Count == 1) return lines[0];
            // Levels that mix lines: one short line each so the order card stays readable.
            return string.Join("\n", lines.Select(l => l.Replace("A golden wall splits the frame: no", "Wall: no").Replace(" on either side", "")));
        }

        // ------------------------------------------------------------------ route
        static int MainBefore(int index) { for (int i = index - 1; i >= 0; i--) if (!route[i].bonus) return route[i].id; return 0; }

        /// <summary>A main order opens when the main order before it is done; a bonus order when its unlockAfter order is done.</summary>
        public static bool Unlocked(int id, ICollection<int> done, bool teacher = false)
        {
            Ensure();
            if (teacher) return true;
            int i = route.FindIndex(s => s.id == id); if (i < 0) return false;
            int need = route[i].bonus && route[i].unlockAfter > 0 ? route[i].unlockAfter : MainBefore(i);
            return need == 0 || done.Contains(need);
        }

        /// <summary>"Next order" after finishing a level: the next main order (a bonus order leads to the next order in the list). Null = the route is complete.</summary>
        public static int? Next(int id)
        {
            Ensure();
            int i = route.FindIndex(s => s.id == id); if (i < 0) return null;
            for (int k = i + 1; k < route.Count; k++) if (route[i].bonus || !route[k].bonus) return route[k].id;
            return null;
        }

        /// <summary>Hints: always on bonus orders, and everywhere once the first bonus order is done.</summary>
        public static bool HintAvailable(int id, ICollection<int> done)
        {
            Ensure();
            var first = route.FirstOrDefault(s => s.bonus);
            return route.Any(s => s.id == id && s.bonus) || (first != null && done.Contains(first.id));
        }

        // ------------------------------------------------------------------ economy
        /// <summary>First-clear coins by difficulty: Easy, Gentle, Medium, Tricky, Expert.</summary>
        static readonly int[] RewardByDifficulty = { 10, 15, 20, 30, 40 };
        /// <summary>Coins a new save starts with.</summary>
        public const int StartingCoins = 100;
        /// <summary>Free hints per map chapter; after that each hint costs HintPrice coins.</summary>
        public const int FreeHintsPerChapter = 3;
        public const int HintPrice = 20;

        /// <summary>Coins for the first clear of an order (bonus orders × 1.5, rounded). Replays give nothing.</summary>
        public static int Reward(int id)
        {
            Ensure();
            var s = route.FirstOrDefault(r => r.id == id); if (s == null) return 0;
            int coins = RewardByDifficulty[Mathf.Clamp(s.difficulty, 1, 5) - 1];
            return s.bonus ? Mathf.RoundToInt(coins * 1.5f) : coins;
        }

        /// <summary>Map chapter (0-based) of an order, or -1 when the id is unknown.</summary>
        public static int ChapterOf(int id)
        {
            Ensure();
            for (int c = 0; c < chapters.Length; c++) if (Array.IndexOf(chapters[c], id) >= 0) return c;
            return -1;
        }
    }
}
