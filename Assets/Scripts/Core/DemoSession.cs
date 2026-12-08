using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Core
{
    /// <summary>
    /// One play session of a demo level: board state, undo/redo, selected template, tool mode and colour.
    /// Mirrors app.js (place / paint / seam / erase, R rotate, F flip, check, hint). Survives pause screens.
    /// </summary>
    public sealed class DemoSession
    {
        public const int ColorCount = 6;
        public enum Mode { Place, Paint, Seam, Erase }

        public DemoLevel Level { get; }
        public DemoState State { get; private set; } = new DemoState();
        readonly List<DemoState> history = new List<DemoState>();
        readonly List<DemoState> redo = new List<DemoState>();
        public int Selected { get; private set; }
        public List<Vector2Int> Shape { get; private set; }
        public int Color { get; set; }
        public Mode CurrentMode { get; set; } = Mode.Place;
        public bool Won { get; private set; }
        public bool Checking { get; set; }
        public int Placements { get; private set; }
        // Session statistics (records, quests, achievements)
        public float Elapsed;
        public int HintsUsed, Undos, Painted, Seams, Checks;
        public bool CanUndo => history.Count > 0 && !Won;
        public bool CanRedo => redo.Count > 0 && !Won;

        public DemoSession(DemoLevel level)
        {
            Level = level;
            Shape = new List<Vector2Int>(level.bank[0]);
        }

        public void SelectTemplate(int index)
        {
            Selected = Mathf.Clamp(index, 0, Level.bank.Count - 1);
            Shape = new List<Vector2Int>(Level.bank[Selected]);
            CurrentMode = Mode.Place;
        }

        /// <summary>Select the template matching <paramref name="cells"/> in exactly that orientation (used by hints).</summary>
        public void SelectFor(List<Vector2Int> cells)
        {
            string canon = DemoEngine.Canonical(cells);
            int i = Level.bank.FindIndex(s => DemoEngine.Canonical(s) == canon);
            if (i < 0) return;
            Selected = i; Shape = DemoEngine.Normalize(cells); CurrentMode = Mode.Place;
        }

        public void Rotate() { Shape = DemoEngine.Rotate(Shape); }
        public void Flip() { Shape = DemoEngine.Flip(Shape); }

        public DemoResult Validate() => DemoEngine.Validate(Level, State);

        void Checkpoint() { history.Add(State.Copy()); redo.Clear(); }

        public List<Vector2Int> Anchored(Vector2Int anchor) => DemoEngine.Anchored(Shape, anchor);

        /// <summary>Places the selected template with its first cell at <paramref name="anchor"/>. Returns an error text or null.</summary>
        public string Place(Vector2Int anchor)
        {
            if (Won) return null;
            var cells = Anchored(anchor);
            var error = DemoEngine.CanPlace(Level, State, cells);
            if (error != null) return error;
            Checkpoint();
            State.pieces.Add(new DemoPiece { cells = cells, color = Color });
            Color = (Color + 1) % ColorCount;
            Placements++;
            AfterChange();
            return null;
        }

        /// <summary>Removes the whole piece covering <paramref name="cell"/> (and its cut lines).</summary>
        public bool Erase(Vector2Int cell)
        {
            if (Won) return false;
            int i = State.pieces.FindIndex(p => p.cells.Contains(cell));
            if (i < 0) return false;
            Checkpoint();
            var removed = new HashSet<string>(State.pieces[i].cells.Select(DemoEngine.Key));
            State.pieces.RemoveAt(i);
            State.cuts.RemoveAll(c => c.Split('|').Any(removed.Contains));
            AfterChange();
            return true;
        }

        /// <summary>Whether a painted cell may extend the current draft (same rules as app.js addDraft).</summary>
        public bool CanExtendDraft(List<Vector2Int> draft, Vector2Int c)
        {
            if (draft.Contains(c)) return false;
            if (DemoEngine.CanPlace(Level, State, new List<Vector2Int> { c }) != null) return false;
            if (draft.Count > 0 && !draft.Any(p => Mathf.Abs(p.x - c.x) + Mathf.Abs(p.y - c.y) == 1)) return false;
            var points = new HashSet<Vector2Int>(draft) { c };
            if (Level.walls.Any(w => points.Contains(w.a) && points.Contains(w.b))) return false;
            return true;
        }

        public void CommitDraft(List<Vector2Int> draft)
        {
            if (Won || draft.Count == 0) return;
            Checkpoint();
            State.pieces.Add(new DemoPiece { cells = new List<Vector2Int>(draft), color = Color });
            Color = (Color + 1) % ColorCount;
            Painted++;
            AfterChange();
        }

        public string Seam(Vector2Int a, Vector2Int b)
        {
            if (Won) return null;
            var before = State.Copy();
            var error = DemoEngine.Seam(Level, State, a, b);
            if (error != null) return error;
            history.Add(before); redo.Clear();
            Seams++;
            AfterChange();
            return null;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            Undos++;
            redo.Add(State.Copy());
            State = history[history.Count - 1]; history.RemoveAt(history.Count - 1);
            AfterChange();
            return true;
        }

        public bool Redo()
        {
            if (!CanRedo) return false;
            history.Add(State.Copy());
            State = redo[redo.Count - 1]; redo.RemoveAt(redo.Count - 1);
            AfterChange();
            return true;
        }

        void AfterChange()
        {
            if (Validate().win) Won = true;
        }

        public int PieceAt(Vector2Int cell) => State.pieces.FindIndex(p => p.cells.Contains(cell));

        // ---------------------------------------------------------------- paint-by-colour (Candy Quilt table)
        // Every cell carries a thread colour; touching cells of one colour form a patch (walls always split patches).
        DemoState strokeStart;

        public Dictionary<Vector2Int, int> PaintMap()
        {
            var map = new Dictionary<Vector2Int, int>();
            foreach (var p in State.pieces) foreach (var c in p.cells) map[c] = p.color;
            return map;
        }

        /// <summary>Start of a finger stroke: the whole stroke becomes one undo step (only if it changes something).</summary>
        public void BeginStroke() { strokeStart = State.Copy(); }
        public void EndStroke() { strokeStart = null; }

        /// <summary>Paints cells with a colour (or clears them with -1) and regroups the patches.</summary>
        public bool PaintCells(IEnumerable<Vector2Int> cells, int color)
        {
            if (Won) return false;
            var allowed = new HashSet<Vector2Int>(Level.board);
            var map = PaintMap(); bool changed = false;
            foreach (var c in cells)
            {
                if (!allowed.Contains(c)) continue;
                if (color < 0) { if (map.Remove(c)) changed = true; }
                else if (!map.TryGetValue(c, out var old) || old != color) { map[c] = color; changed = true; }
            }
            if (!changed) return false;
            if (strokeStart != null) { history.Add(strokeStart); redo.Clear(); strokeStart = null; }
            else Checkpoint();
            Rebuild(map);
            Painted++;
            AfterChange();
            return true;
        }

        /// <summary>Cells reachable from <paramref name="start"/> through cells of the same colour (or all empty), never across walls.</summary>
        public List<Vector2Int> RegionAt(Vector2Int start)
        {
            var map = PaintMap(); var allowed = new HashSet<Vector2Int>(Level.board);
            var result = new List<Vector2Int>(); if (!allowed.Contains(start)) return result;
            int value = map.TryGetValue(start, out var v) ? v : -1;
            var seen = new HashSet<Vector2Int> { start }; var stack = new Stack<Vector2Int>(); stack.Push(start);
            while (stack.Count > 0)
            {
                var c = stack.Pop(); result.Add(c);
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var n = c + d;
                    if (seen.Contains(n) || !allowed.Contains(n) || Walled(c, n)) continue;
                    int nv = map.TryGetValue(n, out var x) ? x : -1;
                    if (nv != value) continue;
                    seen.Add(n); stack.Push(n);
                }
            }
            return result;
        }

        public bool Walled(Vector2Int a, Vector2Int b) => Level.walls.Any(w => (w.a == a && w.b == b) || (w.a == b && w.b == a));

        void Rebuild(Dictionary<Vector2Int, int> map)
        {
            var pieces = new List<DemoPiece>(); var seen = new HashSet<Vector2Int>();
            foreach (var cell in Level.board)
            {
                if (seen.Contains(cell) || !map.TryGetValue(cell, out var color)) continue;
                var piece = new DemoPiece { color = color }; var stack = new Stack<Vector2Int>(); stack.Push(cell); seen.Add(cell);
                while (stack.Count > 0)
                {
                    var c = stack.Pop(); piece.cells.Add(c);
                    foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                    {
                        var n = c + d;
                        if (seen.Contains(n) || Walled(c, n) || !map.TryGetValue(n, out var nc) || nc != color) continue;
                        seen.Add(n); stack.Push(n);
                    }
                }
                pieces.Add(piece);
            }
            State.pieces = pieces; State.cuts.Clear();
        }

        /// <summary>Indices of patches that break a rule (wrong shape, special-thread mismatch).</summary>
        public HashSet<int> BadPieces()
        {
            var bad = new HashSet<int>(); var bank = Level.bank.Select(DemoEngine.Canonical).ToList();
            for (int i = 0; i < State.pieces.Count; i++) if (!bank.Contains(DemoEngine.Canonical(State.pieces[i].cells))) bad.Add(i);
            foreach (var m in Level.marks)
            {
                int a = PieceAt(m.a), b = PieceAt(m.b); if (a < 0 || b < 0) continue;
                if (a == b) { bad.Add(a); continue; }
                bool equal = DemoEngine.Canonical(State.pieces[a].cells) == DemoEngine.Canonical(State.pieces[b].cells);
                if ((m.type == "delta" && equal) || (m.type == "ohm" && !equal)) { bad.Add(a); bad.Add(b); }
            }
            return bad;
        }
    }
}
