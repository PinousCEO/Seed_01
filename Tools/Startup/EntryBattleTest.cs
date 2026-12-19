#if SEVEN_BELLS_ENTRY_QA
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SevenBells
{
    // Opt-in continuation of EntryTest.Step.Back. Uses the already authenticated local guest.
    [DefaultExecutionOrder(12100)]
    internal sealed class EntryBattleTest : MonoBehaviour
    {
        const string Auto="SevenBells.Guest.Auto", Guest="SevenBells.Guest.Id";
        enum Stage { Depart, Spell, Pause, Home }
        Stage stage;
        Action<string> capture, click;
        Func<bool> preserved;
        Action<string,int> finish;
        SevenBellsGame game;
        TextAsset atlas;
        Texture2D yard;
        Task spell;
        string guest;
        int auto, width, height;
        double started, since, readyAt=-1;
        bool checkedSwords, done, engineError;

        internal static bool TryStart(EntryTest owner, Action<string> capture, Action<string> click,
                                      Func<bool> preserved, Action<string,int> finish)
        {
            var args=Environment.GetCommandLineArgs();
            if (!args.Contains("-entryBattle") || !args.Contains("-entryTest")) return false;
            if (!Application.isBatchMode || Application.companyName!="SevenBellsIsolatedQA" ||
                Application.productName!="SevenBellsEntry1218" || !args.Contains("-noaudio") ||
                args.Contains("-broken") || args.Contains("-signout") || SceneManager.GetActiveScene().name!="Main")
            {
                finish("battle requires isolated Main and normal entry",41);
                return true;
            }
            var qa=owner.gameObject.AddComponent<EntryBattleTest>();
            qa.capture=capture;
            qa.click=click;
            qa.preserved=preserved;
            qa.finish=finish;
            qa.guest=PlayerPrefs.GetString(Guest,"");
            qa.auto=PlayerPrefs.GetInt(Auto,0);
            qa.atlas=EntryContent.Get<TextAsset>("SpellStickers");
            qa.yard=EntryContent.Get<Texture2D>("VillageYard");
            if (!qa.atlas || !qa.yard || qa.guest.Length==0 || qa.auto!=1 || !preserved())
            {
                qa.End("missing loaded plaza or combat content or guest",42);
                return true;
            }
            // Check the decoded texture dimensions against the packed PNG, without a file fallback.
            var data=qa.atlas.bytes;
            if (data.Length<24 || data[0]!=137 || data[1]!=80 || data[2]!=78 || data[3]!=71)
            {
                qa.End("invalid spell atlas",43);
                return true;
            }
            int Dimension(int i) => (data[i]<<24)|(data[i+1]<<16)|(data[i+2]<<8)|data[i+3];
            qa.width=Dimension(16);
            qa.height=Dimension(20);
            owner.enabled=false; // Preserve its observer, screenshot and completion helpers across both scenes.
            Application.logMessageReceived+=qa.Observe;
            qa.started=qa.since=Time.realtimeSinceStartupAsDouble;
            click("DepartButton");
            return true;
        }

        void Observe(string message,string trace,LogType kind)
        {
            if (kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert) engineError=true;
        }
        void End(string reason,int code)
        {
            if (done) return;
            done=true;
            Application.logMessageReceived-=Observe;
            finish(reason,code);
        }
        void Next(Stage next)
        {
            stage=next;
            since=Time.realtimeSinceStartupAsDouble;
            readyAt=-1;
        }
        bool Settled(bool ready,double duration)
        {
            if (!ready) { readyAt=-1; return false; }
            double now=Time.realtimeSinceStartupAsDouble;
            if (readyAt<0) readyAt=now;
            return now-readyAt>=duration;
        }
        void LateUpdate()
        {
            if (done) return;
            try { Tick(); }
            catch(Exception ex) { End("battle "+stage+" "+ex.GetType().Name,44); }
        }
        void Tick()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if (engineError) { End("engine error during battle "+stage,45); return; }
            if (now-started>65 || now-since>30) { End("battle timeout "+stage,46); return; }
            if (guest!=PlayerPrefs.GetString(Guest,"") || auto!=PlayerPrefs.GetInt(Auto,0))
            { End("guest changed during battle",47); return; }
            string scene=SceneManager.GetActiveScene().name;
            if (scene!="Main" && scene!="SevenBells") { End("unexpected scene during battle",48); return; }
            if (!atlas || EntryContent.Get<TextAsset>("SpellStickers")!=atlas || !yard || EntryContent.Get<Texture2D>("VillageYard")!=yard)
            { End("addressable content released during transition",49); return; }
            switch(stage)
            {
                case Stage.Depart:
                    // Never discard a local camp to force this test through.
                    if (GameObject.Find("ContinueTrail")) { End("existing camp left untouched",50); return; }
                    if (scene!="SevenBells" || MenuTileWipe.Playing) return;
                    if (!GameContent.Load<AudioClip>("Audio/SFX/Board/breach"))
                    { End("missing battle content",55); return; }
                    if (!game) game=FindFirstObjectByType<SevenBellsGame>();
                    if (!Settled(game && game.Battle!=null && game.ReadyForMove && game.Battle.foes.Count>0,.7)) return;
                    capture("Battle");
                    int cell=game.Battle.foes[0].Cell;
                    // Condemnation emits six LightSword quads on a target. Invoke the game's
                    // presentation path without a damage callback or changes to the match board.
                    spell=game.court.PlayWorldSpell(4,5,new[]{cell},cell%BellBattle.Columns,1f,game.destroyCancellationToken);
                    Next(Stage.Spell);
                    return;
                case Stage.Spell:
                    if (scene!="SevenBells" || !game || spell.IsCanceled || spell.IsFaulted)
                    { End("battle spell playback failed",51); return; }
                    if (!checkedSwords && SwordCount()>=5)
                    {
                        checkedSwords=true;
                        Debug.Log("QA live spell 45 LightSword UVs on "+width+"x"+height+" SpellStickers");
                        capture("Spell");
                    }
                    if (!spell.IsCompleted || now-since<.9) return;
                    if (!checkedSwords) { End("no live LightSword atlas geometry",52); return; }
                    if (!game.CanPause || !game.hud.pause.IsInteractable()) { End("pause unavailable",53); return; }
                    Next(Stage.Pause);
                    game.hud.pause.onClick.Invoke();
                    return;
                case Stage.Pause:
                    if (!Settled(game && game.hud.IsPaused && game.returnToTown &&
                        game.returnToTown.isActiveAndEnabled && game.returnToTown.IsInteractable(),.5)) return;
                    capture("Pause");
                    Next(Stage.Home);
                    click("ReturnToTown");
                    return;
                case Stage.Home:
                    if (!Settled(scene=="Main" && !MenuTileWipe.Playing && GameObject.Find("SettingsButton") &&
                        GameObject.Find("DepartButton") && GameObject.Find("NavGear"),.75)) return;
                    if (Time.timeScale<=0 || !preserved()) { End("battle return or profile invalid",54); return; }
                    if (GameContent.Load<AudioClip>("Audio/SFX/Board/breach"))
                    { End("battle content retained in Main",56); return; }
                    capture("BattleBack");
                    End("entry gear battle SpellStickers LightSword return plaza profile",0);
                    return;
            }
        }

        int SwordCount()
        {
            var vfx=game.court.GetComponentInChildren<SpellVfx>();
            if (!vfx || !vfx.Spells.Drawn) return 0;
            var layer=GameObject.Find("ClassicVfxSpellArt");
            if (!layer) return 0;
            var renderer=layer.GetComponent<MeshRenderer>();
            var texture=renderer.sharedMaterial.mainTexture;
            if (!renderer.enabled || !texture || texture.width!=width || texture.height!=height) return 0;
            var mesh=layer.GetComponent<MeshFilter>().sharedMesh;
            if (mesh.vertexCount<20) return 0;
            var uv=mesh.uv;
            var cell=StickerSheet.Cells[(int)Sticker.LightSword];
            int count=0;
            for(int i=0;i+3<uv.Length;i+=4)
                if (uv[i]==cell.min && uv[i+2]==cell.max) count++;
            return count;
        }
    }
}
#endif
