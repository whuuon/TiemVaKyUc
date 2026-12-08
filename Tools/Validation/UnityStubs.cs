// Verification host only. Not shipped in Assets. Compiles and runs the unchanged domain source.
using System;
namespace UnityEngine
{
    public class ScriptableObject { public static T CreateInstance<T>() where T:new()=>new T(); }
    public class CreateAssetMenuAttribute:Attribute { public string menuName,fileName; }
    public class TextAreaAttribute:Attribute {}
    public class RangeAttribute:Attribute { public RangeAttribute(int a,int b){} }
    public struct Color { public float r,g,b,a; public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;} }
    public struct Vector2Int:IEquatable<Vector2Int>
    {
        public int x,y;public Vector2Int(int x,int y){this.x=x;this.y=y;}
        public static Vector2Int up=>new Vector2Int(0,1);public static Vector2Int down=>new Vector2Int(0,-1);public static Vector2Int right=>new Vector2Int(1,0);public static Vector2Int left=>new Vector2Int(-1,0);
        public static Vector2Int operator +(Vector2Int a,Vector2Int b)=>new Vector2Int(a.x+b.x,a.y+b.y);
        public static Vector2Int operator -(Vector2Int a,Vector2Int b)=>new Vector2Int(a.x-b.x,a.y-b.y);
        public static bool operator ==(Vector2Int a,Vector2Int b)=>a.Equals(b);public static bool operator !=(Vector2Int a,Vector2Int b)=>!a.Equals(b);
        public bool Equals(Vector2Int b)=>x==b.x&&y==b.y;public override bool Equals(object o)=>o is Vector2Int b&&Equals(b);public override int GetHashCode()=>HashCode.Combine(x,y);public override string ToString()=>$"({x},{y})";
    }
}

namespace UnityEngine
{
 public static class Application { public static string persistentDataPath => System.IO.Path.GetTempPath(); }
 public static class Debug { public static void LogWarning(object message) {} }
 public static class Mathf { public static float Clamp01(float n)=>System.Math.Clamp(n,0f,1f); }
 public static class JsonUtility
 {
  static readonly System.Text.Json.JsonSerializerOptions options=new System.Text.Json.JsonSerializerOptions { IncludeFields=true };
  public static T FromJson<T>(string json)=>System.Text.Json.JsonSerializer.Deserialize<T>(json,options);
  public static string ToJson(object o,bool pretty=false)=>System.Text.Json.JsonSerializer.Serialize(o,o.GetType(),options);
 }
}
