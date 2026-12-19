using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SevenBells
{
    // The boot scene, menu wipe and rematch controls serialize changes of scope.
    // UI and combat rendering only look up objects that have already arrived.
    public static class GameContent
    {
        public const string Library="Assets/SevenBells/Content/Library/";
        public const string Shared="session", Workshop="workshop", Battle="battle", Loadout="loadout";
        public const string Gear="Watermill/GearIcons/", Regions="Watermill/Regions/";
        public static string PackKey(string pack)=>"pack/"+pack;
        static readonly string[] CommonPacks={"Guild","Inventory","Guide","MenuAudio","Transitions"};
        static readonly string[] BattlePacks={"Battlefield","BattleAudio","SpellAudio","AugmentAudio"};

        public static string Scope(string pack)=>pack switch {
            "Cast"=>Workshop, "Weapons" or "Terrain"=>Loadout,
            _ when Array.IndexOf(BattlePacks,pack)>=0=>Battle,
            _ when Array.IndexOf(CommonPacks,pack)>=0=>Shared,
            _=>throw new ArgumentException("Unknown content pack "+pack)
        };

        sealed class Cache
        {
            readonly Dictionary<string,Object> assets=new(StringComparer.Ordinal);
            readonly Dictionary<string,AsyncOperationHandle> handles=new(StringComparer.Ordinal);

            internal bool Find(string key,out Object obj)=>assets.TryGetValue(key,out obj);
            internal async Task Fetch<T>(string key,CancellationToken token) where T:Object
            {
                if(handles.ContainsKey(key))return;
                var op=Addressables.LoadAssetAsync<T>(key);
                try
                {
                    await EntryContent.Wait(op,token);
                    if(!op.Result)throw new InvalidOperationException("Missing "+key);
                    if(op.Result is ContentPack pack)pack.Register(assets);
                    else assets.Add(key,op.Result);
                    handles.Add(key,op);
                }
                catch
                {
                    if(op.IsValid())Addressables.Release(op);
                    throw;
                }
            }

            internal void Clear()
            {
                assets.Clear();
                foreach(var op in handles.Values)if(op.IsValid())Addressables.Release(op);
                handles.Clear();
            }
        }

        static readonly Cache shared=new(), workshop=new(), battle=new();
        static Cache selected=new(), retiring;
        static bool ready;

        internal static void Reset()
        {
            Release();
            SceneManager.sceneLoaded-=SceneLoaded;
            SceneManager.sceneLoaded+=SceneLoaded;
            Application.quitting-=Release;
            Application.quitting+=Release;
        }

        static void SceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(mode!=LoadSceneMode.Single)return;
            if(scene.name=="Main")ClearBattle();
            if(scene.name=="SevenBells")
            {
                ClearWorkshop();
                retiring?.Clear();
                retiring=null;
            }
            if(scene.name=="Entry"){Release();EntryContent.Release();}
        }

        internal static void ClearWorkshop()=>workshop.Clear();

        internal static void ClearBattle()
        {
            retiring?.Clear();
            retiring=null;
            selected.Clear();
            battle.Clear();
        }

        internal static void Release()
        {
            ready=false;
            ClearBattle();
            workshop.Clear();
            GuildCollection.ReleasePortraits();
            shared.Clear();
        }

        internal static async Task PrepareSession(Action<float> progress,CancellationToken token)
        {
            for(int i=0;i<CommonPacks.Length;i++)
            {
                await shared.Fetch<ContentPack>(PackKey(CommonPacks[i]),token);
                progress((i+1f)/CommonPacks.Length);
            }
            ready=true;
        }

        internal static async Task PrepareWorkshop(CancellationToken token)
        {
            if(!ready)return; // Editor play starting directly in Main.
            try
            {
                await ContentTransfer.Ensure(new[]{PackKey("Cast")},GuildSettings.Copy("장비와 동료 자료","Gear and companions"),token);
                await workshop.Fetch<ContentPack>(PackKey("Cast"),token);
            }
            catch { workshop.Clear();throw; }
        }

        // Snapshot the same equipment and terrain that SevenBellsGame.Awake/Start will use.
        internal static async Task PrepareBattle(ExpeditionProfile profile,CancellationToken token,int? nextRegion=null)
        {
            if(!ready)return;
            var kit=ExpeditionEntry.Snapshot(profile)??profile;
            var region=nextRegion??ExpeditionEntry.RegionFor(profile,kit,ExpeditionEntry.Special);
            var next=new Cache();
            try
            {
                var files=new List<string>();
                foreach(string pack in BattlePacks)files.Add(PackKey(pack));
                var party=kit.Party;
                var weapons=new HashSet<string>();
                foreach(int hero in party.Length==0?new[]{kit.Equipped}:party)
                {
                    int id=kit.BattleWeapon(hero)?.id??hero;
                    weapons.Add(Gear+$"gear_{id:D3}");
                }
                files.AddRange(weapons);
                var terrain=new List<string>();
                if(ExpeditionEntry.Mode==0 && region>0 && ExpeditionEntry.Special!=Trip.Cache)
                {
                    string key=Regions+RaidCodex.RouteKey(region);
                    terrain.Add(key+"-court");
                    terrain.Add(key+"-bed");
                }
                files.AddRange(terrain);
                await ContentTransfer.Ensure(files,GuildSettings.Copy("원정 준비 자료","Expedition files"),token);
                var tasks=new List<Task>();
                foreach(string pack in BattlePacks)tasks.Add(battle.Fetch<ContentPack>(PackKey(pack),token));
                foreach(string key in weapons)tasks.Add(next.Fetch<Sprite>(key,token));
                foreach(string key in terrain)tasks.Add(next.Fetch<Texture2D>(key,token));
                await Task.WhenAll(tasks);
                token.ThrowIfCancellationRequested();
                retiring=selected;
                selected=next;
            }
            catch
            {
                next.Clear();
                // The current scene still owns any previous loadout during a rematch.
                if(SceneManager.GetActiveScene().name=="Main")ClearBattle();
                throw;
            }
        }

        internal static T Load<T>(string path) where T:Object
        {
            if(shared.Find(path,out var obj) || workshop.Find(path,out obj) ||
               selected.Find(path,out obj) || battle.Find(path,out obj))
            {
                if(typeof(T)==typeof(Texture2D) && obj is Sprite sprite)return sprite.texture as T;
                return obj as T;
            }
#if UNITY_EDITOR
            if(!ready)return Direct<T>(path);
#endif
            return null;
        }

#if UNITY_EDITOR
        // Artists can still start Main or SevenBells directly without a boot scene.
        static T Direct<T>(string key) where T:Object
        {
            var bracket=key.IndexOf('[');
            var path=Library+(bracket<0?key:key.Substring(0,bracket));
            foreach(string ext in new[]{".png",".jpg",".bytes",".wav",".ogg",".json"})
            {
                if(!System.IO.File.Exists(path+ext))continue;
                if(bracket<0)return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path+ext);
                foreach(var obj in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path+ext))
                    if(obj is T sub && key==key.Substring(0,bracket)+"["+obj.name+"]")return sub;
            }
            return null;
        }
#endif
    }
}
