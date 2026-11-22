using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Services;
using TiemVaCharacters;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U=MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>Approved GCK artwork, interactive navigation and a live puzzle over the authored board.</summary>
    public sealed class GckGameApp:MonoBehaviour
    {
        RectTransform root,page,boardView,preview;FeelService feel;SaveService save;AnalyticsService analytics;
        List<LevelDefinition> levels;LevelDefinition level;BoardModel board;
        int screen,selectedLevel,quarter,actorRole,steps;bool flip,won,dragging;string selected;
        float cell,gx,gy,elapsed;int hovered=-999;Text status;float toastUntil;
        readonly string[] names={"Nhiệm vụ","Chi tiết đơn","Bàn vá","Hoàn thành","Nhân vật","Bộ chỉ & dụng cụ","Trang phục","Thành tựu","Cửa hàng","Xác nhận mua","Đã thêm vào túi","Túi đồ","Sổ đơn may","Tấm chăn ký ức","Trang ký ức","Cách chơi","Hồ sơ thợ vá","Tạm dừng","Cài đặt","Âm thanh","Bàn vá · kiểu vải"};
        public void Initialize(RectTransform design,FeelService feedback)
        {
            root=design;feel=feedback;save=new SaveService();analytics=new AnalyticsService(save);
            levels=Resources.LoadAll<LevelDefinition>("Levels").OrderBy(l=>l.number).ToList();if(levels.Count==0)levels=BuiltinLevels.Create();
            ApplySettings();Show(0);
        }
        void ApplySettings(){feel.Volume=save.Data.soundVolume;feel.ReducedMotion=save.Data.reducedMotion;}
        void ClearPage()
        {
            if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);}page=U.Rect(root,"GCK Screen",0,0,1600,900);feel.Fade(page.gameObject.AddComponent<CanvasGroup>());
            preview=null;boardView=null;status=null;hovered=-999;
        }
        void Hot(string name,float x,float y,float w,float h,Action action)
        {
            var im=U.Panel(page,name,x,y,w,h,Color.white);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;
            var c=b.colors;c.normalColor=new Color(1,1,1,0);c.highlightedColor=new Color(1,.85f,.5f,.12f);c.pressedColor=new Color(1,.8f,.3f,.25f);b.colors=c;
            // Color tint needs a white base graphic to reveal hover, so use a separate outline on pointer enter.
            b.onClick.AddListener(()=>{feel.Sound("click");action();});
        }
        void Show(int next)
        {
            screen=next;ClearPage();GckArt.Image(page,"Screens/Screen"+next.ToString("00"),0,0,1600,900);
            if(next!=2&&next!=20&&next!=17)Hot("Về xưởng",0,0,120,100,()=>Show(4));
            switch(next)
            {
                case 0:
                    for(int i=0;i<3;i++){int n=i;Hot("Đơn "+i,700,220+i*118,750,102,()=>{selectedLevel=Mathf.Min(n,levels.Count-1);Show(1);});}
                    Hot("Xem đơn",720,715,360,90,()=>Show(1));Hot("Để sau",1110,715,330,90,()=>Show(4));break;
                case 1:
                    Caption(levels[selectedLevel].title,750,230,670,65);Hot("Bắt đầu vá",1010,725,460,100,()=>StartPuzzle(selectedLevel));Hot("Quay lại",710,735,280,80,()=>Show(0));break;
                case 2:case 20:DrawPuzzle();break;
                case 3:
                    Caption(level?.title??"Một ký ức đã được nối lại",690,295,650,55);
                    Hot("Lưu vào tấm chăn",660,735,410,80,()=>Show(13));Hot("Về xưởng",1090,735,320,80,()=>Show(4));break;
                case 4:
                    GlobalHome();Hot("Đổi bộ chỉ",865,295,280,85,()=>Show(5));Hot("Trang phục",865,389,280,85,()=>Show(6));Hot("Thành tựu",865,480,280,90,()=>Show(7));
                    Hot("Cô thợ vá",620,250,180,440,()=>Profile(0));Hot("Bà thợ may",160,285,220,220,()=>Profile(1));Hot("Ông chủ tiệm",1250,240,270,250,()=>Profile(2));break;
                case 5:
                    Hot("Trang bị chỉ",1210,725,275,80,()=>{Toast("Đã chọn bộ chỉ hoài niệm.");});Hot("Túi đồ",1070,725,140,80,()=>Show(11));break;
                case 6:
                    Hot("Mặc trang phục",1020,725,425,80,()=>Toast("Trang phục đang mặc: Thợ vá mới."));break;
                case 7:
                    Caption(save.Data.completed.Count+" đơn đã hoàn thành",1080,240,340,50);
                    Hot("Nhận thành tựu",1190,430,250,80,()=>Toast(save.Data.completed.Count>0?"Đã ghi nhận mũi vá đầu tiên trong sổ ký ức.":"Hoàn thành một đơn để ghi dấu thành tựu."));break;
                case 8:
                    Hot("Mua bộ chỉ",680,285,390,160,()=>Show(9));Hot("Cửa hàng chỉ",630,200,235,60,()=>Show(8));Hot("Trang phục",880,200,235,60,()=>Show(6));Hot("Dụng cụ",1130,200,235,60,()=>Show(5));Wallet();break;
                case 9:
                    Wallet();Hot("Mua 80 xu",780,650,350,80,Buy);Hot("Hủy",630,650,140,80,()=>Show(8));Hot("Đóng",1170,210,90,80,()=>Show(8));break;
                case 10:
                    Hot("Trang bị ngay",640,650,245,80,()=>Show(5));Hot("Mở túi",900,650,250,80,()=>Show(11));break;
                case 11:
                    DrawInventory();Hot("Trang bị",1170,410,220,65,()=>Show(5));Wallet();break;
                case 12:
                    Orders();break;
                case 13:
                    Hot("Bắt đầu đơn",1110,470,290,80,()=>Show(1));Hot("Xem ký ức",1110,560,290,75,()=>OpenMemory());Hot("Về xưởng",1110,650,290,75,()=>Show(4));
                    Caption(save.Data.completed.Count+" / "+levels.Count+" ký ức",760,170,500,46);break;
                case 14:
                    Caption(level?.memory??"Những câu chuyện sẽ hiện ra khi bạn hoàn thành một đơn hàng.",965,300,480,240);
                    Hot("May lại",1110,610,150,90,()=>StartPuzzle(selectedLevel));Hot("Về tấm chăn",1270,610,240,90,()=>Show(13));break;
                case 15:
                    Hot("Thử may",1020,700,340,100,()=>StartPuzzle(selectedLevel));Hot("Về xưởng",580,700,350,100,()=>Show(4));break;
                case 16:DrawProfile();break;
                case 17:
                    Hot("Tiếp tục",640,330,350,80,()=>Show(2));Hot("Chơi lại",640,420,350,70,()=>StartPuzzle(selectedLevel));Hot("Về xưởng",640,505,350,70,()=>Show(4));Hot("Cài đặt",665,600,90,75,()=>Show(18));Hot("Âm thanh",860,600,90,75,()=>Show(19));break;
                case 18:DrawSettings();break;
                case 19:
                    GlobalHome();Hot("Đóng âm thanh",1320,115,85,85,()=>Show(4));
                    VolumeSlider(1165,195,200,45);VolumeSlider(1165,245,200,45);
                    Hot("Tắt âm",1300,298,70,55,()=>{save.Data.soundVolume=save.Data.soundVolume>0?0:.65f;save.Save();ApplySettings();Toast(save.Data.soundVolume==0?"Đã tắt âm thanh.":"Đã bật âm thanh.");});break;
            }
            if(next!=2&&next!=20&&next!=17)Hot("Cài đặt",1370,0,115,112,()=>Show(18));
        }
        void GlobalHome()
        {
            Hot("Sổ đơn",390,765,185,110,()=>Show(12));Hot("Tấm chăn",600,765,190,110,()=>Show(13));Hot("Túi đồ",815,765,190,110,()=>Show(11));Hot("Cách chơi",1040,765,185,110,()=>Show(15));
            Hot("Nhiệm vụ",155,170,210,90,()=>Show(0));Hot("Cửa hàng",1230,145,235,90,()=>Show(8));Hot("Âm thanh",1480,0,115,112,()=>Show(19));
        }
        void Caption(string text,float x,float y,float w,float h)
        {
            U.Panel(page,"Readable field",x,y,w,h,new Color(.19f,.23f,.18f,.98f));U.Label(page,text,x+10,y+3,w-20,h-6,22,U.Cream,TextAnchor.MiddleCenter);
        }
        void Wallet()=>Caption(save.Data.coins+" xu",1130,40,180,48);
        void Buy()
        {
            if(save.Data.ownsThread){Toast("Bộ chỉ này đã ở trong túi đồ.");return;}if(save.Data.coins<80){Toast("Chưa đủ xu. Hoàn thành đơn hàng để nhận thêm nhé.");return;}
            save.Data.coins-=80;save.Data.ownsThread=true;save.Save();Show(10);
        }
        void Orders()
        {
            // Replace the baked sample order list with live level data, using the supplied panel/buttons.
            U.Panel(page,"Live orders",602,205,860,540,U.Moss);
            for(int i=0;i<levels.Count;i++)
            {
                int n=i;float x=620+(i%3)*278,y=220+(i/3)*99;
                var b=ArtButton(levels[i].number.ToString("00")+"  "+levels[i].title,x,y,265,88,()=>{selectedLevel=n;Show(1);});b.interactable=save.IsUnlocked(levels[i].number);
            }
        }
        void DrawInventory()
        {
            U.Panel(page,"Inventory contents",594,260,500,430,U.Moss);
            var ids=new[]{"thread_gold","thread_red","thread_cream","thread_blue","thread_green","thread_purple","scissors","needles","thimble","measuring_tape","fabric_red","fabric_blue","fabric_green","fabric_cream","quilt","satchel","sewing_box","sewing_machine","embroidery_hoop","coins"};
            var labels=new[]{"Chỉ vàng","Chỉ đỏ","Chỉ kem","Chỉ xanh dương","Chỉ xanh lá","Chỉ tím","Kéo","Kim","Đê","Thước dây","Vải đỏ","Vải xanh dương","Vải xanh lá","Vải kem","Chăn","Túi","Hộp may","Máy may","Khung thêu","Xu"};
            for(int i=0;i<ids.Length;i++)
            {
                int n=i;float x=605+(i%5)*96,y=275+(i/5)*98;GckArt.Image(page,"UI/inventory_slot",x,y,90,90);GckArt.Image(page,"Items/"+ids[i],x+12,y+8,66,70,true);
                Hot(ids[i],x,y,90,90,()=>{var old=page.Find("Selected inventory item");if(old!=null)Destroy(old.gameObject);var item=GckArt.Image(page,"Items/"+ids[n],1170,280,170,145,true);item.name="Selected inventory item";Toast("Đã chọn: "+labels[n]);});
            }
        }
        Button ArtButton(string text,float x,float y,float w,float h,Action action)
        {
            var im=GckArt.Image(page,"UI/button_olive",x,y,w,h);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>{feel.Sound("click");action();});
            U.Label(im.transform,text,12,4,w-24,h-8,18,U.Cream,TextAnchor.MiddleCenter);return b;
        }
        void Profile(int role){actorRole=role;Show(16);}
        void DrawProfile()
        {
            U.Panel(page,"Portrait backdrop",570,180,510,505,U.Moss);
            string[] prefabs={"Seamstress","Grandma","Merchant"};var prefab=Resources.Load<GameObject>("Characters/Prefabs/"+prefabs[actorRole]);
            if(prefab!=null)
            {
                var obj=Instantiate(prefab,page);var rt=obj.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(.5f,0);rt.anchoredPosition=new Vector2(815,-682);rt.sizeDelta=new Vector2(400,480);
                var puppet=obj.GetComponent<CharacterPuppet>();if(puppet!=null){float aspect=puppet.portrait.width/(float)puppet.portrait.height;rt.sizeDelta=new Vector2(480*aspect,480);puppet.intensity=feel.ReducedMotion?0:1;puppet.paused=feel.ReducedMotion;puppet.onClicked.AddListener(()=>feel.Sound("click"));}
            }
            for(int i=0;i<3;i++){int role=i;ArtButton(new[]{"Cô thợ vá","Bà thợ may","Ông chủ tiệm"}[i],535+i*195,695,188,52,()=>Profile(role));}
            Hot("Đổi nhân vật",630,758,180,70,()=>Profile((actorRole+1)%3));Hot("Đóng hồ sơ",820,758,200,70,()=>Show(4));
            Toast("Bấm nhân vật để chào. Đầu, tay và đạo cụ chuyển động lệch nhịp.");
        }
        void DrawSettings()
        {
            VolumeSlider(805,324,300,48);VolumeSlider(805,384,300,48);
            Caption(feel.ReducedMotion?"Giảm chuyển động: BẬT":"Giảm chuyển động: TẮT",600,465,520,48);
            Hot("Giảm chuyển động",600,465,520,48,()=>{save.Data.reducedMotion=!save.Data.reducedMotion;save.Save();ApplySettings();Show(18);});
            ArtButton("Thống kê: "+(save.Data.analyticsConsent?"BẬT":"TẮT"),600,524,520,48,()=>{save.Data.analyticsConsent=!save.Data.analyticsConsent;save.Save();Show(18);});
            Hot("Lưu",600,610,230,90,()=>{save.Save();Show(4);});Hot("Mặc định",850,610,230,90,()=>{save.Data.soundVolume=.65f;save.Data.reducedMotion=false;save.Save();ApplySettings();Show(18);});
        }
        void VolumeSlider(float x,float y,float w,float h)
        {
            var rt=U.Rect(page,"Volume",x,y,w,h);var slider=rt.gameObject.AddComponent<Slider>();var track=U.Panel(rt,"Track",0,h*.4f,w,8,U.Wood);var fill=U.Panel(rt,"Volume fill",0,h*.4f,w,8,U.Gold);
            var handle=U.Panel(rt,"Handle",0,0,18,h,U.Cream);handle.raycastTarget=true;slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            slider.value=save.Data.soundVolume;slider.onValueChanged.AddListener(v=>{save.Data.soundVolume=v;ApplySettings();});slider.gameObject.AddComponent<PointerRelay>().end=e=>save.Save();
        }
        void OpenMemory(){if(save.Data.completed.Count==0){Toast("Hoàn thành đơn đầu tiên để mở ký ức nhé.");return;}Show(14);}
        void StartPuzzle(int index)
        {
            if(!save.IsUnlocked(levels[index].number)){Toast("Hoàn thành đơn trước để mở nhé.");return;}
            selectedLevel=index;level=levels[index];var errors=level.ValidateData();if(errors.Count>0){Toast(string.Join("; ",errors));return;}
            board=new BoardModel(level);selected=null;quarter=steps=0;flip=won=dragging=false;elapsed=0;
            board.Changed+=()=>{if(screen==2||screen==20)RenderBoard();};analytics.Track("level_start",level.number);Show(2);
        }
        void DrawPuzzle()
        {
            if(board==null){StartPuzzle(selectedLevel);return;}
            Hot("Tạm dừng",1480,0,120,105,()=>Show(17));Hot("Sổ đơn",0,0,150,100,()=>Show(17));
            if(screen==2)
            {
                Caption(level.title,320,18,525,65);Caption(board.CoveredCount+" / "+level.target.Count+" ô",1010,24,310,60);
                U.Panel(page,"Blank canvas",307,160,553,515,new Color(.76f,.70f,.57f));U.Panel(page,"Empty tray",1000,168,390,540,new Color(.19f,.16f,.12f));
                ArtButton("R  XOAY",330,790,250,75,Rotate);ArtButton("Z  HOÀN TÁC",645,790,275,75,Undo);ArtButton("GỢI Ý",980,790,270,75,Hint);ArtButton("F  LẬT",1265,790,220,75,Flip);
                gx=320;gy=175;cell=Mathf.Min(520f/level.width,480f/level.height);
            }
            else
            {
                Caption(level.title,550,12,535,60);Caption(board.CoveredCount+" / "+level.target.Count+" ô",640,110,330,52);
                U.Panel(page,"Blank canvas",499,180,583,455,new Color(.79f,.74f,.62f));U.Panel(page,"Empty tray",1170,175,360,430,new Color(.85f,.79f,.65f));
                gx=510;gy=190;cell=Mathf.Min(560f/level.width,420f/level.height);
                Hot("Xoay",1180,615,170,65,Rotate);Hot("Lật",1370,615,170,65,Flip);Hot("Hoàn tác",340,800,205,80,Undo);Hot("Bắt đầu lại",810,800,225,80,()=>StartPuzzle(selectedLevel));Hot("Đổi giao diện",1060,800,215,80,()=>Show(2));
                ArtButton("GỢI Ý",1040,700,230,70,Hint);
            }
            if(screen==2)ArtButton("Đổi bàn",15,780,205,65,()=>Show(20));
            RenderBoard();DrawBank();Toast("R xoay · F lật · Z hoàn tác · chuột phải đưa mảnh về khay.");
        }
        void RenderBoard()
        {
            if(boardView!=null){boardView.gameObject.SetActive(false);Destroy(boardView.gameObject);}ClearPreview();boardView=U.Rect(page,"Live puzzle",0,0,1600,900);
            foreach(var c in level.target)
            {
                var im=GckArt.Image(boardView,"Items/fabric_cream",gx+c.x*cell,gy+(level.height-1-c.y)*cell,cell-2,cell-2);im.color=new Color(.85f,.82f,.72f);im.raycastTarget=true;var at=board.At(c);
                if(at!=null){int id=level.patches.FindIndex(p=>p.id==at.patchId);var fabric=GckArt.Image(boardView,"Items/fabric_"+new[]{"red","blue","green","cream"}[id%4],gx+c.x*cell,gy+(level.height-1-c.y)*cell,cell-2,cell-2);fabric.color=Color.Lerp(Color.white,level.patches[id].color,.20f);U.Label(boardView,at.patchId,gx+c.x*cell+cell*.3f,gy+(level.height-1-c.y)*cell,cell*.5f,cell,18,U.Ink);}
                var p=c;var relay=im.gameObject.AddComponent<PointerRelay>();relay.click=e=>{if(e.button==PointerEventData.InputButton.Right&&at!=null){board.Remove(at.patchId);selected=null;DrawBank();return;}if(selected!=null)Place(p);else if(at!=null)Select(at.patchId,at);};
                relay.begin=e=>{if(at!=null){Select(at.patchId,at);dragging=true;}};relay.end=e=>{if(dragging){dragging=false;Drop(e.position);}};
            }
            foreach(var s in level.seams){bool v=s.a.x!=s.b.x;float x=gx+(s.a.x+s.b.x+1)*.5f*cell,y=gy+(level.height-(s.a.y+s.b.y+1)*.5f)*cell;U.Panel(boardView,"Seam",x-(v?3:cell/2),y-(v?cell/2:3),v?6:cell,v?cell:6,U.Gold,false);}
            if(screen==2)Caption(board.CoveredCount+" / "+level.target.Count+" ô",1010,24,310,60);else Caption(board.CoveredCount+" / "+level.target.Count+" ô",640,110,330,52);
            if(board.IsComplete&&!won){won=true;bool first=!save.Data.completed.Contains(level.number);save.Complete(level.number);if(first){save.Data.coins+=50;save.Save();}analytics.Track("level_complete",level.number,"active_seconds",Mathf.RoundToInt(elapsed));feel.Sound("win");StartCoroutine(Finish());}
        }
        IEnumerator Finish(){yield return new WaitForSecondsRealtime(feel.ReducedMotion?.05f:.6f);Show(3);}
        void DrawBank()
        {
            var old=page.Find("Live bank");if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}var bank=U.Rect(page,"Live bank",0,0,1600,900);
            float bx=screen==2?1002:1175,by=screen==2?180:180,bw=screen==2?128:116;
            for(int i=0;i<level.patches.Count;i++)
            {
                var p=level.patches[i];float x=bx+(i%3)*bw,y=by+(i/3)*150;var im=GckArt.Image(bank,"UI/inventory_slot",x,y,bw-5,140);im.raycastTarget=true;bool used=board.IsPlaced(p.id);im.color=used?new Color(1,1,1,.3f):Color.white;
                var cells=Geometry.Normalize(p.cells);int w=cells.Max(c=>c.x)+1,h=cells.Max(c=>c.y)+1;float size=Mathf.Min(25,Mathf.Min((bw-20)/w,95f/h));
                foreach(var c in cells)GckArt.Image(im.transform,"Items/fabric_"+new[]{"red","blue","green","cream"}[i%4],10+c.x*size,25+(h-1-c.y)*size,size,size).color=used?new Color(1,1,1,.3f):Color.white;
                U.Label(im.transform,p.id,10,2,100,25,18,U.Cream);var relay=im.gameObject.AddComponent<PointerRelay>();relay.click=e=>{if(!used)Select(p.id);};relay.begin=e=>{if(!used){Select(p.id);dragging=true;}};relay.end=e=>{if(dragging){dragging=false;Drop(e.position);}};
            }
        }
        void Select(string id,Placement placed=null){selected=id;quarter=placed?.turns??0;flip=placed?.flipped??false;hovered=-999;feel.Sound("click");}
        Placement Current(Vector2Int c)=>new Placement{patchId=selected,origin=c,turns=quarter,flipped=flip};
        bool Pointer(Vector2 point,out Vector2Int c){RectTransformUtility.ScreenPointToLocalPointInRectangle(root,point,null,out var p);float x=p.x+800,y=450-p.y;c=new Vector2Int(Mathf.FloorToInt((x-gx)/cell),level.height-1-Mathf.FloorToInt((y-gy)/cell));return x>=gx&&x<gx+level.width*cell&&y>=gy&&y<gy+level.height*cell;}
        void Drop(Vector2 point){if(Pointer(point,out var c))Place(c);}
        void Place(Vector2Int c){if(won||selected==null)return;if(board.TryPlace(Current(c),out var reason)){steps++;analytics.Track("patch_place",level.number,selected,steps);selected=null;ClearPreview();DrawBank();feel.Sound("place");}else{Toast(reason);feel.Sound("error");analytics.Track("placement_invalid",level.number);}}
        void Rotate(){if(selected==null||!level.allowRotate)return;quarter=(quarter+1)%4;hovered=-999;feel.Sound("click");}
        void Flip(){if(selected==null||!level.allowFlip)return;flip=!flip;quarter=(4-quarter)%4;hovered=-999;feel.Sound("click");}
        void Undo(){if(board==null||won)return;board.Undo();selected=null;ClearPreview();DrawBank();analytics.Track("undo",level.number);}
        void Hint(){if(board==null||won)return;var result=PuzzleSolver.Solve(level,board.Placements,15000,150);if(result.status!=SolveStatus.Solved){Toast(result.status==SolveStatus.Impossible?"Thử hoàn tác một mảnh để tìm đường vá khác.":"Chưa tìm được gợi ý trong giới hạn tính toán.");return;}var p=result.solution.FirstOrDefault(x=>!board.IsPlaced(x.patchId));if(p!=null){Select(p.patchId,p);Preview(p.origin);Toast($"Mảnh {p.patchId}: cột {p.origin.x+1}, hàng {p.origin.y+1}, đếm từ dưới trái.");analytics.Track("hint_used",level.number,p.patchId);}}
        void ClearPreview(){if(preview!=null){preview.gameObject.SetActive(false);Destroy(preview.gameObject);}preview=null;}
        void Preview(Vector2Int c){ClearPreview();preview=U.Rect(page,"Ghost",0,0,1600,900);var p=Current(c);bool valid=board.CanPlace(p,out _);foreach(var a in board.Cells(p))U.Panel(preview,"Preview",gx+a.x*cell+3,gy+(level.height-1-a.y)*cell+3,cell-7,cell-7,valid?new Color(.4f,.9f,.5f,.55f):new Color(1,.25f,.15f,.65f));}
        void Toast(string message){if(status!=null)Destroy(status.transform.parent.gameObject);var bg=U.Panel(page,"Status",300,850,1000,45,new Color(.12f,.16f,.12f,.96f));status=U.Label(bg.transform,message,14,2,972,41,18,U.Cream,TextAnchor.MiddleCenter);toastUntil=Time.unscaledTime+5;}
        void Update()
        {
            if(status!=null&&Time.unscaledTime>toastUntil){Destroy(status.transform.parent.gameObject);status=null;}
            if(screen!=2&&screen!=20){if(Input.GetKeyDown(KeyCode.Escape))Show(4);return;}
            if(won)return;if(Application.isFocused)elapsed+=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.R))Rotate();if(Input.GetKeyDown(KeyCode.F))Flip();if(Input.GetKeyDown(KeyCode.Z))Undo();
            if(Input.GetKeyDown(KeyCode.Escape)){if(selected!=null){selected=null;ClearPreview();}else Show(17);}
            if(selected!=null&&Pointer(Input.mousePosition,out var c)){int hash=c.x+c.y*100;if(hash!=hovered){hovered=hash;Preview(c);}}else if(preview!=null){ClearPreview();hovered=-999;}
        }
        void OnApplicationQuit(){save?.Save();}void OnApplicationPause(bool pause){if(pause)save?.Save();}
    }
}
