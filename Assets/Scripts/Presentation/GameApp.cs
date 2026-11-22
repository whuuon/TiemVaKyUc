using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>Navigation and session coordinator. Rules belong to BoardModel, not this view.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        private RectTransform root, page, boardLayer, ghostLayer, modal;
        private FeelService feel;
        private SaveService save;
        private AnalyticsService analytics;
        private List<LevelDefinition> levels;
        private BoardModel board;
        private LevelDefinition level;
        private Text status, progress, selectedLabel;
        private Image progressFill;
        private Button undo, hint;
        private string selected;
        private int turns, moves, hints, invalid;
        private int levelPage;
        private bool flipped, playing, finished, dragging;
        private float zoom=1, cellSize, gridX, gridY, activeSeconds;
        private Vector2Int lastHover=new Vector2Int(-999,-999);
        private RectTransform floating;
#if MEMORYSHOP_FIREBASE
        private FirebaseAnalyticsBridge firebase;
#endif
        public void Initialize(RectTransform root,FeelService feel)
        {
            this.root=root;this.feel=feel;save=new SaveService();analytics=new AnalyticsService(save);
            levels=Resources.LoadAll<LevelDefinition>("Levels").OrderBy(l=>l.number).ToList();
            if(levels.Count==0) levels=BuiltinLevels.Create();
            ApplySettings();
#if MEMORYSHOP_FIREBASE
            firebase=gameObject.AddComponent<FirebaseAnalyticsBridge>();firebase.Initialize(analytics);
#endif
            Home();
        }
        private void ApplySettings() {feel.Volume=save.Data.soundVolume;feel.ReducedMotion=save.Data.reducedMotion;}
        private void NewPage(string title,string subtitle)
        {
            ClearModal(); if(page!=null)Destroy(page.gameObject); playing=false; selected=null;ghostLayer=null;boardLayer=null;
            page=U.Rect(root,"Page",0,0,1600,900); var cg=page.gameObject.AddComponent<CanvasGroup>();feel.Fade(cg);
            U.Panel(page,"Warm linen",0,0,1600,900,U.Cream,false);
            for(int y=0;y<900;y+=12)U.Panel(page,"Linen warp",0,y,1600,.5f,new Color(.45f,.35f,.2f,.045f),false);
            U.Panel(page,"Wood header",0,0,1600,122,U.Wood,false);
            U.Label(page,title,60,22,1250,48,32,U.Cream);
            U.Label(page,subtitle,62,76,1270,26,17,new Color(.83f,.75f,.61f));
            U.Label(page,"TIỆM VÁ KÝ ỨC   /   một mũi vá, một câu chuyện",60,855,1200,26,16,U.Wood);
        }
        public void Home()
        {
            NewPage("TIỆM VÁ KÝ ỨC","MEMORY REPAIR SHOP    •    A little care for things we love");
            U.Panel(page,"Story card",70,175,780,620,U.Moss);U.Stitch(page,70,175,780,620,new Color(.76f,.72f,.54f,.5f));
            U.Label(page,"Có những điều cũ…\nvẫn xứng đáng được nâng niu.",120,215,670,120,36,U.Cream);
            U.Label(page,"Nối những mảnh vải. Vá lại những ký ức.\nMột góc tiệm nhỏ, một chút bình yên dành cho bạn.",125,353,630,76,22,new Color(.86f,.85f,.73f));
            var art=U.Rect(page,"Patchwork quilt",185,470,500,245);
            for(int y=0;y<3;y++)for(int x=0;x<6;x++)U.PatchCell(art,x*76,y*76,76,BuiltinLevels.Palette[(x+y*2)%BuiltinLevels.Palette.Length]);
            U.Label(page,"Không đếm giờ. Không mất mạng. Cứ thong thả thôi.",122,741,660,32,19,U.Cream);
            int completed=save.Data.completed.Count(n=>levels.Any(l=>l.number==n));
            U.Label(page,"Chào mừng về tiệm",955,221,550,55,35,U.Ink);
            U.Label(page,$"{completed} / {levels.Count} kỷ niệm đã được nối lại",957,289,540,35,22,U.Moss);
            U.Button(page,completed==0?"Bắt đầu mũi vá đầu tiên":"Tiếp tục câu chuyện",960,367,510,68,()=>StartLevel(levels.FirstOrDefault(l=>!save.Data.completed.Contains(l.number)&&save.IsUnlocked(l.number))??levels[0]),feel,true);
            U.Button(page,"Chọn đơn hàng",960,455,510,60,LevelSelect,feel);
            U.Button(page,"Sổ ký ức",960,532,245,58,Gallery,feel);
            U.Button(page,"Tùy chỉnh",1225,532,245,58,Settings,feel);
            U.Button(page,"Cách chơi",960,608,510,58,()=>Instructions(null),feel);
            U.Label(page,"R  Xoay     F  Lật     Z  Hoàn tác\nKéo thả hoặc chọn mảnh rồi bấm vào lưới.",960,708,525,70,19,U.Moss);
        }
        public void LevelSelect()
        {
            NewPage("SỔ ĐƠN HÀNG","Từng mảnh vải nhỏ, nối thành một hành trình.");
            U.Button(page,"Về tiệm",1370,38,170,48,Home,feel);
            int pageCount=Mathf.Max(1,Mathf.CeilToInt(levels.Count/15f));levelPage=Mathf.Clamp(levelPage,0,pageCount-1);
            if(pageCount>1){U.Button(page,"Trang trước",65,127,170,39,()=>{levelPage--;LevelSelect();},feel).interactable=levelPage>0;U.Button(page,"Trang tiếp",1340,127,190,39,()=>{levelPage++;LevelSelect();},feel).interactable=levelPage<pageCount-1;}
            for(int local=0;local<15&&levelPage*15+local<levels.Count;local++)
            {
                var item=levels[levelPage*15+local];int col=local%5,row=local/5;float x=65+col*298,y=180+row*203;bool unlocked=save.IsUnlocked(item.number);bool done=save.Data.completed.Contains(item.number);
                var b=U.Button(page,"",x,y,278,180,()=>StartLevel(item),feel,done);b.interactable=unlocked;
                U.Label(b.transform,unlocked?$"{item.number:00}":"KHÓA",20,16,235,42,28,U.Ink);
                U.Label(b.transform,item.title,20,65,238,58,22,U.Ink);
                U.Label(b.transform,done?"ĐÃ VÁ  •  xem lại":unlocked?(item.seams.Count>0?"VÁCH NGĂN  •  nhận đơn":"GHÉP VẢI  •  nhận đơn"):"Hoàn thành đơn trước để mở",20,133,240,32,16,U.Moss);
            }
        }
        private void Gallery()
        {
            NewPage("SỔ KÝ ỨC","Những câu chuyện được giữ lại bằng kim chỉ.");U.Button(page,"Về tiệm",1370,38,170,48,Home,feel);
            int count=0;
            foreach(var item in levels.Where(l=>save.Data.completed.Contains(l.number)))
            {
                int index=count++; float x=65+(index%5)*298,y=180+(index/5)*203;
                U.Button(page,item.number.ToString("00")+"\n"+item.title,x,y,278,180,()=>Memory(item,false),feel,true);
            }
            if(count==0)U.Label(page,"Sổ còn trống. Hoàn thành đơn hàng đầu tiên\nđể tìm lại một câu chuyện nhé.",250,340,1100,130,30,U.Moss,TextAnchor.MiddleCenter);
        }
        private void Settings()
        {
            NewPage("MỘT CHÚT TÙY CHỈNH","Chọn nhịp điệu thoải mái với bạn.");U.Button(page,"Về tiệm",1370,38,170,48,Home,feel);
            U.Panel(page,"Settings",300,180,1000,600,U.Moss);
            U.Label(page,"Âm thanh thao tác",350,220,650,50,28,U.Cream);
            U.Label(page,"Âm ngắn, nhẹ. Không có nhạc nền tự phát.",350,270,820,35,20,U.Cream);
            U.Button(page,"−",350,325,80,55,()=>{save.Data.soundVolume=Mathf.Max(0,save.Data.soundVolume-.1f);save.Save();ApplySettings();Settings();},feel);
            U.Label(page,Mathf.RoundToInt(save.Data.soundVolume*100)+" %",450,325,140,55,25,U.Cream,TextAnchor.MiddleCenter);
            U.Button(page,"+",610,325,80,55,()=>{save.Data.soundVolume=Mathf.Min(1,save.Data.soundVolume+.1f);save.Save();ApplySettings();Settings();},feel);
            U.Button(page,"Giảm chuyển động: "+(save.Data.reducedMotion?"BẬT":"TẮT"),350,420,880,62,()=>{save.Data.reducedMotion=!save.Data.reducedMotion;save.Save();ApplySettings();Settings();},feel);
            U.Button(page,"Thống kê sử dụng: "+(save.Data.analyticsConsent?"BẬT":"TẮT"),350,515,880,62,()=>{save.Data.analyticsConsent=!save.Data.analyticsConsent;save.Save();
#if MEMORYSHOP_FIREBASE
                firebase.SetConsent(save.Data.analyticsConsent);
#endif
                Settings();},feel);
            U.Label(page,"Mặc định tắt. Khi bật: sự kiện màn chơi và thao tác, không gửi nội dung cá nhân.\nBản PC hiện dùng nhật ký cục bộ; Firebase được chuẩn bị cho bản mobile.",350,606,880,90,20,U.Cream);
        }
        public void StartLevel(LevelDefinition definition)
        {
            if(definition==null)return;var errors=definition.ValidateData();if(errors.Count>0){Modal("Level cần chỉnh sửa",string.Join("\n",errors),"Đóng",ClearModal);return;}
            level=definition;board=new BoardModel(level);moves=hints=invalid=0;activeSeconds=0;finished=false;zoom=1;turns=0;flipped=false;dragging=false;
            NewPage(level.number.ToString("00")+"  /  "+level.title,level.seams.Count>0?"Đường chỉ vàng ngăn mảnh vải đi qua. Hãy chú ý từng đường nối.":"Một chút kiên nhẫn, một chút khéo léo. Không cần vội.");playing=true;
            U.Button(page,"Sổ đơn",1380,36,160,49,Pause,feel);
            U.Panel(page,"Frame shadow",64,170,942,625,new Color(0,0,0,.14f));
            U.Panel(page,"Wood frame",55,161,942,625,U.Wood);U.Stitch(page,55,161,942,625,U.Gold);
            U.Panel(page,"Sewing mat",79,185,894,577,new Color(.83f,.78f,.66f));
            U.Panel(page,"Tray",1035,161,510,625,U.Moss);U.Stitch(page,1035,161,510,625,new Color(.75f,.74f,.57f,.5f));
            U.Label(page,"KHAY VẢI",1065,178,430,38,24,U.Cream);
            selectedLabel=U.Label(page,"Chọn một mảnh để bắt đầu",1065,217,430,46,18,U.Cream);
            U.Panel(page,"Progress track",82,805,890,9,new Color(.73f,.69f,.59f));
            progressFill=U.Panel(page,"Progress fill",82,805,0,9,U.Moss);
            progress=U.Label(page,"",82,820,890,32,18,U.Moss);
            status=U.Label(page,"Kéo thả, hoặc chọn mảnh rồi bấm vào lưới.",1048,803,485,46,17,U.Moss);
            U.Button(page,"R  Xoay",1060,652,220,47,Rotate,feel);
            U.Button(page,"F  Lật",1300,652,220,47,Flip,feel);
            undo=U.Button(page,"Z  Hoàn tác",1060,714,145,46,Undo,feel);
            hint=U.Button(page,"Gợi ý",1217,714,145,46,Hint,feel);
            U.Button(page,"Làm lại",1374,714,145,46,RestartPrompt,feel);
            U.Button(page,"−",830,123,48,32,()=>Zoom(-.1f),feel);U.Button(page,"+",889,123,48,32,()=>Zoom(.1f),feel);U.Button(page,"?",948,123,48,32,()=>Instructions(()=>{}),feel);
            board.Changed+=RefreshBoard;RefreshBoard();DrawTray();
            analytics.Track("level_start",level.number);
            if(!save.Data.tutorialSeen)Instructions(()=>{save.Data.tutorialSeen=true;save.Save();});
            else Modal("Nhận đơn  "+level.number.ToString("00"),level.introduction,"Bắt đầu vá",ClearModal);
        }
        private void DrawTray()
        {
            var previous=page.Find("Patch bank");if(previous!=null)Destroy(previous.gameObject);
            var bank=U.Rect(page,"Patch bank",1055,280,480,356);
            for(int i=0;i<level.patches.Count;i++)
            {
                var patch=level.patches[i];float x=(i%3)*159,y=(i/3)*118;bool used=board.IsPlaced(patch.id);
                var card=U.Panel(bank,"Patch "+patch.id,x,y,149,109,selected==patch.id?U.Gold:new Color(.92f,.86f,.72f,used?.38f:1));card.raycastTarget=true;
                U.Label(card.transform,patch.id+(used?"  ĐÃ ĐẶT":""),9,3,130,23,14,U.Ink);
                var cells=Geometry.Normalize(patch.cells);int w=cells.Max(c=>c.x)+1,h=cells.Max(c=>c.y)+1;float s=Mathf.Min(22,Mathf.Min(124f/w,72f/h));
                float ox=(149-w*s)/2,oy=29+(72-h*s)/2;
                foreach(var c in cells)U.PatchCell(card.transform,ox+c.x*s,oy+(h-1-c.y)*s,s,used?Color.Lerp(patch.color,U.Cream,.6f):patch.color,false);
                var relay=card.gameObject.AddComponent<PointerRelay>();relay.click=e=>{if(!used)SelectPatch(patch.id);else SetStatus("Mảnh này đang trên khung. Bấm vào mảnh để chuyển chỗ.");};
                relay.begin=e=>{if(used)return;SelectPatch(patch.id);dragging=true;};
                relay.end=e=>{if(!dragging)return;dragging=false;DropAtPointer(e.position);};
            }
        }
        private void RefreshBoard()
        {
            if(boardLayer!=null)Destroy(boardLayer.gameObject);if(ghostLayer!=null)Destroy(ghostLayer.gameObject);
            cellSize=Mathf.Min(82,Mathf.Min(820f/level.width,510f/level.height))*zoom;
            gridX=526-level.width*cellSize/2;gridY=474-level.height*cellSize/2;
            boardLayer=U.Rect(page,"Board",0,0,1600,900);
            foreach(var c in level.target)
            {
                float x=gridX+c.x*cellSize,y=gridY+(level.height-1-c.y)*cellSize;
                var tile=U.Panel(boardLayer,"Target "+c,x+1,y+1,cellSize-3,cellSize-3,new Color(.73f,.69f,.58f));tile.raycastTarget=true;
                U.Panel(tile.transform,"Thread hole",(cellSize-6)/2,(cellSize-6)/2,3,3,new Color(.48f,.44f,.34f),true);
                var at=board.At(c);
                if(at!=null)
                {
                    var patch=level.patches.First(p=>p.id==at.patchId);U.PatchCell(boardLayer,x,y,cellSize,patch.color);
                    if(c==board.Cells(at).OrderByDescending(a=>a.y).ThenBy(a=>a.x).First())U.Label(boardLayer,patch.id,x+cellSize*.33f,y+cellSize*.22f,cellSize*.5f,cellSize*.5f,Mathf.RoundToInt(cellSize*.28f),new Color(1,1,1,.85f));
                }
                var cell=c;var relay=tile.gameObject.AddComponent<PointerRelay>();
                relay.click=e=>CellClick(cell,e.button==PointerEventData.InputButton.Right);
                relay.begin=e=>{if(at==null)return;SelectExisting(at);dragging=true;};
                relay.end=e=>{if(!dragging)return;dragging=false;DropAtPointer(e.position);};
            }
            foreach(var seam in level.seams)
            {
                Vector2 mid=(new Vector2(seam.a.x+.5f,level.height-seam.a.y-.5f)+new Vector2(seam.b.x+.5f,level.height-seam.b.y-.5f))*.5f;
                bool horizontal=seam.a.x==seam.b.x;float w=horizontal?cellSize:6,h=horizontal?6:cellSize;
                U.Panel(boardLayer,"Seam border",gridX+mid.x*cellSize-w/2-2,gridY+mid.y*cellSize-h/2-2,w+4,h+4,U.Wood,false);
                U.Panel(boardLayer,"Seam",gridX+mid.x*cellSize-w/2,gridY+mid.y*cellSize-h/2,w,h,U.Gold,false);
            }
            ghostLayer=U.Rect(page,"Placement preview",0,0,1600,900);lastHover=new Vector2Int(-999,-999);
            progress.text=$"{board.CoveredCount} / {level.target.Count} ô đã vá    •    {board.PlacedCount} / {level.patches.Count} mảnh    •    {moves} lượt đặt";
            progressFill.rectTransform.sizeDelta=new Vector2(890f*board.CoveredCount/level.target.Count,9);progressFill.rectTransform.anchoredPosition=new Vector2(82+progressFill.rectTransform.sizeDelta.x/2,-809.5f);
            undo.interactable=board.CanUndo;
            if(board.IsComplete&&!finished)Complete();
        }
        private void CellClick(Vector2Int cell,bool right)
        {
            if(modal!=null||finished)return;var at=board.At(cell);
            if(right&&at!=null){board.Remove(at.patchId);selected=null;DrawTray();SetStatus("Đã đưa mảnh "+at.patchId+" về khay.");analytics.Track("patch_remove",level.number,at.patchId);return;}
            if(selected!=null){Place(cell);return;}
            if(at!=null)SelectExisting(at);else SetStatus("Chọn một mảnh trong khay trước nhé.");
        }
        private void SelectExisting(Placement p){SelectPatch(p.patchId);turns=p.turns;flipped=p.flipped;lastHover=new Vector2Int(-999,-999);}
        private void SelectPatch(string id)
        {
            if(modal!=null||finished)return;selected=id;turns=0;flipped=false;lastHover=new Vector2Int(-999,-999);selectedLabel.text="Mảnh "+id+"  •  R xoay / F lật / Esc bỏ chọn";
            var bank=page.Find("Patch bank");if(bank!=null)foreach(Transform card in bank){var image=card.GetComponent<Image>();if(image!=null)image.color=card.name=="Patch "+id?U.Gold:new Color(.92f,.86f,.72f,board.IsPlaced(card.name.Replace("Patch ",""))?.38f:1);}
            feel.Sound("click");
        }
        private Placement Current(Vector2Int cell)=>new Placement{patchId=selected,origin=cell,turns=turns,flipped=flipped};
        private void Place(Vector2Int cell)
        {
            if(selected==null||finished||modal!=null)return;
            if(board.TryPlace(Current(cell),out var reason))
            {
                moves++;analytics.Track("patch_place",level.number,selected,moves);selected=null;selectedLabel.text="Chọn mảnh tiếp theo";ClearGhost();DrawTray();feel.Sound("place");feel.Pop(boardLayer,.018f);SetStatus("Đường vá vừa khít. Tốt rồi!");
                progress.text=$"{board.CoveredCount} / {level.target.Count} ô đã vá    •    {board.PlacedCount} / {level.patches.Count} mảnh    •    {moves} lượt đặt";
            }
            else{invalid++;feel.Sound("error");SetStatus(reason);analytics.Track("placement_invalid",level.number,"rejected",invalid);}
        }
        private void DropAtPointer(Vector2 screen)
        {
            if(!TryCell(screen,out var c)){SetStatus("Mảnh vẫn được chọn. Đưa vào trong khung để đặt nhé.");return;}Place(c);
        }
        private bool TryCell(Vector2 screen,out Vector2Int cell)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,null,out var p);float x=p.x+800,y=450-p.y;
            cell=new Vector2Int(Mathf.FloorToInt((x-gridX)/cellSize),level.height-1-Mathf.FloorToInt((y-gridY)/cellSize));
            return x>=gridX&&x<gridX+cellSize*level.width&&y>=gridY&&y<gridY+cellSize*level.height;
        }
        private void ClearGhost(){floating=null;if(ghostLayer==null)return;foreach(Transform t in ghostLayer){t.gameObject.SetActive(false);Destroy(t.gameObject);}}
        private void FloatingPreview()
        {
            if(ghostLayer==null||selected==null)return;
            if(floating==null||lastHover.x!=-998)
            {
                ClearGhost();floating=U.Rect(ghostLayer,"Held patch",0,0,200,200);
                var patch=level.patches.First(p=>p.id==selected);var cells=Geometry.Transform(patch.cells,turns,flipped);int h=cells.Max(c=>c.y)+1;
                foreach(var c in cells)U.PatchCell(floating,c.x*29,(h-1-c.y)*29,29,new Color(patch.color.r,patch.color.g,patch.color.b,.82f),false);
                lastHover=new Vector2Int(-998,-998);
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Input.mousePosition,null,out var point);
            floating.anchoredPosition=new Vector2(Mathf.Min(point.x+800+100,1480),Mathf.Max(point.y-450-112,-875));
        }
        private void Preview(Vector2Int cell)
        {
            ClearGhost();if(selected==null)return;var p=Current(cell);bool valid=board.CanPlace(p,out _);var color=valid?new Color(.72f,.88f,.69f,.62f):new Color(.96f,.46f,.36f,.58f);
            foreach(var c in board.Cells(p))U.Panel(ghostLayer,"Ghost",gridX+c.x*cellSize+3,gridY+(level.height-1-c.y)*cellSize+3,cellSize-8,cellSize-8,color);
        }
        public void Rotate(){if(selected==null||modal!=null)return;if(!level.allowRotate){SetStatus("Màn này chưa cho phép xoay.");return;}turns=(turns+1)%4;lastHover=new Vector2Int(-999,-999);feel.Sound("click");SetStatus("Đã xoay 90° theo chiều kim đồng hồ.");}
        public void Flip(){if(selected==null||modal!=null)return;if(!level.allowFlip){SetStatus("Màn này chưa cho phép lật.");return;}flipped=!flipped;turns=(4-turns)%4;lastHover=new Vector2Int(-999,-999);feel.Sound("click");SetStatus("Đã lật ngang mảnh vải.");}
        private void Undo(){if(modal!=null||finished)return;if(board.Undo()){selected=null;ClearGhost();DrawTray();SetStatus("Đã trở lại một bước.");analytics.Track("undo",level.number);}}
        private void Zoom(float delta){if(modal!=null||dragging)return;zoom=Mathf.Clamp(zoom+delta,.75f,1.05f);RefreshBoard();}
        private void RestartPrompt(){Modal("Bắt đầu đường vá mới?","Các mảnh sẽ trở lại khay. Tiến trình những màn đã hoàn thành vẫn được giữ.","Làm lại",()=>{ClearModal();analytics.Track("level_restart",level.number);StartLevel(level);},true);}
        private void Hint(){if(modal!=null||finished)return;StartCoroutine(FindHint());}
        private IEnumerator FindHint()
        {
            hint.interactable=false;SetStatus("Đang tìm một đường vá phù hợp…");yield return null;
            var result=PuzzleSolver.Solve(level,board.Placements,12000,120);
            if(result.status==SolveStatus.Solved)
            {
                var p=result.solution.FirstOrDefault(x=>!board.IsPlaced(x.patchId));
                if(p!=null){SelectPatch(p.patchId);turns=p.turns;flipped=p.flipped;Preview(p.origin);lastHover=new Vector2Int(-999,-999);SetStatus($"Mảnh {p.patchId}: đặt góc dưới trái ở cột {p.origin.x+1}, hàng {p.origin.y+1} (đếm từ dưới). Bấm lưới để đặt.");hints++;analytics.Track("hint_used",level.number,p.patchId,hints);}
            }
            else if(result.status==SolveStatus.Impossible)SetStatus("Cách xếp hiện tại chưa có lời giải. Thử Hoàn tác hoặc đưa một mảnh về khay.");
            else SetStatus("Chưa tìm được trong giới hạn tính toán. Bạn thử đổi vị trí một mảnh nhé.");
            hint.interactable=true;
        }
        private void Complete()
        {
            finished=true;analytics.Track("level_complete",level.number,"active_seconds",Mathf.RoundToInt(activeSeconds));bool saved=save.Complete(level.number);feel.Sound("win");StartCoroutine(RevealAfterStitch(saved));
        }
        private IEnumerator RevealAfterStitch(bool saved){yield return new WaitForSecondsRealtime(feel.ReducedMotion?.05f:.55f);Memory(level,true);if(!saved)Debug.LogWarning("Level completed, but progress has not been saved: "+save.LastError);}
        private void Memory(LevelDefinition item,bool fromGame)
        {
            Modal("KÝ ỨC ĐƯỢC NỐI LẠI",item.memory,fromGame?"Cất vào sổ ký ức":"Khép sổ",()=>{ClearModal();if(fromGame){var next=levels.FirstOrDefault(l=>l.number==item.number+1);if(next!=null)Modal("Đường vá tiếp theo",next.title,"Nhận đơn tiếp",()=>StartLevel(next),true,LevelSelect);else LevelSelect();}},!fromGame);
        }
        private void Pause(){Modal("Nghỉ tay một chút","Các mảnh vải vẫn ở đây chờ bạn. Rời màn sẽ bỏ cách xếp đang làm.","Tiếp tục vá",ClearModal,true,()=>{analytics.Track("level_exit",level.number,"active_seconds",Mathf.RoundToInt(activeSeconds));ClearModal();LevelSelect();},"Về sổ đơn");}
        private void Instructions(Action after)
        {
            Modal("MŨI VÁ ĐẦU TIÊN","1. Kéo mảnh từ khay vào lưới, hoặc chọn mảnh rồi bấm vào ô đặt.\n2. R xoay 90°; F lật. Ô con trỏ là góc dưới trái của hình sau xoay/lật.\n3. Phủ kín khung, dùng hết mảnh, không chồng lên nhau.\n4. Bấm mảnh đã đặt để chuyển chỗ; chuột phải đưa về khay.\n5. Z hoàn tác; +/- thu phóng; Esc bỏ chọn hoặc mở nghỉ.\n\nĐường ngăn vàng: một mảnh không được đi qua đường ngăn.\nKhông có giới hạn thời gian hay số lần thử.","Mình hiểu rồi",()=>{ClearModal();after?.Invoke();});
        }
        private void Modal(string title,string body,string action,Action onAction,bool secondary=false,Action onSecondary=null,string secondaryText="Quay lại")
        {
            ClearModal();ClearGhost();modal=U.Rect(root,"Modal",0,0,1600,900);var shade=U.Panel(modal,"Overlay",0,0,1600,900,new Color(.10f,.08f,.06f,.76f),false);shade.raycastTarget=true;
            U.Panel(modal,"Paper",350,175,900,550,U.Cream);U.Stitch(modal,350,175,900,550,U.Gold);
            U.Label(modal,title,400,205,800,55,29,U.Moss,TextAnchor.MiddleCenter);
            U.Label(modal,body,408,280,784,330,21,U.Ink,TextAnchor.UpperLeft);
            if(secondary){U.Button(modal,secondaryText,410,638,280,58,onSecondary??ClearModal,feel);U.Button(modal,action,715,638,470,58,onAction,feel,true);}
            else U.Button(modal,action,565,638,470,58,onAction,feel,true);
            feel.Fade(modal.gameObject.AddComponent<CanvasGroup>());
        }
        private void ClearModal(){if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);}modal=null;}
        private void SetStatus(string text){if(status!=null)status.text=text;}
        private void Update()
        {
            if(!playing||level==null)return;
            if(modal==null&&!finished&&Application.isFocused)activeSeconds+=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(modal!=null)return;
                if(selected!=null){selected=null;ClearGhost();DrawTray();selectedLabel.text="Chọn một mảnh để tiếp tục";}else if(!finished)Pause();
            }
            if(modal!=null||finished)return;
            if(Input.GetKeyDown(KeyCode.R))Rotate();if(Input.GetKeyDown(KeyCode.F))Flip();if(Input.GetKeyDown(KeyCode.Z))Undo();
            if(selected!=null&&TryCell(Input.mousePosition,out var cell)){if(cell!=lastHover){lastHover=cell;Preview(cell);}}
            else if(selected!=null)FloatingPreview();
            else if(lastHover.x!=-999){ClearGhost();lastHover=new Vector2Int(-999,-999);}
        }
        private void OnApplicationPause(bool paused){if(paused)save?.Save();}
        private void OnApplicationQuit(){save?.Save();}
    }
}
