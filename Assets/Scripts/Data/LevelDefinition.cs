using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Data
{
    [Serializable]
    public sealed class PatchDefinition
    {
        public string id;
        public Color color = new Color(.7f, .4f, .35f);
        public List<Vector2Int> cells = new List<Vector2Int>();
    }

    [Serializable]
    public struct Seam
    {
        public Vector2Int a, b;
        public Seam(Vector2Int a, Vector2Int b) { this.a = a; this.b = b; }
        public bool Separates(Vector2Int x, Vector2Int y) => (a == x && b == y) || (a == y && b == x);
    }

    [CreateAssetMenu(menuName = "Memory Shop/Level", fileName = "Level_New")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public int number = 1;
        public string title = "Mảnh ký ức mới";
        [TextArea] public string introduction = "Một tấm vải cũ đang chờ bạn vá lại.";
        [TextArea] public string memory = "Có những điều đã cũ, nhưng chưa bao giờ thôi ấm áp.";
        [Range(2, 10)] public int width = 4, height = 4;
        public bool allowRotate = true, allowFlip = true;
        public List<Vector2Int> target = new List<Vector2Int>();
        public List<PatchDefinition> patches = new List<PatchDefinition>();
        public List<Seam> seams = new List<Seam>();

        public List<string> ValidateData()
        {
            var errors = new List<string>();
            if (number < 1) errors.Add("Số level phải dương.");
            if (patches.Count > 9) errors.Add("Khay vải hỗ trợ tối đa 9 mảnh mỗi level.");
            if (width < 2 || height < 2 || width > 10 || height > 10) errors.Add("Lưới phải từ 2 đến 10 ô mỗi chiều.");
            var board = new HashSet<Vector2Int>(target);
            if (board.Count == 0 || board.Count != target.Count) errors.Add("Khung vải rỗng hoặc có ô trùng.");
            if (target.Any(c => c.x < 0 || c.y < 0 || c.x >= width || c.y >= height)) errors.Add("Ô khung nằm ngoài lưới.");
            if (patches.Count == 0 || patches.Any(p => p == null || string.IsNullOrWhiteSpace(p.id))) errors.Add("Thiếu mảnh hoặc ID.");
            var valid = patches.Where(p => p != null).ToList();
            if (valid.Select(p => p.id).Distinct().Count() != valid.Count) errors.Add("ID mảnh bị trùng.");
            foreach (var p in valid)
            {
                var cells = new HashSet<Vector2Int>(p.cells);
                if (cells.Count == 0 || cells.Count != p.cells.Count) { errors.Add("Mảnh " + p.id + " rỗng hoặc trùng ô."); continue; }
                var reached = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>(); queue.Enqueue(p.cells[0]);
                while (queue.Count > 0) { var c = queue.Dequeue(); if (!reached.Add(c)) continue; foreach (var d in Geometry.Directions) if (cells.Contains(c + d) && !reached.Contains(c + d)) queue.Enqueue(c + d); }
                if (reached.Count != cells.Count) errors.Add("Mảnh " + p.id + " không liền cạnh.");
            }
            if (valid.Sum(p => p.cells.Count) != target.Count) errors.Add("Tổng diện tích mảnh khác diện tích khung.");
            foreach (var s in seams) if (!board.Contains(s.a) || !board.Contains(s.b) || Math.Abs(s.a.x - s.b.x) + Math.Abs(s.a.y - s.b.y) != 1) errors.Add("Vách ngăn phải nối hai ô kề nhau trong khung.");
            return errors;
        }
    }

    public static class Geometry
    {
        public static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        public static List<Vector2Int> Normalize(IEnumerable<Vector2Int> source)
        {
            var cells = source.ToList(); if (cells.Count == 0) return cells;
            int x = cells.Min(c => c.x), y = cells.Min(c => c.y);
            return cells.Select(c => c - new Vector2Int(x, y)).OrderBy(c => c.y).ThenBy(c => c.x).ToList();
        }
        // y grows upwards; (x,y) -> (y,-x) is a clockwise quarter-turn.
        public static List<Vector2Int> Transform(IEnumerable<Vector2Int> cells, int turns, bool flip)
        {
            return Normalize(cells.Select(c => { if (flip) c.x = -c.x; for (int i = 0; i < ((turns % 4 + 4) % 4); i++) c = new Vector2Int(c.y, -c.x); return c; }));
        }
        public static string Key(IEnumerable<Vector2Int> cells) => string.Join(";", Normalize(cells).Select(c => c.x + "," + c.y));
    }
}
