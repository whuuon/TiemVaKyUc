using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MemoryShop.EditorTools
{
    [InitializeOnLoad]
    public static class GckValidation
    {
        static int stage,frames,checks;
        static double started;
        static string runtimeError;
        static GckGameApp app;
        static SaveService progress;
        static GckValidation()
        {
            if(SessionState.GetBool("GckValidation",false))Subscribe();
        }
        static void Subscribe()
        {
            started=EditorApplication.timeSinceStartup;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
        }
        static void Log(string message,string stack,LogType type)
        {
            if(type==LogType.Exception||type==LogType.Error)runtimeError=message+"\n"+stack;
        }
        [MenuItem("Memory Shop/Test Playable Core Loop")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before running the check.");
            if(!Application.isBatchMode&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new Exception("Save the current scene before running the check. No unsaved scene changes were discarded.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Main.unity")
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            // The old wooden kit, baked screens and puppet package were removed: only the Candy Quilt art ships.
            foreach(var old in new[]{"Gck/Screens","Gck/Workshop","Gck/Kit","Gck/Play","Gck/Poses"})Assert(Resources.LoadAll<Texture2D>(old).Length==0,"old art removed: "+old);
            Assert(Resources.LoadAll<Texture2D>("Gck/Candy").Length>100,"candy art kit present");
            var demo=DemoLevels.Create();Assert(demo.Count>=3,"levels loaded ("+demo.Count+", "+(DemoLevels.FromJson?"levels.json":"built-in")+")");
            foreach(var l in demo)
            {
                var empty=new DemoState();
                var ref_=new DemoState();foreach(var piece in l.solution)ref_.pieces.Add(new DemoPiece{cells=piece});
                Assert(DemoEngine.Validate(l,ref_).win,"reference answer wins level "+l.id);
                Assert(DemoEngine.Solve(l,empty,500000).status=="solved","solver finds level "+l.id);
            }
            var wall=demo.First(l=>l.id==11);var cross=new DemoState();Assert(DemoEngine.CanPlace(wall,cross,new System.Collections.Generic.List<Vector2Int>{new Vector2Int(1,0),new Vector2Int(2,0),new Vector2Int(1,1),new Vector2Int(2,1)})!=null,"wall blocks crossing piece");
            var delta=demo.First(l=>l.id==22);var same=new DemoState();same.pieces.Add(new DemoPiece{cells=new System.Collections.Generic.List<Vector2Int>{new Vector2Int(0,0),new Vector2Int(0,1)}});same.pieces.Add(new DemoPiece{cells=new System.Collections.Generic.List<Vector2Int>{new Vector2Int(1,0),new Vector2Int(1,1)}});same.pieces.Add(new DemoPiece{cells=new System.Collections.Generic.List<Vector2Int>{new Vector2Int(2,0),new Vector2Int(2,1)}});
            Assert(!DemoEngine.Validate(delta,same).win,"delta rejects equal shapes");
                        SessionState.SetBool("GckValidation",true);Subscribe();EditorApplication.isPlaying=true;
        }
        [MenuItem("Memory Shop/Check UI and Navigation")]
        public static void RunUiAndNavigation()=>Run();
        static void Assert(bool valid,string why){checks++;if(!valid)throw new Exception("CHECK FAILED: "+why);}
        static object Call(string name,params object[] args)=>typeof(GckGameApp).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,args);
        static object Pv(string name,params object[] args)=>typeof(PuzzleView).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app.CurrentPuzzle,args);
        static int RewardAt(int index)=>DemoLevels.Reward(((System.Collections.Generic.List<DemoLevel>)typeof(GckGameApp).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app))[index].id);
        static int TwoOrders=>DemoLevels.StartingCoins+RewardAt(0)+RewardAt(1);
        static void CheckHintEconomy()
        {
            var dir=Path.Combine(Path.GetTempPath(),"MemoryShopHintCheck_"+Guid.NewGuid().ToString("N"));
            try
            {
                var hs=new SaveService(dir);int price=DemoLevels.HintPrice,free=DemoLevels.FreeHintsPerChapter;
                Assert(hs.Data.coins==DemoLevels.StartingCoins,"new save starts with "+DemoLevels.StartingCoins+" coins");
                hs.Data.coins=price+5;bool paid;
                for(int i=0;i<free;i++)Assert(hs.UseHint(0,free,price,out paid)&&!paid&&hs.Data.coins==price+5,"free hint "+(i+1)+" costs nothing");
                Assert(hs.UseHint(0,free,price,out paid)&&paid&&hs.Data.coins==5,"hint after the free ones costs "+price+" coins");
                Assert(!hs.UseHint(0,free,price,out paid)&&!paid&&hs.Data.coins==5,"no hint without enough coins");
                Assert(hs.UseHint(1,free,price,out paid)&&!paid,"free hints are counted per chapter");
                Assert(new SaveService(dir).FreeHintsUsed(0)==free,"free hint count is saved");
            }
            finally{try{Directory.Delete(dir,true);}catch{}}
        }
        static void SolveOrder(int index)
        {
            Call("StartPuzzle",index);
            var session=app.CurrentSession;
            var solution=DemoEngine.Solve(session.Level,new DemoState(),500000);
            Assert(solution.status=="solved","solver for order "+index);
            foreach(var cells in solution.solution)Assert(Call("PlaceCells",cells)==null,"place solver piece in order "+index);
            Assert(session.Won,"runtime UI committed complete board");
        }
        static void Tick()
        {
            if(!SessionState.GetBool("GckValidation",false))return;
            if(EditorApplication.timeSinceStartup-started>200){End("FAIL: Play Mode check timed out",1);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                if(runtimeError!=null)throw new Exception(runtimeError);
                if(++frames<15)return;
                app=UnityEngine.Object.FindObjectOfType<GckGameApp>();if(app==null)throw new Exception("Missing GCK bootstrap");
                if(stage==0)
                {
                    progress=new SaveService(Path.Combine(Path.GetTempPath(),"MemoryShopPlayCheck_"+Guid.NewGuid().ToString("N")));
                    progress.Data.soundVolume=0;
                    typeof(GckGameApp).GetField("save",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,progress);
                    typeof(GckGameApp).GetField("analytics",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,new AnalyticsService(progress));
                    Call("SkipIntro");Call("ApplySettings");Call("Show",4);
                    CheckDisplay();
                    Assert(GameObject.Find("Mai hero")!=null&&GameObject.Find("GCK Screen").GetComponentsInChildren<UnityEngine.UI.Image>().Any(i=>i.name.StartsWith("Pose Seamstress")),"hub shows Mai's pose");
                    CheckWorkshop();
                    CheckSettingsAndBack();
                    CheckHintEconomy();Assert(progress.Data.coins==DemoLevels.StartingCoins,"test save starts with the starting coins");
                    SolveOrder(0);Assert(DemoLevels.Unlocked(2,progress.Data.completed)&&progress.Data.coins==DemoLevels.StartingCoins+RewardAt(0),"reward + unlock from runtime completion");stage++;frames=0;return;
                }
                if(stage==1)
                {
                    if(app.CurrentScreen!=3)return;
                    Call("NextOrder");Assert(app.CurrentScreen==1,"result accepts next order");SolveOrder(1);
                    Assert(progress.Data.coins==TwoOrders&&DemoLevels.Unlocked(3,progress.Data.completed),"second order reward + unlock");stage++;frames=0;return;
                }
                if(stage==2)
                {
                    if(app.CurrentScreen!=3)return;
                    SolveOrder(0);Assert(progress.Data.coins==TwoOrders,"replaying does not duplicate rewards");stage++;frames=0;return;
                }
                if(stage==3)
                {
                    if(app.CurrentScreen!=3)return;
                    typeof(GckGameApp).GetField("teacher",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,true);
                    Call("StartPuzzle",8);var before=app.CurrentSession;var p=DemoEngine.Solve(before.Level,new DemoState()).solution[0];
                    Assert(Call("PlaceCells",p)==null&&before.State.pieces.Count==1,"place one patch");
                    Call("Pause");Assert(app.CurrentScreen==17,"pause");Call("Show",20);
                    Assert(ReferenceEquals(before,app.CurrentSession)&&before.State.pieces.Count==1,"resume / board skin retains placements");
                    Call("OpenSettings",18);Call("CloseModal");
                    Assert(ReferenceEquals(before,app.CurrentSession)&&before.State.pieces.Count==1,"settings preserves live puzzle");
                    Call("Undo");Assert(before.State.pieces.Count==0,"undo after resume");
                    Call("Redo");Assert(before.State.pieces.Count==1,"redo restores the piece");
                    {
                        // Press a painted square and drag onto an empty neighbour: the new square must take the pressed square's thread.
                        var map=before.PaintMap();var cell=before.State.pieces[0].cells.First(p=>before.Level.board.Any(b=>!map.ContainsKey(b)&&Mathf.Abs(b.x-p.x)+Mathf.Abs(b.y-p.y)==1));
                        var free=before.Level.board.First(b=>!map.ContainsKey(b)&&Mathf.Abs(b.x-cell.x)+Mathf.Abs(b.y-cell.y)==1);
                        Pv("BeginHold",cell);Pv("PickFromCell",cell,false);Pv("PaintAt",free);
                        Assert(before.PaintMap().TryGetValue(free,out var got)&&got==map[cell],"dragging off a painted square keeps its thread");
                        Call("Undo");Assert(!before.PaintMap().ContainsKey(free),"undo the dragged square");
                        Assert((bool)Pv("CanGrowIntoCardShape",new System.Collections.Generic.List<Vector2Int>{cell}),"one square can still grow into a card shape");
                        Assert(!(bool)Pv("CanGrowIntoCardShape",before.Level.board.ToList()),"the whole cloth as one patch is a wrong shape");
                    }
                    Call("Undo");
                    Call("Hint");
                    Assert(GameObject.Find("Hint destination")!=null,"hint marker exists");
                    Assert(progress.Data.coins==TwoOrders&&progress.FreeHintsUsed(DemoLevels.ChapterOf(app.CurrentSession.Level.id))==1,"first hint of a chapter is free");stage++;frames=0;return;
                }
                if(stage==4)
                {
                    Assert(GameObject.Find("Hint destination")!=null,"hint remains after updates");
                    Assert(progress.PurchaseThread(80)&&progress.Data.coins==TwoOrders-80,"shop purchase");Assert(!progress.PurchaseThread(80),"duplicate purchase rejected");
                    Call("EquipThread");Assert(progress.Data.threadEquipped,"equipment persists");stage++;frames=0;return;
                }
                if(stage>=5&&stage<=7)
                {
                    Call("Profile",stage-5);Assert(GameObject.Find("GCK Screen").GetComponentsInChildren<UnityEngine.UI.Image>().Any(i=>i.name.StartsWith("Pose ")),"painted pose shown");stage++;frames=0;return;
                }
                if(stage==8)
                {
                    for(int i=0;i<21;i++)Call("Show",i);typeof(GckGameApp).GetField("teacher",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,false);
                    Assert(progress.Data.completed.Count==2&&progress.Data.coins==TwoOrders-80,"navigation has no reward side effects");
                    End("PASS: "+checks+" Unity Play Mode assertions. Candy hub, solve, result, next order, replay reward, pause/resume, Undo, persistent hint, purchase, equipment, and 21 screen routes. Test progress used an isolated directory; player save was not modified.",0);
                }
            }
            catch(Exception e){End("FAIL: "+e,1);}
        }
        static void CheckWorkshop()
        {
            Assert(GameObject.Find("Workshop room")!=null&&GameObject.Find("Quests")!=null&&GameObject.Find("Shop")!=null&&GameObject.Find("Daily")!=null,"hub has its panels and shortcuts");
            Assert(GameObject.Find("Quests").GetComponent<UnityEngine.UI.Button>()!=null&&GameObject.Find("Open settings").GetComponent<UnityEngine.UI.Button>()!=null,"panels and corner buttons are real buttons");
            Assert(GameObject.Find("Back")==null,"the workshop is the root screen: no back button");
            Assert(GameObject.Find("Main action")!=null,"main action button");
            Assert(GckArt.Load("Candy/ui/panel_cream")!=null&&GckArt.Load("Candy/poses/mai_proud")!=null&&GckArt.Load("Candy/brand/logo")!=null,"candy art kit imported");
            Call("SetCharacterMenu",false);
            Assert(GameObject.Find("Character menu input")==null&&GameObject.Find("Character menu panel")==null,"close menu removes its hit targets");
            Call("SetCharacterMenu",true);
            Assert(GameObject.Find("Character menu input")!=null&&GameObject.Find("Character menu panel")!=null,"reopen character menu");
            Call("Show",4);Call("NextHeroPose");
            Assert(GameObject.Find("GCK Screen").GetComponentsInChildren<UnityEngine.UI.Image>().Any(i=>i.name.StartsWith("Pose Seamstress")),"hero changes pose");
            Call("TalkToCharacter",1);
            Assert(GameObject.Find("Character conversation")!=null,"granny conversation");
            Call("Show",4);Call("TalkToCharacter",2);
            Assert(GameObject.Find("Character conversation")!=null,"merchant conversation");
            Call("Show",4);
        }
        static void CheckDisplay()
        {
            var camera=GameDisplay.EnsureCamera();int count=Camera.allCamerasCount;
            Assert(camera!=null&&camera.enabled&&camera.targetTexture==null&&camera.targetDisplay==0,"Display 1 has an active rendering camera");
            Assert(GameDisplay.EnsureCamera()==camera&&Camera.allCamerasCount==count,"camera setup is idempotent");
            var design=GameObject.Find("Design 1600 x 900").GetComponent<RectTransform>();
            Assert(design.rect.width==1600&&design.rect.height==900,"authored UI coordinate system retained");
            Call("Show",5);
            var button=GameObject.Find("Thread equipment action").GetComponent<UnityEngine.UI.Button>();
            Assert(button.GetComponentInChildren<UnityEngine.UI.Text>().fontSize>=26,"equipment action remains readable");
            Assert(button.GetComponent<RectTransform>().sizeDelta.x>=250,"equipment action fills original artwork button");
            button.onClick.Invoke();Assert(app.CurrentScreen==5,"thread set action works in place");
            Call("Show",4);
        }
        static void CheckSettingsAndBack()
        {
            Call("Show",4);var page=GameObject.Find("GCK Screen");
            Assert(UIFactory.HeadingFont==Resources.Load<Font>("Fonts/GameBody"),"headings use Baloo 2");
            Assert(UIFactory.Font==Resources.Load<Font>("Fonts/Nunito-Bold"),"body copy uses Nunito");
            foreach(char glyph in "ẮẶẤẬẾỆỖỘỚỢỨỰĐ")Assert(UIFactory.HeadingFont.HasCharacter(glyph)&&UIFactory.Font.HasCharacter(glyph),"accented glyph "+glyph);
            Call("OpenSettings",18);
            Assert(app.CurrentScreen==18&&GameObject.Find("GCK Screen")==page,"settings overlays current page");
            var slider=GameObject.Find("Master volume").GetComponent<UnityEngine.UI.Slider>();
            float originalVolume=progress.Data.soundVolume;
            foreach(float value in new[]{0f,.5f,1f})
            {
                slider.value=value;UnityEngine.Canvas.ForceUpdateCanvases();
                Assert(slider.fillRect.rect.width<=((RectTransform)slider.fillRect.parent).rect.width+.1f,"volume fill stays in its rail at "+value);
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(slider.transform,slider.handleRect);
                var rect=((RectTransform)slider.transform).rect;
                Assert(bounds.min.x>=rect.xMin-.1f&&bounds.max.x<=rect.xMax+.1f&&bounds.size.y<=rect.height+.1f,"volume knob stays inside control at "+value);
            }
            slider.value=originalVolume;
            GameObject.Find("Settings back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert(app.CurrentScreen==4&&GameObject.Find("GCK Screen")==page,"settings Back restores the same page");
            Call("Show",5);Call("Show",8);
            Assert(app.CurrentScreen==8,"thread sets lead on to the shop");
            GameObject.Find("Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Assert(app.CurrentScreen==5,"Back returns shop to equipment");
            GameObject.Find("Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Assert(app.CurrentScreen==4,"Back returns equipment to workshop");
            foreach(int id in new[]{0,1,3,5,6,7,8,9,10,11,12,13,14,15,16,17,21})
            {
                Call("Show",id);UnityEngine.Canvas.ForceUpdateCanvases();
                var current=GameObject.Find("GCK Screen");
                Assert(!current.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i=>i.name.StartsWith("Screens/Screen")),"no baked screen/old characters in menu "+id);
                foreach(var frame in current.GetComponentsInChildren<RectTransform>().Where(t=>t.name.EndsWith(" panel")))
                foreach(var control in frame.GetComponentsInChildren<UnityEngine.UI.Selectable>())
                {
                    var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(frame,(RectTransform)control.transform);
                    Assert(bounds.min.x>=frame.rect.xMin-1&&bounds.max.x<=frame.rect.xMax+1&&bounds.min.y>=frame.rect.yMin-1&&bounds.max.y<=frame.rect.yMax+1,"control stays inside menu frame "+id+" / "+control.name);
                }
            }
            Call("Show",4);
        }
        static void End(string result,int code)
        {
            SessionState.SetBool("GckValidation",false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            File.WriteAllText("Docs/GckUnityValidation.txt",result);Debug.Log(result);
            if(Application.isBatchMode)EditorApplication.Exit(code);else EditorApplication.isPlaying=false;
        }
    }
}
