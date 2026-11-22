using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using MemoryShop.Data;
using UnityEngine;

namespace MemoryShop.Core
{
    public enum SolveStatus { Solved, Impossible, BudgetExceeded, Invalid }
    public sealed class SolveResult
    {
        public SolveStatus status;
        public List<Placement> solution = new List<Placement>();
        public int nodes;
        public long milliseconds;
    }
    /// <summary>Exact-cover search, choosing the uncovered cell with fewest legal options (MRV).</summary>
    public static class PuzzleSolver
    {
        private sealed class Candidate { public Placement p; public List<Vector2Int> cells; }
        public static SolveResult Solve(LevelDefinition level, IEnumerable<Placement> fixedPlacements = null, int maxNodes = 150000, int maxMilliseconds = 1500)
        {
            var result = new SolveResult(); var clock = Stopwatch.StartNew();
            if (level.ValidateData().Count > 0) { result.status = SolveStatus.Invalid; return result; }
            var board = new BoardModel(level);
            if (fixedPlacements != null) foreach (var p in fixedPlacements) if (!board.TryPlace(p, out _)) { result.status = SolveStatus.Invalid; return result; }
            var occupied = new HashSet<Vector2Int>(board.Placements.SelectMany(board.Cells));
            var used = new HashSet<string>(board.Placements.Select(p => p.patchId));
            var path = board.Snapshot(); var candidates = new List<Candidate>();
            foreach (var patch in level.patches.Where(p => !used.Contains(p.id)))
            {
                var variants = new HashSet<string>();
                for (int f = 0; f < (level.allowFlip ? 2 : 1); f++) for (int r = 0; r < (level.allowRotate ? 4 : 1); r++)
                {
                    var local = Geometry.Transform(patch.cells, r, f == 1);
                    if (!variants.Add(Geometry.Key(local))) continue;
                    for (int y = 0; y < level.height; y++) for (int x = 0; x < level.width; x++)
                    {
                        var p = new Placement { patchId = patch.id, origin = new Vector2Int(x, y), turns = r, flipped = f == 1 };
                        if (board.CanPlace(p, out _)) candidates.Add(new Candidate { p = p, cells = board.Cells(p) });
                    }
                }
            }
            var lookup = level.target.ToDictionary(c => c, c => candidates.Where(p => p.cells.Contains(c)).ToList());
            bool exhausted = false;
            bool Search()
            {
                result.nodes++;
                if (result.nodes > maxNodes || clock.ElapsedMilliseconds > maxMilliseconds) { exhausted = true; return false; }
                if (occupied.Count == level.target.Count) return used.Count == level.patches.Count;
                List<Candidate> best = null;
                foreach (var cell in level.target)
                {
                    if (occupied.Contains(cell)) continue;
                    var choices = lookup[cell].Where(c => !used.Contains(c.p.patchId) && !c.cells.Any(occupied.Contains)).ToList();
                    if (choices.Count == 0) return false;
                    if (best == null || choices.Count < best.Count) best = choices;
                    if (best.Count == 1) break;
                }
                foreach (var c in best)
                {
                    used.Add(c.p.patchId); foreach (var cell in c.cells) occupied.Add(cell); path.Add(c.p);
                    if (Search()) return true;
                    path.RemoveAt(path.Count - 1); used.Remove(c.p.patchId); foreach (var cell in c.cells) occupied.Remove(cell);
                    if (exhausted) return false;
                }
                return false;
            }
            bool success = Search(); result.milliseconds = clock.ElapsedMilliseconds;
            result.status = success ? SolveStatus.Solved : exhausted ? SolveStatus.BudgetExceeded : SolveStatus.Impossible;
            if (success) result.solution = path.Select(p => p.Copy()).ToList(); return result;
        }
    }
}
