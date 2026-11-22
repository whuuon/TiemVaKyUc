using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Data
{
    public static class BuiltinLevels
    {
        public static readonly Color[] Palette = {
            new Color(.73f,.37f,.32f), new Color(.81f,.65f,.33f), new Color(.40f,.58f,.56f),
            new Color(.53f,.60f,.36f), new Color(.61f,.46f,.60f), new Color(.81f,.50f,.37f),
            new Color(.37f,.50f,.65f), new Color(.70f,.59f,.48f), new Color(.61f,.70f,.65f), new Color(.71f,.44f,.47f)
        };
        private static readonly string[][] Layouts = {
            new[]{"AABB","AABB","CCDD"},
            new[]{"AAAB","ACBB","CCDD"},
            new[]{"AABB","ACCB","ADCC","DDDD"},
            new[]{"AAAB","ACBB","ACDB","CCDD"},
            new[]{"AAABB","ACBBB","ACDDD","CCDDD"},
            new[]{"AABBB","AACCB","DDCCE","DDCEE"},
            new[]{"AAABB","ACBBB","ACDDD","CCDED","FFEED"},
            new[]{"AAABB","ACBBB","ACDDD","CCDED","FFEED","FFGGG"},
            new[]{"AAABBB","ACCCBD","ACECBD","FFEEED"},
            new[]{"AAABBB","ACCCBD","ACECBD","FFEEED","FFGGGD"},
            new[]{"AAABBB","ACCCBD","ACECBD","FFEEED","FFGGGD"},
            new[]{"AAABBB","ACCCBD","ACECBD","FFEEED","FFGGGD","HHHIII"},
            new[]{".AABB.","AAABBB","CCDDDE","CFDDDE","CFFEEE",".FFGG."},
            new[]{"AAABBB","ACCCBD","ACECBD","FFEEED","FFGGGD","HHHIII"},
            new[]{"AAABBC","ADDBBC","ADDDEC","FFEEEC","FFGGGC","HHHIII"}
        };
        private static readonly string[] Titles = {"Mũi kim đầu tiên","Chiếc khăn của bà","Góc sân tuổi nhỏ","Một chiều mưa","Màu nắng trên hiên","Lá thư chưa gửi","Áo cũ mùa đông","Những ngày xa nhà","Hẹn ở ga tàu","Tấm chăn đoàn tụ","Đường chỉ mới","Ngăn nắp yêu thương","Khuyết một góc trời","Vết nối thời gian","Giữ lại hơi ấm"};
        public static List<LevelDefinition> Create()
        {
            var levels = new List<LevelDefinition>();
            for (int i = 0; i < Layouts.Length; i++)
            {
                var level = ScriptableObject.CreateInstance<LevelDefinition>(); level.number = i + 1;
                level.title = Titles[i]; level.width = Layouts[i][0].Length; level.height = Layouts[i].Length;
                level.introduction = i == 0 ? "Chọn một mảnh vải ở khay bên phải, rồi đặt lên khung. Mình bắt đầu từ những mũi vá thật nhỏ nhé." : i >= 10 ? "Đường chỉ vàng là vách ngăn. Mỗi mảnh vải phải nằm hoàn toàn về một phía của đường ngăn." : "Xoay và lật từng mảnh, tìm chỗ vừa vặn để nối lại một câu chuyện cũ.";
                level.memory = "“" + Titles[i] + "”\n\n" + new[]{"Bà bảo: đồ vật cũ giữ hộ mình những ngày không thể quay lại. Tôi giữ chiếc khăn, như giữ một cái ôm.","Mùi nắng vẫn còn trên tấm vải. Bỗng nhiên, căn nhà xa xôi ấy lại gần thêm một chút.","Không phải vết rách nào cũng cần giấu đi. Có những đường vá làm câu chuyện trở nên đẹp hơn."}[i % 3];
                var groups = new SortedDictionary<char, List<Vector2Int>>();
                for (int y = 0; y < level.height; y++) for (int x = 0; x < level.width; x++)
                {
                    char symbol = Layouts[i][level.height - y - 1][x]; if (symbol == '.') continue;
                    var cell = new Vector2Int(x, y); level.target.Add(cell);
                    if (!groups.ContainsKey(symbol)) groups[symbol] = new List<Vector2Int>(); groups[symbol].Add(cell);
                }
                foreach (var group in groups) level.patches.Add(new PatchDefinition { id = group.Key.ToString(), color = Palette[(group.Key - 'A') % Palette.Length], cells = Geometry.Normalize(group.Value) });
                if (i >= 10) foreach (var cell in level.target) foreach (var d in new[]{Vector2Int.right,Vector2Int.up})
                {
                    var next = cell + d; if (!level.target.Contains(next)) continue;
                    char a = Layouts[i][level.height-cell.y-1][cell.x], b = Layouts[i][level.height-next.y-1][next.x];
                    // Selected boundaries between known solution pieces; every authored board remains solvable.
                    if (a != b && (cell.x == 2 || (i >= 13 && cell.y == 2))) level.seams.Add(new Seam(cell, next));
                }
                levels.Add(level);
            }
            return levels;
        }
    }
}
