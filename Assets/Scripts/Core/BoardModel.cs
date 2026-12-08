using System;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Data;
using UnityEngine;

namespace MemoryShop.Core
{
    [Serializable]
    public sealed class Placement
    {
        public string patchId;
        public Vector2Int origin;
        public int turns;
        public bool flipped;
        public Placement Copy() => new Placement { patchId = patchId, origin = origin, turns = turns, flipped = flipped };
    }

    /// <summary>Pure board rules. UI, audio and persistence never participate in validation.</summary>
    public sealed class BoardModel
    {
        public LevelDefinition Level { get; }
        private readonly Dictionary<string, Placement> placed = new Dictionary<string, Placement>();
        private readonly HashSet<Vector2Int> target;
        private readonly Stack<List<Placement>> history = new Stack<List<Placement>>();
        public IEnumerable<Placement> Placements => placed.Values.Select(p => p.Copy());
        public int PlacedCount => placed.Count;
        public int CoveredCount => placed.Values.Sum(p => Cells(p).Count);
        public bool CanUndo => history.Count > 0;
        public bool IsComplete => placed.Count == Level.patches.Count && CoveredCount == target.Count;
        public event Action Changed;
        public BoardModel(LevelDefinition level) { Level = level; target = new HashSet<Vector2Int>(level.target); }
        public List<Vector2Int> Cells(Placement p) => Geometry.Transform(Level.patches.First(x => x.id == p.patchId).cells, p.turns, p.flipped).Select(c => c + p.origin).ToList();
        public bool IsPlaced(string id) => placed.ContainsKey(id);
        public Placement At(Vector2Int cell) => placed.Values.FirstOrDefault(p => Cells(p).Contains(cell))?.Copy();
        public bool CanPlace(Placement p, out string reason)
        {
            if(p==null){reason="Chưa chọn mảnh vải.";return false;}
            var patch = Level.patches.FirstOrDefault(x => x.id == p.patchId);
            if (patch == null) { reason = "Không tìm thấy mảnh vải."; return false; }
            if ((!Level.allowRotate && p.turns % 4 != 0) || (!Level.allowFlip && p.flipped)) { reason = "Màn này chưa cho phép thao tác đó."; return false; }
            var cells = Cells(p); var occupied = new HashSet<Vector2Int>(placed.Values.Where(x => x.patchId != p.patchId).SelectMany(Cells));
            if (cells.Any(c => !target.Contains(c))) { reason = "Mảnh vải nằm ngoài khung."; return false; }
            if (cells.Any(occupied.Contains)) { reason = "Hai mảnh vải đang chồng lên nhau."; return false; }
            var set = new HashSet<Vector2Int>(cells);
            if (Level.seams.Any(s => set.Contains(s.a) && set.Contains(s.b))) { reason = "Mảnh vải không thể băng qua đường ngăn."; return false; }
            reason = "Vừa khít!"; return true;
        }
        public bool TryPlace(Placement p, out string reason)
        {
            if (!CanPlace(p, out reason)) return false;
            if (placed.TryGetValue(p.patchId, out var old) && Geometry.Key(Cells(old)) == Geometry.Key(Cells(p)) && old.origin == p.origin) { reason="Mảnh vải đang ở vị trí này."; return false; }
            SaveUndo(); placed[p.patchId] = p.Copy(); Changed?.Invoke(); return true;
        }
        public bool Remove(string id) { if (!placed.ContainsKey(id)) return false; SaveUndo(); placed.Remove(id); Changed?.Invoke(); return true; }
        public bool Undo() { if (history.Count == 0) return false; Restore(history.Pop()); return true; }
        public void Reset() { if (placed.Count == 0) return; SaveUndo(); placed.Clear(); Changed?.Invoke(); }
        public List<Placement> Snapshot() => placed.Values.Select(p => p.Copy()).ToList();
        private void SaveUndo() => history.Push(Snapshot());
        private void Restore(List<Placement> snapshot) { placed.Clear(); foreach (var p in snapshot) placed.Add(p.patchId, p.Copy()); Changed?.Invoke(); }
    }
}
