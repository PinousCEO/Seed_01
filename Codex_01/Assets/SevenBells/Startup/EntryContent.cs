using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SevenBells
{
    // These are shared by the menu, the battle scene and subsequent returns to the menu.
    // Boot artwork and the error UI live outside the catalog so a failed load can be retried.
    public static class EntryContent
    {
        public const string Required = "entry-required";
        public static IReadOnlyList<string> Plaza {get;} = new[] {
            "VillageSites","VillageYard","VillageTrim","PlazaSpring","VillageWorks","VillageDecor","PlazaCrew","PlazaRuins"
        };
        public static IReadOnlyList<string> Combat {get;} = new[] { "SpellEmblems","SpellStickers" };

        static readonly Dictionary<string,AsyncOperationHandle> leases = new();
        static bool initialized;
        static string Key<T>(string name) => (typeof(T)==typeof(Texture2D)?"plaza/":"combat/")+name;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            GameContent.Reset();
            Release();
            initialized=false;
            Application.quitting-=Release;
            Application.quitting+=Release;
        }

        internal static void Release()
        {
            foreach(var op in leases.Values)
                if(op.IsValid())Addressables.Release(op);
            leases.Clear();
        }

        internal static T Get<T>(string name) where T : UnityEngine.Object
        {
            if(leases.TryGetValue(Key<T>(name),out var op) && op.IsValid())return op.Result as T;
#if UNITY_EDITOR
            // Allow artists to play a scene in isolation, bypassing Entry.
            string path=typeof(T)==typeof(Texture2D)?"Plaza/"+name+".png":"Combat/"+name+".bytes";
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/SevenBells/Content/"+path);
#else
            return null;
#endif
        }

        internal static async Task Wait(AsyncOperationHandle op,CancellationToken token,Action<float> progress=null)
        {
            while(!op.IsDone)
            {
                progress?.Invoke(op.PercentComplete);
                await Awaitable.NextFrameAsync(token);
            }
            token.ThrowIfCancellationRequested();
            if(op.Status!=AsyncOperationStatus.Succeeded)
                throw op.OperationException??new InvalidOperationException("Content operation failed.");
        }

        static async Task Load<T>(string name,CancellationToken token) where T : UnityEngine.Object
        {
            var key=Key<T>(name);
            if(leases.ContainsKey(key))return;
            var op=Addressables.LoadAssetAsync<T>(key);
            try
            {
                await Wait(op,token);
                if(!op.Result)throw new InvalidOperationException("Empty asset "+key);
                leases.Add(key,op);
            }
            catch
            {
                if(op.IsValid())Addressables.Release(op);
                throw;
            }
        }

        internal static async Task Prepare(Action<float,string> show,CancellationToken token)
        {
            // Progress counts finished assets, with separate steps for the catalog and scene.
            var catalog=GuildSettings.Copy("리소스 목록 확인 중","Checking game files");
            show(0,catalog);
            if(!initialized)
            {
                var init=Addressables.InitializeAsync(false);
                try { await Wait(init,token,p=>show(.08f*p,catalog));initialized=true; }
                finally { if(init.IsValid())Addressables.Release(init); }
            }
            show(.08f,catalog);
            await ContentTransfer.Ensure(new[]{Required},GuildSettings.Copy("광장 필수 자료","Plaza essentials"),
                token,(p,label)=>show(.08f+.52f*p,label));
            int done=0,total=Plaza.Count+Combat.Count;
            void Step(string description)=>show(Mathf.Lerp(.60f,.70f,done/(float)total),description);
            try
            {
                foreach(var name in Plaza)
                {
                    Step(GuildSettings.Copy("광장 준비 중","Preparing the plaza"));
                    await Load<Texture2D>(name,token);
                    done++;
                    await Awaitable.NextFrameAsync(token);
                }
                foreach(var name in Combat)
                {
                    Step(GuildSettings.Copy("주문 준비 중","Preparing spells"));
                    await Load<TextAsset>(name,token);
                    done++;
                    await Awaitable.NextFrameAsync(token);
                }
                var menu=GuildSettings.Copy("장비와 메뉴 준비 중","Preparing inventory and menus");
                show(.70f,menu);
                await GameContent.PrepareSession(p=>show(.70f+.08f*p,menu),token);
            }
            catch
            {
                GameContent.Release();
                Release();
                throw;
            }
        }
    }
}
