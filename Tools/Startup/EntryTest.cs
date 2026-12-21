#if SEVEN_BELLS_ENTRY_QA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        // Never call CompleteGate on the guest just to make a workshop available.
        internal static ExpeditionProfile EntryGearFixture()
        {
            var fixture=FromJson("");
            var step=JourneyGuide.At(JourneyFeature.Gear);
            fixture.bestGates[step.Chapter-1]=step.Room;
            fixture.readLessons|=step.Bit; // ShowPage must not save this temporary profile.
            return fixture;
        }
    }

    public sealed partial class MainMenu
    {
        internal ExpeditionProfile EntryTestProfile { get=>profile; set=>profile=value; }
    }

    // Standalone QA player only. No editor hooks, shipping build references or network access.
    [DefaultExecutionOrder(12000)]
    internal sealed class EntryTest : MonoBehaviour
    {
        const string Auto="SevenBells.Guest.Auto", Guest="SevenBells.Guest.Id", Save="SevenBells.Expedition.v1";
        enum Step { Prompt, Loading, Prologue, Plaza, LockedGear, ReturnFromForge, Gear, Back, Retry,
            Tools, Settings, Replay, AfterReplay, Exit }
        Step step;
        MainMenu menu;
        ExpeditionProfile guestProfile;
        bool broken, returning, done, progress, mid, clicked;
        string folder, originalId, originalSave;
        bool testLogout,restore,prologueDue;
        double started, since, shown = -1;
        int engineErrors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-entryTest");
            if (i < 0 || FindFirstObjectByType<EntryTest>()) return;
            if (i+1 >= args.Length || args[i+1].StartsWith("-") || !Application.isBatchMode ||
                Application.companyName != "SevenBellsIsolatedQA" || Application.productName != "SevenBellsEntry1218" ||
                !args.Contains("-noaudio") || SceneManager.GetActiveScene().name != "Entry")
            {
                Debug.LogError("FAIL entry QA requires isolated Entry player, batchmode, noaudio and output folder");
                Application.Quit(21);
                return;
            }
            var go = new GameObject("Entry QA");
            DontDestroyOnLoad(go);
            var qa = go.AddComponent<EntryTest>();
            qa.folder = args[i+1];
            try
            {
                Directory.CreateDirectory(qa.folder);
                qa.returning = args.Contains("-returning");
                qa.broken = args.Contains("-broken");
                qa.testLogout=args.Contains("-signout");
                qa.restore=args.Contains("-restore");
                qa.originalId = PlayerPrefs.GetString(Guest, "");
                qa.originalSave = PlayerPrefs.GetString(Save, "");
                qa.prologueDue = !PlayerPrefs.HasKey(Save) || qa.originalSave.Length>0 &&
                    JsonUtility.FromJson<ExpeditionProfile>(qa.originalSave).ProloguePending;
                if (qa.returning)
                {
                    if (qa.broken || PlayerPrefs.GetInt(Auto,0)!=1 || qa.originalId.Length==0 || qa.originalSave.Length==0)
                    {
                        qa.Finish("returning needs prior successful guest login and profile",22);
                        return;
                    }
                }
                else
                {
                    // This runs before Entry.Start. Keep the local guest and every existing expedition intact.
                    PlayerPrefs.SetInt(Auto,0);
                    PlayerPrefs.Save();
                }
                AudioListener.volume = 0;
                qa.started = Time.realtimeSinceStartupAsDouble;
                qa.Advance(qa.returning ? Step.Loading : Step.Prompt);
                Application.logMessageReceived += qa.Observe;
                Debug.Log("QA Entry "+(qa.broken?"missing content":qa.returning?"auto resume":"guest login"));
            }
            catch (Exception ex) { qa.Finish("init "+ex.GetType().Name,23); }
        }

        void Observe(string message,string stack,LogType type)
        {
            if (done) return;
            if (!broken && (type==LogType.Exception || type==LogType.Assert)) Finish("unexpected engine "+type,24);
            else if (type==LogType.Error) engineErrors++;
        }

        void Advance(Step next) { step=next; since=Time.realtimeSinceStartupAsDouble; shown=-1; }
        bool Stable(bool ready,double seconds)
        {
            if (!ready) { shown=-1; return false; }
            double now=Time.realtimeSinceStartupAsDouble;
            if (shown<0) shown=now;
            return now-shown>=seconds;
        }

        void Finish(string reason,int exitCode)
        {
            if (done) return;
            done=true;
            Application.logMessageReceived -= Observe;
            string result=(exitCode==0?"PASS ":"FAIL ")+reason;
            Debug.Log(result);
            try { File.WriteAllText(Path.Combine(folder,"result.txt"),result+Environment.NewLine); }
            catch { exitCode=25; }
            Application.Quit(exitCode);
        }

        static bool Visible(GameObject go)
        {
            if (!go || !go.activeInHierarchy || !(go.transform is RectTransform r)) return false;
            var canvas=r.GetComponentInParent<Canvas>();
            if (!canvas || !canvas.isActiveAndEnabled) return false;
            foreach (var g in r.GetComponentsInParent<CanvasGroup>())
            {
                if (g.alpha<.05f) return false;
                if (g.ignoreParentGroups) break;
            }
            var camera=canvas.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.rootCanvas.worldCamera;
            var p=RectTransformUtility.WorldToScreenPoint(camera,r.TransformPoint(r.rect.center));
            return r.rect.width>0 && r.rect.height>0 && p.x>=0 && p.y>=0 && p.x<Screen.width && p.y<Screen.height;
        }

        static bool Ready(string id)
        {
            var go=GameObject.Find(id);
            return Visible(go) && go.TryGetComponent<Button>(out var b) && b.isActiveAndEnabled && b.IsInteractable();
        }

        static Button Uncovered(string id)
        {
            if (!Ready(id) || !EventSystem.current) return null;
            var go=GameObject.Find(id);
            var r=(RectTransform)go.transform;
            var canvas=r.GetComponentInParent<Canvas>().rootCanvas;
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var ev=new PointerEventData(EventSystem.current) {
                pointerId=-1, button=PointerEventData.InputButton.Left,
                position=RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center))
            };
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(ev,hits);
            if (hits.Count==0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=go) return null;
            return go.GetComponent<Button>();
        }

        void Click(string id)
        {
            var button=Uncovered(id);
            if (!button) { Finish(id+" blocked or not visible",26); return; }
            Debug.Log("QA clicked "+id);
            button.onClick.Invoke();
        }

        bool Preserved()
        {
            string current=PlayerPrefs.GetString(Save,"");
            if (string.IsNullOrEmpty(current)) return false;
            if (originalSave.Length==0) originalSave=current;
            // A legal clock/visitor update can change serialized metadata during navigation.
            var before=JsonUtility.FromJson<ExpeditionProfile>(originalSave);
            var after=JsonUtility.FromJson<ExpeditionProfile>(current);
            return before!=null && after!=null && !after.ProloguePending && before.Gold==after.Gold &&
                before.Keys==after.Keys && before.Stones==after.Stones && before.Region==after.Region &&
                before.Unlocked==after.Unlocked && before.Gear.Select(x=>JsonUtility.ToJson(x))
                    .SequenceEqual(after.Gear.Select(x=>JsonUtility.ToJson(x))) &&
                before.Party.SequenceEqual(after.Party) && before.Town.plazaLevel==after.Town.plazaLevel;
        }

        void LateUpdate()
        {
            if (done) return;
            try { Tick(); }
            catch (Exception ex) { Finish(step+" "+ex.GetType().Name,27); }
        }

        void Tick()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if (now-started>100 || now-since>(step==Step.Loading?65:22)) { Finish("timeout "+step,28); return; }
            if (engineErrors>0 && !broken) { Finish("unexpected error "+step,29); return; }
            string scene=SceneManager.GetActiveScene().name;
            if (broken && (scene!="Entry" || SceneManager.GetSceneByName("Main").isLoaded))
            { Finish("missing content reached Main",30); return; }
            Canvas.ForceUpdateCanvases();
            switch (step)
            {
                case Step.Prompt:
                    if (scene!="Entry") { Finish("skipped guest login",31); return; }
                    if (!Stable(Ready("GuestLogin"),.9)) return;
                    Capture("Title");
                    Advance(Step.Loading);
                    clicked=true;
                    Click("GuestLogin");
                    return;
                case Step.Loading:
                    if (scene=="Entry")
                    {
                        if (Ready("RetryEntry"))
                        {
                            if (!broken || !clicked) { Finish("unexpected retry",32); return; }
                            Advance(Step.Retry);
                            return;
                        }
                        if ((!progress || !mid && GameObject.Find("Percent").GetComponent<Text>().text!="0%" && GameObject.Find("Percent").GetComponent<Text>().text!="8%") && Visible(GameObject.Find("EntryProgress")))
                        {
                            if (!progress) { progress=true; Capture("Progress"); }
                            else { mid=true; Capture("ProgressMid"); }
                        }
                        return;
                    }
                    if (scene!="Main" || !progress || returning==clicked)
                    { Finish("invalid Entry to Main transition",33); return; }
                    Advance(prologueDue ? Step.Prologue : Step.Plaza);
                    return;
                case Step.Prologue:
                case Step.Replay:
                    if(!Stable(BellPrologue.IsPlaying && Uncovered("SkipPrologue"),.6))return;
                    if(Ready("SettingsButton") || Ready("NavGear") || Ready("ReturnToTitle"))
                    { Finish("menu input behind prologue",59);return; }
                    Capture(step.ToString());
                    Advance(step==Step.Prologue ? Step.Plaza : Step.AfterReplay);
                    Click("SkipPrologue");
                    return;
                case Step.Retry:
                    if (!Stable(Ready("RetryEntry"),.7)) return;
                    if (!Uncovered("RetryEntry") || originalSave!=PlayerPrefs.GetString(Save,""))
                    { Finish("retry inaccessible or expedition changed",34); return; }
                    Capture("Error");
                    if(restore)
                    {
                        string staged=Directory.GetFiles(Path.Combine(Application.streamingAssetsPath,"aa"),"*.hold",SearchOption.AllDirectories).Single();
                        File.Copy(staged,staged.Substring(0,staged.Length-5),true);
                        restore=false;broken=false;engineErrors=0;
                        progress=mid=false;
                        Advance(Step.Loading);
                        Click("RetryEntry");
                        return;
                    }
                    Finish("missing content stayed in Entry with RetryEntry",0);
                    return;
                case Step.Plaza:
                case Step.Back:
                    if (scene!="Main") { Finish("left Main unexpectedly",35); return; }
                    if (!prologueDue && BellPrologue.IsPlaying) { Finish("unexpected prologue on return",60);return; }
                    if (!Stable(!MenuTileWipe.Playing && Visible(GameObject.Find("SettingsButton")) &&
                        Visible(GameObject.Find("DepartButton")) && Ready("NavGear"),.65)) return;
                    if(!WatermillArt.ItemIcon(299) || !WatermillArt.Augment(20) ||
                       !GameContent.Load<Texture2D>("Watermill/GuardianPortraits/"+RaidCodex.RouteKey(1)) ||
                       GameContent.Load<AudioClip>("Audio/SFX/Board/breach") || GameContent.Load<Texture2D>("Watermill/Atelier/SummonForge"))
                    { Finish("menu content lifetime mismatch",39); return; }
                    string id=PlayerPrefs.GetString(Guest,"");
                    if (id.Length==0 || (originalId.Length!=0 && originalId!=id) || PlayerPrefs.GetInt(Auto,0)!=1 || !Preserved())
                    { Finish("guest or expedition not preserved",36); return; }
                    if (step==Step.Back)
                    {
                        Capture("Back");
                        if(testLogout)
                        {
                            Advance(Step.Tools);
                            return;
                        }
                        if(EntryBattleTest.TryStart(this, Capture, Click, Preserved, Finish))return;
                        Finish((returning?"auto resume":"guest login")+" progress plaza gear return profile",0);
                        return;
                    }
                    originalId=id;
                    Capture("Plaza");
                    menu=FindFirstObjectByType<MainMenu>();
                    Advance(menu.EntryTestProfile.HasAccess(JourneyFeature.Gear)?Step.Gear:Step.LockedGear);
                    Click("NavGear");
                    return;
                case Step.LockedGear:
                    if(!Stable(!MenuTileWipe.Playing && GameObject.Find("ClosedWorkshop") && Ready("NavExpedition"),.6))return;
                    var closed=GameObject.Find("ClosedWorkshop").transform;
                    var condition=closed.Find("RestSign/UnlockCondition");
                    var goal=JourneyGuide.At(JourneyFeature.Gear);
                    if(!condition || !condition.GetComponent<Text>().text.Contains($"{goal.Chapter}장 {goal.Room}라운드")
                        || !closed.Find("AfterHours/ColdHearth") || GameObject.Find("WeaponWorkshop")
                        || GameObject.Find("WorkshopScene") || GameObject.Find("LockNotice") || GameObject.Find("ModalOverlay")
                        || GameContent.Load<Texture2D>("Watermill/Atelier/SummonForge") || !Preserved())
                    { Finish("locked gear feedback or workshop lifetime mismatch",57);return; }
                    Capture("LockedGear");
                    Advance(Step.ReturnFromForge);
                    Click("NavExpedition");
                    return;
                case Step.ReturnFromForge:
                    if(!Stable(!MenuTileWipe.Playing && !GameObject.Find("ClosedWorkshop") && Ready("DepartButton") && Ready("NavGear"),.3))return;
                    guestProfile=menu.EntryTestProfile;
                    menu.EntryTestProfile=ExpeditionProfile.EntryGearFixture();
                    Advance(Step.Gear);
                    Click("NavGear");
                    return;
                case Step.Tools:
                    if(!Stable(Ready("SettingsButton"),.45))return;
                    Advance(Step.Settings);Click("SettingsButton");return;
                case Step.Settings:
                    if(!Stable(Ready("ReturnToTitle"),.6))return;
                    Capture("Settings");
                    Advance(Step.Replay); Click("ReplayPrologue");return;
                case Step.AfterReplay:
                    if(!Stable(!BellPrologue.IsPlaying && Uncovered("ReplayPrologue"),.4))return;
                    if(!Preserved()) { Finish("replay changed guest profile",61);return; }
                    Advance(Step.Exit); Click("ReturnToTitle");return;
                case Step.Exit:
                    if(!Stable(Ready("GuestLogin"),.6))return;
                    Capture("SignOut");
                    if (scene!="Entry" || originalId!=PlayerPrefs.GetString(Guest,"") || PlayerPrefs.GetInt(Auto,0)!=0 || !Preserved())
                        { Finish("profile changed at sign out",38); return; }
                    Finish("guest sign out preserved expedition",0);return;
                case Step.Gear:
                    if (!Stable(scene=="Main" && !MenuTileWipe.Playing && Visible(GameObject.Find("SpellIcon")) &&
                        Ready("NavExpedition"),.4)) return;
                    if(GameObject.Find("ClosedWorkshop") || !GameContent.Load<Texture2D>("Watermill/Atelier/SummonForge"))
                    { Finish("missing workshop content",40); return; }
                    Capture("Gear");
                    if(guestProfile!=null){
                        menu.EntryTestProfile=guestProfile;
                        if(!Preserved() || ExpeditionProfile.FromJson(PlayerPrefs.GetString(Save,"")).HasAccess(JourneyFeature.Gear))
                        { Finish("gear fixture altered the guest save",58);return; }
                    }
                    Advance(Step.Back);
                    Click("NavExpedition");
                    return;
            }
        }

        // WaitForEndOfFrame does not resume reliably in batchmode. Render only the requested frames
        // from LateUpdate and put each overlay back before the next UI event.
        void Capture(string name)
        {
            var roots=FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c=>c.isRootCanvas && c.isActiveAndEnabled && c.renderMode==RenderMode.ScreenSpaceOverlay)
                .Select(c=>(canvas:c,camera:c.worldCamera,distance:c.planeDistance)).ToArray();
            if (roots.Length==0) throw new InvalidOperationException();
            int w=Screen.width,h=Screen.height;
            var cam=new GameObject("Entry QA Camera").AddComponent<Camera>();
            cam.enabled=false; cam.orthographic=true; cam.orthographicSize=h*.5f;
            cam.nearClipPlane=.1f; cam.farClipPlane=24;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.09f,.12f,.19f,1);
            var old=RenderTexture.active;
            var buf=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var pic=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=buf;
                foreach(var r in roots)
                {
                    r.canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    r.canvas.worldCamera=cam;
                    r.canvas.planeDistance=15;
                }
                Canvas.ForceUpdateCanvases();
                foreach(var other in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    if (other!=cam && other.isActiveAndEnabled && other.targetTexture) other.Render();
                cam.Render();
                RenderTexture.active=buf;
                pic.ReadPixels(new Rect(0,0,w,h),0,0,false);
                File.WriteAllBytes(Path.Combine(folder,name+".jpg"),pic.EncodeToJPG(96));
                Debug.Log("SHOT "+name+" "+w+"x"+h);
            }
            finally
            {
                RenderTexture.active=old;
                foreach(var r in roots) if (r.canvas)
                {
                    r.canvas.planeDistance=r.distance;
                    r.canvas.worldCamera=r.camera;
                    r.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(buf);
                Destroy(cam.gameObject);
                Destroy(pic);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
#endif
