using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MemoryShop.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TiemVaCharacters;
namespace MemoryShop.EditorTools
{
    [InitializeOnLoad]
    public static class GckValidation
    {
        static int stage,frames;static double started;static GckGameApp app;
        static GckValidation(){if(SessionState.GetBool("GckValidation",false)){started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
        public static void Run()
        {
            ProjectBuilder.ValidateAll();
            for(int i=0;i<21;i++)if(Resources.Load<Texture2D>("Gck/Screens/Screen"+i.ToString("00"))==null)throw new Exception("Missing screen "+i);
            foreach(var n in new[]{"Seamstress","Grandma","Merchant"}){var p=Resources.Load<GameObject>("Characters/Prefabs/"+n);if(p==null||p.GetComponent<CharacterPuppet>().portraitMaterial==null)throw new Exception("Missing puppet/material "+n);}
            SessionState.SetBool("GckValidation",true);started=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");EditorApplication.isPlaying=true;
        }
        static void Call(string name,params object[] args){typeof(GckGameApp).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,args);}
        static void Tick()
        {
            if(!SessionState.GetBool("GckValidation",false))return;
            if(EditorApplication.timeSinceStartup-started>200){End("FAIL: Play Mode timeout",1);return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                if(++frames<60)return;
                app=UnityEngine.Object.FindObjectOfType<GckGameApp>();if(app==null)throw new Exception("GCK bootstrap not active");
                if(stage==0){Call("StartPuzzle",0);stage++;frames=0;return;}
                if(stage>=1&&stage<=21){Call("Show",stage-1);stage++;frames=0;return;}
                if(stage>=22&&stage<=24){Call("Profile",stage-22);var puppet=UnityEngine.Object.FindObjectsOfType<CharacterPuppet>().First(p=>p.gameObject.activeInHierarchy);puppet.React();if(puppet.Duration<1||puppet.Duration>1.5f)throw new Exception("Reaction duration");stage++;frames=0;return;}
                End("PASS: Unity import, 21 screen navigation, live puzzle startup, three character prefab reactions. Visual quality still requires human review.",0);
            }
            catch(Exception e){End("FAIL: "+e,1);}
        }
        static void End(string text,int exit){SessionState.SetBool("GckValidation",false);File.WriteAllText("Docs/GckUnityValidation.txt",text);Debug.Log(text);EditorApplication.Exit(exit);}
    }
}
