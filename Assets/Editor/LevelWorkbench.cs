using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>Paint a solved arrangement, derive normalized patches, then verify using the runtime solver.</summary>
    public sealed class LevelWorkbench : EditorWindow
    {
        private LevelDefinition level;
        private readonly Dictionary<Vector2Int,int> paint = new Dictionary<Vector2Int,int>();
        private int brush, mode;
        private Vector2 scroll;
        private string report="Chọn hoặc tạo level. Vẽ các mảnh ở tư thế lời giải để xuất dữ liệu.";
        private SolveResult lastSolution;
        private bool showSolution;
        [MenuItem("Memory Shop/Level Workbench")]
        public static void Open()=>GetWindow<LevelWorkbench>("Level Workbench");
        private void OnEnable(){Undo.undoRedoPerformed+=Repaint;}
        private void OnDisable(){Undo.undoRedoPerformed-=Repaint;}
        private void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("TIỆM VÁ KÝ ỨC • XƯỞNG XẾP LEVEL",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1. Tạo level → 2. Vẽ khung → 3. Chọn A–I và tô từng mảnh liền cạnh → 4. Tạo mảnh từ bản vẽ → 5. Kiểm tra lời giải.\nBản vẽ là bố cục lời giải; các mảnh được chuẩn hóa và đưa về khay khi chơi. Phím chuột phải xóa màu. Công cụ không tự đo độ khó người chơi.",MessageType.Info);
            var next=(LevelDefinition)EditorGUILayout.ObjectField("Level asset",level,typeof(LevelDefinition),false);
            if(next!=level){level=next;paint.Clear();lastSolution=null;}
            EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Tạo level"))Create();if(GUILayout.Button("Nhập JSON"))Import();if(GUILayout.Button("Xuất JSON")&&level!=null)Export();EditorGUILayout.EndHorizontal();
            if(level==null){EditorGUILayout.EndScrollView();return;}
            Undo.RecordObject(level,"Edit level metadata");
            level.number=EditorGUILayout.IntField("Số level",level.number);
            level.title=EditorGUILayout.TextField("Tên",level.title);
            EditorGUILayout.LabelField("Lời nhận đơn");level.introduction=EditorGUILayout.TextArea(level.introduction,GUILayout.Height(45));
            EditorGUILayout.LabelField("Ký ức mở khóa");level.memory=EditorGUILayout.TextArea(level.memory,GUILayout.Height(60));
            int width=EditorGUILayout.IntSlider("Rộng",level.width,2,10),height=EditorGUILayout.IntSlider("Cao",level.height,2,10);
            if(width!=level.width||height!=level.height)
            {
                level.width=width;level.height=height;level.target.RemoveAll(c=>c.x>=width||c.y>=height);level.seams.RemoveAll(s=>!level.target.Contains(s.a)||!level.target.Contains(s.b));
                foreach(var key in paint.Keys.Where(c=>c.x>=width||c.y>=height).ToList())paint.Remove(key);
            }
            level.allowRotate=EditorGUILayout.Toggle("Cho xoay",level.allowRotate);level.allowFlip=EditorGUILayout.Toggle("Cho lật",level.allowFlip);
            EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Khung chữ nhật")){level.target.Clear();for(int y=0;y<height;y++)for(int x=0;x<width;x++)level.target.Add(new Vector2Int(x,y));}
            if(GUILayout.Button("Xóa bản vẽ"))paint.Clear();if(GUILayout.Button("Nạp lời giải vào bản vẽ"))LoadSolution();EditorGUILayout.EndHorizontal();
            mode=GUILayout.Toolbar(mode,new[]{"Vẽ / xóa khung","Tô mảnh","Vách ngăn"});
            if(mode==1)brush=GUILayout.Toolbar(brush,new[]{"A","B","C","D","E","F","G","H","I"});
            var area=GUILayoutUtility.GetRect(width*40+20,height*40+20,GUILayout.ExpandWidth(false));
            float size=40; var ev=Event.current;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                var cell=new Vector2Int(x,y);var rect=new Rect(area.x+x*size,area.y+(height-1-y)*size,size-2,size-2);bool target=level.target.Contains(cell);
                EditorGUI.DrawRect(rect,!target?new Color(.16f,.16f,.16f):paint.TryGetValue(cell,out var n)?BuiltinLevels.Palette[n]:new Color(.81f,.77f,.65f));
                if(paint.TryGetValue(cell,out var id))GUI.Label(rect,((char)('A'+id)).ToString(),EditorStyles.boldLabel);
                if(rect.Contains(ev.mousePosition)&&(ev.type==EventType.MouseDown||ev.type==EventType.MouseDrag))
                {
                    Undo.RecordObject(level,"Paint level");
                    if(mode==0)
                    {
                        if(ev.button==1){level.target.Remove(cell);paint.Remove(cell);level.seams.RemoveAll(s=>s.a==cell||s.b==cell);}else if(!target)level.target.Add(cell);
                    }
                    else if(mode==1&&target){if(ev.button==1)paint.Remove(cell);else paint[cell]=brush;}
                    else if(mode==2&&ev.type==EventType.MouseDown&&target)
                    {
                        Vector2 offset=ev.mousePosition-rect.center;var neighbor=cell+(Mathf.Abs(offset.x)>Mathf.Abs(offset.y)?(offset.x>0?Vector2Int.right:Vector2Int.left):(offset.y>0?Vector2Int.down:Vector2Int.up));
                        if(level.target.Contains(neighbor)){int index=level.seams.FindIndex(s=>s.Separates(cell,neighbor));if(index>=0)level.seams.RemoveAt(index);else level.seams.Add(new Seam(cell,neighbor));}
                    }
                    lastSolution=null;EditorUtility.SetDirty(level);Repaint();ev.Use();
                }
            }
            foreach(var seam in level.seams)
            {
                Vector2 a=new Vector2(area.x+(seam.a.x+.5f)*size,area.y+(height-seam.a.y-.5f)*size),b=new Vector2(area.x+(seam.b.x+.5f)*size,area.y+(height-seam.b.y-.5f)*size),mid=(a+b)*.5f;
                bool horizontal=seam.a.x==seam.b.x;EditorGUI.DrawRect(new Rect(mid.x-(horizontal?20:2),mid.y-(horizontal?2:20),horizontal?40:4,horizontal?4:40),Color.yellow);
            }
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Tạo mảnh từ bản vẽ"))Bake();
            if(GUILayout.Button("Kiểm tra / tìm lời giải"))Validate();
            if(GUILayout.Button("Lưu asset")){EditorUtility.SetDirty(level);AssetDatabase.SaveAssets();}
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(report,MessageType.None);
            EditorGUILayout.LabelField($"Khung: {level.target.Count} ô | {level.patches.Count} mảnh | {level.seams.Count} đoạn ngăn",EditorStyles.boldLabel);
            if(lastSolution!=null&&lastSolution.status==SolveStatus.Solved)
            {
                showSolution=EditorGUILayout.Foldout(showSolution,"Tọa độ lời giải (gốc dưới trái)");
                if(showSolution)foreach(var p in lastSolution.solution)EditorGUILayout.LabelField($"{p.patchId}: ({p.origin.x}, {p.origin.y}) • xoay {p.turns*90}° • lật {p.flipped}");
            }
            EditorUtility.SetDirty(level);EditorGUILayout.EndScrollView();
        }
        private void Create()
        {
            string path=EditorUtility.SaveFilePanelInProject("Tạo level","Level_New","asset","Lưu trong Assets/Resources/Levels để tự nạp.","Assets/Resources/Levels");if(string.IsNullOrEmpty(path))return;
            level=CreateInstance<LevelDefinition>();AssetDatabase.CreateAsset(level,path);paint.Clear();Selection.activeObject=level;
        }
        private void Bake()
        {
            if(level.target.Any(c=>!paint.ContainsKey(c))){report="Còn ô khung chưa tô. Mỗi ô phải thuộc đúng một mảnh.";return;}
            Undo.RecordObject(level,"Bake patches");level.patches.Clear();
            foreach(var group in paint.Where(p=>level.target.Contains(p.Key)).GroupBy(p=>p.Value).OrderBy(g=>g.Key))level.patches.Add(new PatchDefinition{id=((char)('A'+group.Key)).ToString(),color=BuiltinLevels.Palette[group.Key],cells=Geometry.Normalize(group.Select(c=>c.Key))});
            EditorUtility.SetDirty(level);Validate();
        }
        private void Validate()
        {
            var errors=level.ValidateData();if(level.number<1)errors.Add("Số level phải dương.");if(level.patches.Count>9)errors.Add("Khay UI hiện hỗ trợ tối đa 9 mảnh.");
            if(errors.Count>0){report=string.Join("\n",errors);return;}
            lastSolution=PuzzleSolver.Solve(level,null,300000,2000);
            report=$"{lastSolution.status} • {lastSolution.nodes} nút • {lastSolution.milliseconds} ms\n"+(lastSolution.status==SolveStatus.BudgetExceeded?"Hết ngân sách tìm kiếm không có nghĩa level vô nghiệm.":lastSolution.status==SolveStatus.Solved?"Có ít nhất một lời giải. Độ khó thực tế vẫn cần playtest.":"Không có lời giải với cấu hình hiện tại.");
        }
        private void LoadSolution()
        {
            Validate();if(lastSolution==null||lastSolution.status!=SolveStatus.Solved)return;
            paint.Clear();var board=new BoardModel(level);foreach(var p in lastSolution.solution){int index=level.patches.FindIndex(a=>a.id==p.patchId);foreach(var c in board.Cells(p))paint[c]=index%9;}
        }
        private void Export(){string path=EditorUtility.SaveFilePanel("Xuất level JSON","",level.name+".json","json");if(path.Length>0)File.WriteAllText(path,JsonUtility.ToJson(level,true));}
        private void Import()
        {
            string path=EditorUtility.OpenFilePanel("Nhập level JSON","","json");if(path.Length==0)return;
            var candidate=CreateInstance<LevelDefinition>();try{JsonUtility.FromJsonOverwrite(File.ReadAllText(path),candidate);var errors=candidate.ValidateData();if(errors.Count>0)throw new Exception(string.Join("\n",errors));
                string target=EditorUtility.SaveFilePanelInProject("Lưu level nhập","Level_Imported","asset","Chọn Assets/Resources/Levels");if(target.Length==0){DestroyImmediate(candidate);return;}AssetDatabase.CreateAsset(candidate,target);level=candidate;paint.Clear();
            }catch(Exception e){DestroyImmediate(candidate);report="Không nhập được: "+e.Message;}
        }
    }
}
