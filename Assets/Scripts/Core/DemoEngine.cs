using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Core
{
    /// <summary>Special edge between two cells: a fixed wall, or a Delta/Ohm marker.</summary>
    [Serializable]
    public sealed class EdgeMark
    {
        public Vector2Int a, b;
        public string type; // "wall", "delta", "ohm"
        public EdgeMark(Vector2Int a, Vector2Int b, string type) { this.a = a; this.b = b; this.type = type; }
    }

    /// <summary>One level of the original Memory Repair Shop demo. Coordinates: x right, y DOWN.</summary>
    public sealed class DemoLevel
    {
        public int id, difficulty;
        public string name, title, brief, provenance;
        public bool optional;
        public int width, height;
        public List<Vector2Int> board = new List<Vector2Int>();
        public List<List<Vector2Int>> bank = new List<List<Vector2Int>>();      // reusable templates
        public List<List<Vector2Int>> solution = new List<List<Vector2Int>>();  // reference answer
        public List<EdgeMark> walls = new List<EdgeMark>();
        public List<EdgeMark> marks = new List<EdgeMark>();
        public int sourceRow;
    }

    public sealed class DemoPiece
    {
        public List<Vector2Int> cells = new List<Vector2Int>();
        public int color;
        public DemoPiece Copy() => new DemoPiece { cells = new List<Vector2Int>(cells), color = color };
    }

    public sealed class DemoState
    {
        public List<DemoPiece> pieces = new List<DemoPiece>();
        public List<string> cuts = new List<string>();
        public DemoState Copy() => new DemoState { pieces = pieces.Select(p => p.Copy()).ToList(), cuts = new List<string>(cuts) };
    }

    public sealed class DemoIssue { public string code, text; }
    public sealed class DemoResult
    {
        public bool win; public int filled, total;
        public List<DemoIssue> issues = new List<DemoIssue>();
    }
    public sealed class DemoSolve
    {
        public string status; // solved, unsolvable, limit
        public List<List<Vector2Int>> solution = new List<List<Vector2Int>>();
        public int nodes;
    }

    /// <summary>Port of the demo's engine.js: shape identity under rotation/flip, rules, seams and hint solver.</summary>
    public static class DemoEngine
    {
        public static string Key(Vector2Int c) => c.x + "," + c.y;
        public static string Edge(Vector2Int a, Vector2Int b)
        {
            string ka = Key(a), kb = Key(b);
            return string.CompareOrdinal(ka, kb) <= 0 ? ka + "|" + kb : kb + "|" + ka;
        }
        public static List<Vector2Int> Normalize(IEnumerable<Vector2Int> source)
        {
            var c = source.ToList(); if (c.Count == 0) return c;
            int x = c.Min(p => p.x), y = c.Min(p => p.y);
            return c.Select(p => new Vector2Int(p.x - x, p.y - y)).OrderBy(p => p.y).ThenBy(p => p.x).ToList();
        }
        /// <summary>(x,y) → (−y,x) in a y-down grid: a clockwise quarter turn on screen.</summary>
        public static List<Vector2Int> Rotate(List<Vector2Int> c) => Normalize(c.Select(p => new Vector2Int(-p.y, p.x)));
        public static List<Vector2Int> Flip(List<Vector2Int> c) => Normalize(c.Select(p => new Vector2Int(-p.x, p.y)));
        public static string Signature(IEnumerable<Vector2Int> c) => string.Join(";", Normalize(c).Select(Key));
        public static string Canonical(IEnumerable<Vector2Int> cells)
        {
            var a = Normalize(cells); var values = new List<string>();
            for (int i = 0; i < 4; i++) { values.Add(Signature(a)); values.Add(Signature(Flip(a))); a = Rotate(a); }
            values.Sort(string.CompareOrdinal);
            return values[0];
        }
        public static List<List<Vector2Int>> Templates(IEnumerable<List<Vector2Int>> raw)
        {
            var seen = new HashSet<string>(); var result = new List<List<Vector2Int>>();
            foreach (var c in raw) { if (seen.Add(Canonical(c))) result.Add(Normalize(c)); }
            return result;
        }
        static readonly Vector2Int[] Dirs = { new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1) };

        public static List<List<Vector2Int>> Components(IEnumerable<Vector2Int> cells, IEnumerable<string> cuts = null)
        {
            var unseen = new HashSet<Vector2Int>(cells);
            var ban = new HashSet<string>(cuts ?? Enumerable.Empty<string>());
            var parts = new List<List<Vector2Int>>();
            while (unseen.Count > 0)
            {
                var start = unseen.First(); unseen.Remove(start);
                var stack = new Stack<Vector2Int>(); stack.Push(start); var part = new List<Vector2Int>();
                while (stack.Count > 0)
                {
                    var a = stack.Pop(); part.Add(a);
                    foreach (var d in Dirs)
                    {
                        var b = a + d;
                        if (unseen.Contains(b) && !ban.Contains(Edge(a, b))) { unseen.Remove(b); stack.Push(b); }
                    }
                }
                parts.Add(part);
            }
            return parts;
        }

        public static DemoResult Validate(DemoLevel level, DemoState state)
        {
            var allowed = new HashSet<Vector2Int>(level.board);
            var occupied = new Dictionary<Vector2Int, int>();
            var r = new DemoResult();
            var bank = level.bank.Select(Canonical).ToList();
            for (int i = 0; i < state.pieces.Count; i++)
            {
                var p = state.pieces[i];
                if (p.cells.Count == 0 || Components(p.cells).Count != 1) r.issues.Add(new DemoIssue { code = "connected", text = "Every patch must be connected edge to edge." });
                if (!bank.Contains(Canonical(p.cells))) r.issues.Add(new DemoIssue { code = "shape", text = "A patch doesn't match any pattern in the tray." });
                foreach (var c in p.cells)
                {
                    if (!allowed.Contains(c)) r.issues.Add(new DemoIssue { code = "outside", text = "A patch hangs outside the frame." });
                    if (occupied.ContainsKey(c)) r.issues.Add(new DemoIssue { code = "overlap", text = "Two patches overlap." });
                    occupied[c] = i;
                }
            }
            foreach (var cut in state.cuts)
            {
                var parts = cut.Split('|'); var a = Parse(parts[0]); var b = Parse(parts[1]);
                if (occupied.TryGetValue(a, out var ia) && occupied.TryGetValue(b, out var ib) && ia == ib)
                    r.issues.Add(new DemoIssue { code = "seam", text = "A seam doesn't fully separate two patches." });
            }
            foreach (var w in level.walls)
                if (occupied.TryGetValue(w.a, out var ia) && occupied.TryGetValue(w.b, out var ib) && ia == ib)
                    r.issues.Add(new DemoIssue { code = "wall", text = "A patch crosses a wall." });
            foreach (var m in level.marks)
            {
                if (!occupied.TryGetValue(m.a, out var ia) || !occupied.TryGetValue(m.b, out var ib)) continue;
                if (ia == ib) { r.issues.Add(new DemoIssue { code = "marker", text = "Special threads must sit between two patches." }); continue; }
                bool equal = Canonical(state.pieces[ia].cells) == Canonical(state.pieces[ib].cells);
                if (m.type == "delta" && equal) r.issues.Add(new DemoIssue { code = "delta", text = "Delta needs two different shapes." });
                if (m.type == "ohm" && !equal) r.issues.Add(new DemoIssue { code = "ohm", text = "Ohm needs two matching shapes." });
            }
            r.filled = occupied.Keys.Count(allowed.Contains);
            r.total = allowed.Count;
            r.win = r.filled == r.total && r.issues.Count == 0;
            return r;
        }

        public static Vector2Int Parse(string k) { var p = k.Split(','); return new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }

        public static string CanPlace(DemoLevel level, DemoState state, List<Vector2Int> cells)
        {
            var board = new HashSet<Vector2Int>(level.board);
            var used = new HashSet<Vector2Int>(state.pieces.SelectMany(p => p.cells));
            var points = new HashSet<Vector2Int>(cells);
            if (cells.Any(c => !board.Contains(c))) return "That patch hangs outside the frame.";
            if (cells.Any(used.Contains)) return "That spot is taken. Remove the old patch first.";
            if (level.walls.Any(w => points.Contains(w.a) && points.Contains(w.b))) return "Patches can't cross a wall.";
            return null;
        }

        /// <summary>Adds/removes a cut on edge a-b, or merges two pieces across it. Mutates the state.</summary>
        public static string Seam(DemoLevel level, DemoState state, Vector2Int a, Vector2Int b)
        {
            if (Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y) != 1) return "Pick an edge between two neighbouring cells.";
            string e = Edge(a, b);
            if (level.walls.Any(w => Edge(w.a, w.b) == e) || level.marks.Any(m => Edge(m.a, m.b) == e)) return "The order's fixed lines can't be removed.";
            int i = state.pieces.FindIndex(p => p.cells.Contains(a)), j = state.pieces.FindIndex(p => p.cells.Contains(b));
            if (i < 0 || j < 0) return "Paint fabric on both sides before editing a seam.";
            if (i != j)
            {
                var cells = state.pieces[i].cells.Concat(state.pieces[j].cells).ToList(); int color = state.pieces[i].color;
                var keep = state.pieces.Where((p, n) => n != i && n != j).ToList();
                state.cuts.RemoveAll(c => c == e);
                keep.AddRange(Components(cells, state.cuts).Select(c => new DemoPiece { cells = c, color = color }));
                state.pieces = keep;
            }
            else
            {
                if (state.cuts.Contains(e)) state.cuts.RemoveAll(c => c == e); else state.cuts.Add(e);
                var p = state.pieces[i]; state.pieces.RemoveAt(i);
                state.pieces.AddRange(Components(p.cells, state.cuts).Select(c => new DemoPiece { cells = c, color = p.color }));
            }
            return null;
        }

        /// <summary>Cells of a template placed so its first cell (reading order) lands on <paramref name="anchor"/>.</summary>
        public static List<Vector2Int> Anchored(List<Vector2Int> shape, Vector2Int anchor)
        {
            var a = shape[0];
            return shape.Select(c => c + anchor - a).ToList();
        }

        // ---------------------------------------------------------------- solver (exact cover with MRV)
        struct Mask : IEquatable<Mask>
        {
            public ulong lo, hi;
            public void Set(int i) { if (i < 64) lo |= 1UL << i; else hi |= 1UL << (i - 64); }
            public bool Has(int i) => i < 64 ? (lo & (1UL << i)) != 0 : (hi & (1UL << (i - 64))) != 0;
            public bool Intersects(Mask o) => (lo & o.lo) != 0 || (hi & o.hi) != 0;
            public Mask Or(Mask o) => new Mask { lo = lo | o.lo, hi = hi | o.hi };
            public bool Equals(Mask o) => lo == o.lo && hi == o.hi;
            public override bool Equals(object obj) => obj is Mask m && Equals(m);
            public override int GetHashCode() => lo.GetHashCode() * 397 ^ hi.GetHashCode();
        }
        sealed class Candidate { public List<Vector2Int> cells; public Mask mask; }

        public static DemoSolve Solve(DemoLevel level, DemoState state, int maxNodes = 50000)
        {
            var result = new DemoSolve();
            if (Validate(level, state).issues.Count > 0) { result.status = "unsolvable"; return result; }
            var board = level.board;
            if (board.Count > 128) { result.status = "limit"; return result; }
            var index = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < board.Count; i++) index[board[i]] = i;
            Mask MaskOf(IEnumerable<Vector2Int> cells) { var m = new Mask(); foreach (var c in cells) m.Set(index[c]); return m; }
            var all = new Mask(); for (int i = 0; i < board.Count; i++) all.Set(i);
            var used = MaskOf(state.pieces.SelectMany(p => p.cells).Where(index.ContainsKey));
            var byCell = board.Select(_ => new List<Candidate>()).ToList();
            var seen = new HashSet<string>();
            foreach (var template in level.bank)
            {
                var s = template;
                for (int r = 0; r < 4; r++)
                {
                    foreach (var variant in new[] { s, Flip(s) })
                        foreach (var at in board)
                        {
                            var cells = Anchored(variant, at);
                            if (CanPlace(level, state, cells) != null) continue;
                            string id = Signature(cells) + "@" + cells.Min(c => c.x) + "," + cells.Min(c => c.y);
                            if (!seen.Add(id)) continue;
                            var cand = new Candidate { cells = cells, mask = MaskOf(cells) };
                            foreach (var c in cells) byCell[index[c]].Add(cand);
                        }
                    s = Rotate(s);
                }
            }
            int nodes = 0; bool limited = false; bool special = level.marks.Count > 0;
            var failed = new HashSet<Mask>();
            List<List<Vector2Int>> Search(Mask occupied, List<List<Vector2Int>> added)
            {
                if (++nodes > maxNodes) { limited = true; return null; }
                if (occupied.Equals(all))
                {
                    var test = state.Copy(); foreach (var c in added) test.pieces.Add(new DemoPiece { cells = c });
                    return Validate(level, test).win ? added : null;
                }
                if (!special && failed.Contains(occupied)) return null;
                List<Candidate> choices = null;
                for (int i = 0; i < board.Count; i++)
                {
                    if (occupied.Has(i)) continue;
                    var options = byCell[i].Where(c => !c.mask.Intersects(occupied)).ToList();
                    if (options.Count == 0) { if (!special) failed.Add(occupied); return null; }
                    if (choices == null || options.Count < choices.Count) choices = options;
                    if (choices.Count == 1) break;
                }
                foreach (var c in choices)
                {
                    var next = new List<List<Vector2Int>>(added) { c.cells };
                    if (special)
                    {
                        var test = state.Copy(); foreach (var n in next) test.pieces.Add(new DemoPiece { cells = n });
                        if (Validate(level, test).issues.Count > 0) continue;
                    }
                    var answer = Search(occupied.Or(c.mask), next);
                    if (answer != null) return answer;
                    if (limited) return null;
                }
                if (!special) failed.Add(occupied);
                return null;
            }
            var found = Search(used, new List<List<Vector2Int>>());
            result.nodes = nodes;
            if (found != null) { result.status = "solved"; result.solution = found; }
            else result.status = limited ? "limit" : "unsolvable";
            return result;
        }
    }
}
