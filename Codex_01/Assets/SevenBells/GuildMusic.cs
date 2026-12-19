using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace SevenBells
{
    // Two music sources survive the tile wipe. A track shared by several screens
    // keeps its playback position, even when the player changes tabs rapidly.
    internal sealed class GuildMusic : MonoBehaviour
    {
        const string BuiltIn="GuildTheme";
        const float Fade=.52f;
        static GuildMusic instance;
        readonly AudioSource[] decks=new AudioSource[2];
        readonly bool[] owned=new bool[2];
        string[] desired;
        string playing;
        int current;
        bool switching;
        float blend=1,volume,duck=1,duckUntil;

        internal static void Menu(MainMenu.Page page)
        {
            string name=page switch {
                MainMenu.Page.Gear or MainMenu.Page.Accessories=>"Equipment",
                MainMenu.Page.Pets=>"Pets",MainMenu.Page.Summon=>"Summon",
                MainMenu.Page.Dungeon=>"DungeonHall",MainMenu.Page.Shop=>"Shop",
                _=>"Plaza"
            };
            if(name=="Plaza")Select(name,BuiltIn);
            else Select(name,"Plaza",BuiltIn);
        }

        internal static void Room(BellBattle battle,bool festival)
        {
            string boss=battle.FeaturedFoe!=null?"Boss":null;
            string special=festival || battle.TripMode!=Trip.Ordinary?"Challenge":null;
            if(battle.Dungeon>0)
                Select(boss,special,"Dungeon"+battle.Dungeon.ToString("D2"),"Dungeon","Expedition");
            else Select(boss,special,"Chapter"+(battle.Region+1).ToString("D2"),"Expedition");
        }

        internal static void Result(bool won)=>Select(won?"Victory":"Defeat");

        internal static void Duck(float seconds)
        {
            if(instance)instance.duckUntil=Time.unscaledTime+seconds;
        }

        static void Select(params string[] options)
        {
            if(!instance)
            {
                var host=new GameObject("Guild music");
                DontDestroyOnLoad(host);
                instance=host.AddComponent<GuildMusic>();
            }
            instance.desired=options;
            if(!instance.switching)instance.StartCoroutine(instance.Change());
        }

        void Awake()
        {
            for(int i=0;i<2;i++)
            {
                var source=decks[i]=GuildSettings.Source(gameObject);
                source.volume=0;source.loop=true;source.priority=32;
            }
            GuildSettings.MusicChanged+=SetVolume;
            SetVolume();
        }
        void SetVolume()
        {
            volume=GuildSettings.Gain(SoundChannel.Music);
            Apply();
        }
        void Apply()
        {
            float gain=volume*duck;
            decks[current].volume=gain*blend;
            decks[1-current].volume=gain*(1-blend);
        }
        void Update()
        {
            if(AudioListener.pause)return;
            bool quiet=Time.unscaledTime<duckUntil;
            float level=Mathf.MoveTowards(duck,quiet?.43f:1,Time.unscaledDeltaTime*(quiet?5f:1.8f));
            if(level==duck && blend>=1)return;
            duck=level;
            if(blend<1)
            {
                blend=Mathf.Min(1,blend+Time.unscaledDeltaTime/Fade);
                if(blend>=1)Clear(1-current);
            }
            Apply();
        }
        void Clear(int i)
        {
            var source=decks[i];
            var clip=source.clip;
            source.Stop();source.clip=null;
            if(owned[i] && clip)Destroy(clip);
            owned[i]=false;
        }

        static readonly string[] Extensions={".ogg",".wav",".mp3"};
        static readonly AudioType[] Types={AudioType.OGGVORBIS,AudioType.WAV,AudioType.MPEG};

        IEnumerator Change()
        {
            switching=true;
            try
            {
                while(true)
                {
                    while(blend<1)yield return null;
                    var request=desired;
                    AudioClip music=null;
                    string track=null;
                    bool created=false;
                    foreach(string name in request)
                    {
                        if(string.IsNullOrEmpty(name))continue;
                        if(name==playing){track=name;break;}
                        if(name==BuiltIn)music=GuildSettings.Clip(BuiltIn);
                        else
                        {
#if UNITY_STANDALONE || UNITY_STANDALONE_WIN || UNITY_EDITOR
                            // Player folder overrides take precedence over imported music.
                            string file=Path.Combine(Application.streamingAssetsPath,"Music",name);
                            for(int j=0;j<Extensions.Length;j++)
                            {
                                string path=file+Extensions[j];
                                if(!File.Exists(path))continue;
                                using var read=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,Types[j]);
                                var audio=(DownloadHandlerAudioClip)read.downloadHandler;
                                audio.streamAudio=true;
                                yield return read.SendWebRequest();
                                if(read.result==UnityWebRequest.Result.Success)music=audio.audioClip;
                                if(music && music.samples>0 && music.loadState!=AudioDataLoadState.Failed)
                                {
                                    music.name=name;
                                    created=true;
                                    break;
                                }
                                if(music)Destroy(music);
                                music=null;
                                Debug.LogWarning("Music unavailable: "+name+Extensions[j]);
                            }
#endif
                            if(!music)music=Resources.Load<AudioClip>("Audio/Music/"+name);
                        }
                        if(music){track=name;break;}
                    }
                    if(request!=desired)
                    {
                        if(created)Destroy(music);
                        continue;
                    }
                    if(track!=playing)
                    {
                        playing=track;
                        current=1-current;
                        owned[current]=created;
                        var next=decks[current];
                        next.clip=music;
                        blend=0;
                        Apply();
                        if(music)next.Play();
                    }
                    break;
                }
            }
            finally{switching=false;}
        }

        void OnDestroy()
        {
            GuildSettings.MusicChanged-=SetVolume;
            for(int i=0;i<2;i++)if(decks[i])Clear(i);
            if(instance==this)instance=null;
        }
    }
}
