using System;
using System.IO;
using System.Text.Json;
namespace SevenBells
{
    static class PlayJournal
    {
        public static void Orders(GuildOrders orders) => UnityEngine.PlayerPrefs.RequireTest();
        internal sealed class Day { public int ready, claimed; }
        public static void Update(Action<Day> record) => UnityEngine.PlayerPrefs.RequireTest();
        public static void Wallet(SupplyAmounts a,SupplyAmounts b) => UnityEngine.PlayerPrefs.RequireTest();
    }
}
namespace UnityEngine
{
    sealed class SerializeField : Attribute {}
    class Sprite {}
    public struct Color32 { public Color32(int r,int g,int b,int a){} }
    static class Mathf
    {
        public static int Clamp(int n,int a,int b)=>Math.Clamp(n,a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
    }
    static class Debug { public static void LogWarning(string t)=>throw new Exception(t); }
    static class Random
    {
        internal static System.Random Seeded;
        public static int Range(int a,int b)=>Seeded?.Next(a,b)??throw new NotSupportedException();
        public static float value=>Seeded?.NextSingle()??throw new NotSupportedException();
    }
    static class PlayerPrefs
    {
        static System.Collections.Generic.Dictionary<string,object> prefs;
        internal static bool RejectWrite;
        internal static void StartTest(){prefs=new();RejectWrite=false;}
        internal static void RequireTest(){if(prefs==null)throw new Exception("Unexpected player write");}
        public static bool HasKey(string key)=>prefs?.ContainsKey(key)==true;
        public static int GetInt(string key,int fallback=0)=>prefs!=null && prefs.TryGetValue(key,out var v)?(int)v:fallback;
        public static string GetString(string key,string fallback)=>prefs!=null && prefs.TryGetValue(key,out var v)?(string)v:fallback;
        public static void SetString(string key,string value){
            RequireTest();
            if(RejectWrite)throw new IOException("Simulated storage failure");
            prefs[key]=value;
        }
        public static void SetInt(string key,int value){RequireTest();prefs[key]=value;}
        public static void DeleteKey(string key){RequireTest();prefs.Remove(key);}
        public static void Save()=>RequireTest();
    }
    class TextAsset { public string text; }
    static class Resources { public static TextAsset Load<T>(string path)=>new TextAsset{text=File.ReadAllText(path+".json")}; }
    static class JsonUtility
    {
        // Approximate Unity field serialization only for the in-memory save tests.
        internal static JsonSerializerOptions TestFields;
        public static T FromJson<T>(string raw)
        {
            try { return JsonSerializer.Deserialize<T>(raw,TestFields??new JsonSerializerOptions{IncludeFields=true}); }
            catch(JsonException ex) { throw new ArgumentException("Invalid JSON",nameof(raw),ex); }
        }
        public static string ToJson(object item)=>JsonSerializer.Serialize(item,TestFields??throw new NotSupportedException());
    }
}
