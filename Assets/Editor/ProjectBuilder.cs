using System;
using System.IO;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MemoryShop.EditorTools
{
    public static class ProjectBuilder
    {
        [MenuItem("Memory Shop/Prepare Project")]
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Resources/Levels");Directory.CreateDirectory("Assets/Scenes");
            var levels=BuiltinLevels.Create();foreach(var l in levels){string path=$"Assets/Resources/Levels/Level_{l.number:00}.asset";if(!File.Exists(path))AssetDatabase.CreateAsset(l,path);else UnityEngine.Object.DestroyImmediate(l);}
            const string scenePath="Assets/Scenes/Main.unity";
            if(!File.Exists(scenePath)) {var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Game Bootstrap",typeof(GameBootstrap));GameDisplay.EnsureCamera();EditorSceneManager.SaveScene(scene,scenePath);}
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
            // Keep company/product identity: changing it would change the existing save directory.
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=false;
            PlayerSettings.colorSpace=ColorSpace.Gamma;PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("MEMORYSHOP_PREPARED");
        }
        [MenuItem("Memory Shop/Run Validation")]
        public static void ValidateAll()
        {
            Prepare();int assertions=0;
            void Assert(bool condition,string message){assertions++;if(!condition)throw new Exception("CHECK FAILED: "+message);}
            var levels=Resources.LoadAll<LevelDefinition>("Levels").OrderBy(l=>l.number).ToList();Assert(levels.Count>=15,"15 built-in levels");
            foreach(var l in levels)
            {
                Assert(l.ValidateData().Count==0,"Level "+l.number+" data: "+string.Join(",",l.ValidateData()));
                var result=PuzzleSolver.Solve(l,null,500000,5000);Assert(result.status==SolveStatus.Solved,"Level "+l.number+" solvable: "+result.status);
                var board=new BoardModel(l);foreach(var p in result.solution)Assert(board.TryPlace(p,out _),"place solution "+l.number);
                Assert(board.IsComplete,"complete "+l.number);Assert(board.Undo()&&!board.IsComplete,"undo completion "+l.number);
                board.Reset();Assert(board.PlacedCount==0,"reset "+l.number);Assert(board.Undo(),"undo reset "+l.number);
                foreach(var patch in l.patches){Assert(Geometry.Key(patch.cells)==Geometry.Key(Geometry.Transform(patch.cells,4,false)),"4 turns identity");Assert(Geometry.Key(patch.cells)==Geometry.Key(Geometry.Transform(Geometry.Transform(patch.cells,0,true),0,true)),"double flip identity");}
                Debug.Log($"LEVEL_CHECK {l.number:00}: {result.nodes} nodes, {result.milliseconds} ms");
            }
            var first=levels[0];var model=new BoardModel(first);var bad=new Placement{patchId=first.patches[0].id,origin=new Vector2Int(-100,0)};Assert(!model.TryPlace(bad,out _)&&!model.CanUndo,"invalid placement does not mutate history");
            var valid=PuzzleSolver.Solve(first).solution;Assert(model.TryPlace(valid[0],out _),"place first");
            var overlap=valid[1].Copy();overlap.origin=valid[0].origin;Assert(!model.TryPlace(overlap,out _),"reject overlap");
            int before=model.CoveredCount;Assert(!model.TryPlace(bad,out _)&&before==model.CoveredCount,"invalid retains original");
            Assert(model.Remove(valid[0].patchId)&&model.Undo()&&model.IsPlaced(valid[0].patchId),"undo remove");
            var impossible=UnityEngine.Object.Instantiate(first);impossible.seams.Clear();foreach(var c in impossible.target)foreach(var d in new[]{Vector2Int.right,Vector2Int.up})if(impossible.target.Contains(c+d))impossible.seams.Add(new Seam(c,c+d));
            Assert(PuzzleSolver.Solve(impossible).status==SolveStatus.Impossible,"fully divided grid impossible");UnityEngine.Object.DestroyImmediate(impossible);
            var temp=Path.Combine(Path.GetTempPath(),"MemoryShopValidation_"+Guid.NewGuid().ToString("N"));var storage=new SaveService(temp);Assert(storage.Complete(1),"save");var restored=new SaveService(temp);Assert(restored.IsUnlocked(2)&&restored.Data.completed.Contains(1),"restore progress");
            File.WriteAllText(Path.Combine(temp,"memory-shop-v1.json"),"broken");Assert(new SaveService(temp).IsUnlocked(1),"corrupt save safe fallback");
            // Sound effects (2026-12-08): every cue is a recorded Cozy SFX clip, short, mono and decompressed for instant play.
            foreach(var cue in new[]{"click","tick","pop","pick","place","stamp","flip","stitch","oops","back","snip","page","coin","sparkle","keepsake","complete","bell","story_arrive","story_sigh","story_yes"})
            {
                var clip=Resources.Load<AudioClip>("Audio/SFX/sfx_"+cue);Assert(clip!=null,"sfx clip "+cue);
                Assert(clip.length>.03f&&clip.length<3f&&clip.channels==1,"sfx clip shape "+cue+" ("+clip.length+" s, "+clip.channels+" ch)");
                var imp=(AudioImporter)AssetImporter.GetAtPath("Assets/Resources/Audio/SFX/sfx_"+cue+".ogg");Assert(imp.defaultSampleSettings.loadType==AudioClipLoadType.DecompressOnLoad&&imp.defaultSampleSettings.compressionFormat==AudioCompressionFormat.PCM&&imp.forceToMono&&imp.defaultSampleSettings.sampleRateOverride==32000,"sfx mobile import (decompress on load, PCM, mono, 32 kHz) "+cue);
            }
            Assert(Resources.Load<AudioClip>("Audio/music_main")!=null,"background music kept");
            File.WriteAllText("ValidationResults.txt",$"PASS — {assertions} assertions; {levels.Count} levels solved and replayed.\nUnity {Application.unityVersion}\n{DateTime.UtcNow:O}\n");Debug.Log($"MEMORYSHOP_VALIDATION_PASS {assertions}");
        }
        [MenuItem("Memory Shop/Build Windows")]
        public static void BuildWindows()
        {
            ValidateAll();Directory.CreateDirectory("Builds/Windows");
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName="Builds/Windows/TiemVaKyUc.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed: "+result.summary.result);Debug.Log("MEMORYSHOP_BUILD_PASS");
        }
    }
}
