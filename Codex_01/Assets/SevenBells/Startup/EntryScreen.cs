using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SevenBells.GuildSettings;

namespace SevenBells
{
    public sealed class EntryScreen : MonoBehaviour
    {
        [SerializeField] Texture2D dawn;
        RectTransform canvas, painting, dock, action, progress, fill;
        DawnLight glints;
        Button button;
        Button stats;
        Text statsLabel;
        Text caption, note, status, percent;
        bool busy;
        Rect previousArea;
        Vector2 previousSize;
        int value=-1;
        static readonly Color Navy=new Color32(9,21,46,255),Rich=new Color32(73,35,20,255),
            Honey=new Color32(255,206,103,255),Ivory=new Color32(255,240,190,255);

        void Awake()
        {
            if(Application.isMobilePlatform)Screen.orientation=ScreenOrientation.Portrait;
            var go=new GameObject("EntryCanvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var screen=go.GetComponent<Canvas>();
            screen.renderMode=RenderMode.ScreenSpaceOverlay;
            screen.sortingOrder=30;
            canvas=(RectTransform)go.transform;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(720,1280);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            // Apply the reference resolution before measuring the illustration on frame one.
            Canvas.ForceUpdateCanvases();
            if(!FindFirstObjectByType<EventSystem>())
                new GameObject("EventSystem",typeof(EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            var backdrop=UiKit.Panel("Night",canvas,Navy,0);
            UiKit.Fill(backdrop.rectTransform);
            var illustration=UiKit.Rect("Morning",canvas).gameObject.AddComponent<RawImage>();
            illustration.texture=dawn;illustration.raycastTarget=false;
            painting=illustration.rectTransform;
            painting.anchorMin=painting.anchorMax=painting.pivot=new Vector2(.5f,1);
            glints=UiKit.Rect("Sunrise",painting).gameObject.AddComponent<DawnLight>();
            glints.raycastTarget=false;
            UiKit.Fill(glints.rectTransform);
            dock=UiKit.Rect("EntryActions",canvas);
            dock.sizeDelta=new Vector2(700,214);
            dock.anchorMin=dock.anchorMax=new Vector2(.5f,0);
            BuildControls();
            Layout();
        }

        static Text Label(RectTransform parent,string name,int size,float y,float w,float h,Color ink,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=UiKit.Label(name,parent,UiKit.SemiBold,size,ink,align);
            label.alignByGeometry=true;
            label.rectTransform.sizeDelta=new Vector2(w,h);
            label.rectTransform.anchoredPosition=Vector2.up*y;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=Mathf.RoundToInt(size*.75f);
            label.resizeTextMaxSize=size;
            return label;
        }
        static Image Layer(string name,RectTransform parent,Color tint,float width,float height,float y,int radius)
        {
            var piece=UiKit.Panel(name,parent,tint,radius);
            piece.rectTransform.sizeDelta=new Vector2(width,height);
            piece.rectTransform.anchoredPosition=Vector2.up*y;
            return piece;
        }
        void BuildControls()
        {
            var basePlate=Layer("GuestLogin",dock,new Color32(84,46,29,255),450,99,0,38);
            basePlate.raycastTarget=true;
            action=basePlate.rectTransform;
            action.localScale=Vector3.one*.9f;
            button=action.gameObject.AddComponent<Button>();
            var edge=Layer("Gilding",action,new Color32(233,151,46,255),444,92,3,36);
            Layer("Ivory",edge.rectTransform,Ivory,438,85,3,34);
            var face=Layer("Gold",edge.rectTransform,Honey,429,76,2,32);
            Layer("Highlight",edge.rectTransform,new Color32(255,248,194,85),419,37,19,23);
            for(int i=-1;i<=1;i+=2)
            {
                var gem=Layer("Diamond",edge.rectTransform,new Color32(150,78,27,255),15,15,0,2);
                gem.rectTransform.anchoredPosition=new Vector2(i*172,1);
                gem.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Layer("Center",gem.rectTransform,Ivory,8,8,0,1);
            }
            caption=Label(edge.rectTransform,"ActionText",34,3,307,68,Rich);
            button.targetGraphic=face;
            button.onClick.AddListener(Enter);
            note=Label(dock,"GuestNotice",21,-69,670,66,new Color32(228,236,255,255));
            note.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(0,-2);
            var choice=Layer("EntryStats",dock,new Color32(9,21,46,218),331,56,-83,25);
            choice.raycastTarget=true;
            stats=choice.gameObject.AddComponent<Button>();
            stats.targetGraphic=choice;
            statsLabel=Label(choice.rectTransform,"Caption",22,0,314,52,Ivory);
            stats.onClick.AddListener(StatsChoice);

            progress=UiKit.Rect("EntryProgress",dock);UiKit.Fill(progress);
            status=Label(progress,"Status",26,26,404,50,Color.white,TextAnchor.MiddleLeft);
            status.rectTransform.anchoredPosition+=Vector2.left*66;
            percent=Label(progress,"Percent",24,26,125,50,Honey,TextAnchor.MiddleRight);
            percent.rectTransform.anchoredPosition+=Vector2.right*205.5f;
            // Sunlit cobbles can fall directly behind the loading text on shorter screens.
            foreach(var label in new[]{status,percent})
            {
                var outline=label.gameObject.AddComponent<Outline>();
                outline.effectColor=Navy;
                outline.effectDistance=new Vector2(1.5f,-1.5f);
            }
            var track=Layer("Rail",progress,new Color32(218,166,89,255),546,22,-9,11);
            Layer("Channel",track.rectTransform,Navy,542,18,0,9);
            fill=Layer("Loaded",track.rectTransform,Honey,534,11,0,6).rectTransform;
            glints.LoadingBar=fill;
            fill.pivot=new Vector2(0,.5f);
            fill.anchoredPosition=Vector2.left*267;
            var glint=Layer("LeadingLight",fill,Ivory,16,16,0,8);
            glint.rectTransform.anchorMin=glint.rectTransform.anchorMax=new Vector2(1,.5f);
            Label(progress,"Tip",20,-67,660,53,new Color32(207,224,249,255)).text=
                Copy("같은 색 보석을 4개 모으면 특수 보석이 생깁니다","Match four gems of one color to create a special gem.");
            progress.gameObject.SetActive(false);
            action.gameObject.SetActive(false);
        }

        void Layout()
        {
            Rect safe=Screen.safeArea;
            var size=canvas.rect.size;
            if(size==previousSize && safe==previousArea)return;
            previousSize=size;previousArea=safe;
            if(size.x<=0 || size.y<=0)return;
            float ratio=size.y/Mathf.Max(1,Screen.height);
            float bottom=safe.yMin*ratio,top=(Screen.height-safe.yMax)*ratio;
            float space=Mathf.Max(1,size.y-bottom-top);
            // Keep the whole sign above the plaza. Only sky and blossoms occupy the top 6%.
            // Tall phones may crop up to 3% off each side, clear of the party and lettering.
            float sky=Mathf.Max(0,top-space*.06f);
            float width=Mathf.Min(size.x*1.06f,(size.y-bottom-sky)*dawn.width/dawn.height);
            float height=width*dawn.height/dawn.width;
            float extra=Mathf.Max(0,size.y-bottom-sky-height);
            painting.sizeDelta=new Vector2(width,height);
            painting.anchoredPosition=new Vector2(0,-sky);
            glints.Frame(sky,height,size.y,Mathf.Max(0,(size.x-width)*.5f));
            float scale=Mathf.Min(width,safe.width*ratio)/720;
            dock.localScale=Vector3.one*scale;
            // The cat's paw ends at 85.5% of the illustration. Share the clear paving between
            // the guest button and loading display, leaving the notice above the home indicator.
            dock.anchoredPosition=new Vector2((safe.center.x-Screen.width*.5f)*ratio,bottom+121*scale+.42f*extra);
        }

        const string StoryKey="SevenBells.Guest.Prologue";
        void StatsChoice()
        {
            if(busy || !stats.interactable)return;
            stats.interactable=button.interactable=false;
            var shade=UiKit.Panel("StatsConsent",canvas,new Color32(5,13,30,196),0);
            UiKit.Fill(shade.rectTransform);shade.raycastTarget=true;
            var panel=Layer("Consent",shade.rectTransform,Navy,634,474,0,29).rectTransform;
            Label(panel,"Title",34,180,576,62,Honey).text=Copy("플레이 통계 · 선택 사항","Optional play statistics");
            Label(panel,"Privacy",23,40,560,206,Color.white).text=Copy(
                "동의 후 첫 로그인·웹툰·전투 진행과 메뉴 이용,\n장비·소환·건설, 의뢰·재화와 광고 보상을\n이 기기에만 28일간 집계합니다.\n외부 전송은 없으며 광장 메뉴의 원정 기록에서\n언제든지 중지하고 삭제할 수 있습니다.",
                "After consent, this device keeps 28 days of sign-in, story, combat, menu, equipment, summon, building, quest, currency and ad reward totals. Nothing is sent off-device. Stop and delete from Plaza records anytime.");
            void Choice(string id,float x,string title,bool accept){
                var face=Layer(id,panel,accept?Honey:Ivory,267,76,-157,25);
                face.rectTransform.anchoredPosition+=Vector2.right*x;
                face.raycastTarget=true;
                var b=face.gameObject.AddComponent<Button>();b.targetGraphic=face;
                Label(face.rectTransform,"Title",24,0,258,64,Rich).text=title;
                b.onClick.AddListener(()=>{
                    if(accept)PlayJournal.Enable();
                    stats.interactable=button.interactable=true;
                    Destroy(shade.gameObject);Prompt(false);
                });
                if(!accept && EventSystem.current)EventSystem.current.SetSelectedGameObject(face.gameObject);
            }
            Choice("KeepOff",-144,Copy("꺼두기","Keep off"),false);
            Choice("AcceptStats",144,Copy("동의하고 켜기","Enable"),true);
        }
        RectTransform page;
        int turn;

        void Update()
        {
            Layout();
            if(page)FitPage();
        }

        void FitPage()
        {
            var safe=Screen.safeArea;
            float unit=canvas.rect.height/Mathf.Max(1,Screen.height);
            page.localScale=Vector3.one*(unit*Mathf.Min(safe.width/720,safe.height/1280));
            page.anchoredPosition=(safe.center-new Vector2(Screen.width,Screen.height)*.5f)*unit;
        }

        void StoryButton(string id,string title,float x,float y,int width,int direction)
        {
            bool primary=direction==1;
            var face=Layer(id,page,primary?Honey:new Color32(36,52,82,255),width,84,y,32);
            face.rectTransform.anchoredPosition=new Vector2(x,y);
            face.raycastTarget=true;
            var control=face.gameObject.AddComponent<Button>();
            control.targetGraphic=face;
            control.onClick.AddListener(()=>{if(turn==0)turn=direction;});
            var titleLabel=Label(face.rectTransform,"Caption",28,0,width-20,74,primary?Rich:Ivory);
            titleLabel.text=title;
            titleLabel.raycastTarget=false;
            if(primary && EventSystem.current)EventSystem.current.SetSelectedGameObject(face.gameObject);
        }

        // Crop the original illustrations around a focal point measured from the top left.
        RectTransform Frame(float y,float height,Texture2D art,float x,float top,float span,string line,bool speech=false)
        {
            var edge=Layer("Frame",page,Ivory,666,height+6,y,0).rectTransform;
            var photo=UiKit.Rect("Art",edge).gameObject.AddComponent<RawImage>();
            photo.rectTransform.sizeDelta=new Vector2(660,height);
            photo.texture=art;
            float h=span*art.width*height/(660*art.height);
            photo.uvRect=new Rect(Mathf.Clamp(x-span/2,0,1-span),Mathf.Clamp(1-top-h/2,0,1-h),span,h);
            var box=Layer("Dialogue",edge,speech?Ivory:new Color32(9,21,46,240),speech?460:636,68,
                (speech?1:-1)*(height/2-46),speech?32:4).rectTransform;
            if(speech)box.anchoredPosition+=Vector2.left*84;
            Label(box,"Line",26,0,box.sizeDelta.x-22,60,speech?Rich:Ivory).text=line;
            return edge;
        }

        void DrawStory(int number)
        {
            bool first=number==1;
            var heading=Label(page,"Chapter",32,562,first?430:620,70,Honey);
            if(first)heading.rectTransform.anchoredPosition+=Vector2.left*100;
            heading.text=first?
                Copy("01   사라진 종소리","01   The Silent Bell"):Copy("02   첫 번째 의뢰","02   The First Request");
            if(first)
            {
                StoryButton("StorySkip",Copy("건너뛰기","Skip"),237,562,180,2);
                Frame(342,308,EntryContent.Get<Texture2D>("PlazaSpring"),.5f,.56f,1,
                    Copy("매일 아침, 일곱 종이 광장을 깨웠다.","Each morning, seven bells woke the plaza."));
                Frame(28,274,dawn,.64f,.38f,.39f,
                    Copy("그날은 여섯 번에서 멈췄다.","That day, the bells stopped at six."));
                var ruins=Frame(-322,382,EntryContent.Get<Texture2D>("PlazaRuins"),.5f,.56f,1,
                    Copy("“광장이… 어디 갔지?”","“Where did the plaza go?”"),true);
                var cat=UiKit.Rect("Builder",ruins).gameObject.AddComponent<RawImage>();
                cat.texture=EntryContent.Get<Texture2D>("PlazaCrew");
                cat.uvRect=new Rect(0,0,.33f,.49f);
                cat.rectTransform.sizeDelta=new Vector2(252,250);
                cat.rectTransform.anchoredPosition=new Vector2(175,-58);
            }
            else
            {
                Frame(354,284,dawn,.265f,.55f,.38f,
                    Copy("“지도엔 아직 광장이 있어!”","“It’s still on the map!”"),true);
                var map=Frame(53,272,dawn,.266f,.59f,.115f,
                    Copy("지도 위, 보석 세 개가 한 줄로 빛났다.","Three gems lit up in a row on the map."));
                for(int i=-1;i<=1;i++)
                {
                    var gem=Layer("Gem",map,Ivory,76,76,36,10).rectTransform;
                    gem.anchoredPosition+=Vector2.right*(i*130);
                    gem.localRotation=Quaternion.Euler(0,0,45);
                    Layer("Sapphire",gem,new Color32(26,119,222,255),66,66,0,9);
                    Layer("Facet",gem,new Color32(74,225,255,255),44,44,4,7);
                    Layer("Spark",gem,Color.white,14,14,17,6);
                }
                Frame(-307,412,dawn,.5f,.641f,1,
                    Copy("“성문으로 가자! 마지막 종을 울리러!”","“To the gate! Let’s ring the last bell!”"));
                StoryButton("StoryBack",Copy("이전","Back"),-222,-576,204,-1);
            }
            StoryButton(first?"StoryNext":"StoryFinish",first?Copy("다음   ›","Next   ›"):Copy("원정 광장으로","Enter the plaza"),
                first?0:110,-576,first?500:416,1);
        }

        async Task ReadStory(int number,CancellationToken token)
        {
            var curtain=UiKit.Panel("Prologue",canvas,Navy,0);
            UiKit.Fill(curtain.rectTransform);
            curtain.raycastTarget=true;
            dock.gameObject.SetActive(false);
            try
            {
                while(number<=2)
                {
                    turn=0;
                    page=UiKit.Rect("StoryPage",curtain.rectTransform);
                    page.sizeDelta=new Vector2(720,1280);
                    FitPage();
                    DrawStory(number);
                    PlayJournal.Reach(PlayJournal.First.Story);
                    while(turn==0)await Awaitable.NextFrameAsync(token);
                    number+=turn;
                    if(number>2)PlayJournal.Reach(PlayJournal.First.StoryDone,turn==2);
                    PlayerPrefs.SetInt(StoryKey,number);
                    PlayerPrefs.Save();
                    page.gameObject.SetActive(false);
                    Destroy(page.gameObject);
                    page=null;
                }
            }
            finally
            {
                if(curtain)Destroy(curtain.gameObject);
                if(dock)dock.gameObject.SetActive(true);
            }
        }

        void Start()
        {
            if(GuestSession.Remembered)Enter();
            else Prompt(false);
        }
        void Prompt(bool failed)
        {
            busy=false;
            bool known=ExpeditionProfile.HasLocalSave;
            bool offer=!known && !failed;
            stats.gameObject.SetActive(offer);
            stats.interactable=!PlayJournal.Enabled;
            statsLabel.text=PlayJournal.Enabled?Copy("플레이 통계 · 켜짐","Statistics on"):Copy("플레이 통계 · 꺼짐  ›","Statistics off  ›");
            action.anchoredPosition=Vector2.up*(offer?53:0);
            note.rectTransform.anchoredPosition=Vector2.up*(offer?-18:-69);
            progress.gameObject.SetActive(false);
            note.gameObject.SetActive(true);
            action.gameObject.name=failed?"RetryEntry":"GuestLogin";
            caption.text=failed?Copy("다시 시도","Retry"):known?Copy("원정 이어하기","Continue"):Copy("게스트로 시작","Play as guest");
            if(!failed)note.text=known?Copy("이 기기에 저장된 게스트 기록으로 이어갑니다","Continue with your guest save on this device."):
                Copy("기록은 이 기기에 저장되며 다음부터 자동 로그인됩니다","Your progress stays on this device. Next time, you'll sign in automatically.");
            action.gameObject.SetActive(true);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(action.gameObject);
        }

        void Report(float fraction,string text)
        {
            int next=Mathf.RoundToInt(100*Mathf.Clamp01(fraction));
            if(status.text!=text)status.text=text;
            if(next==value)return;
            value=next;
            percent.text=Copy("전체 ","Overall ")+next+"%";
            fill.sizeDelta=new Vector2(5.34f*next,11);
        }

        async void Enter()
        {
            if(busy)return;
            busy=true;
            stats.gameObject.SetActive(false);
            if(!ExpeditionProfile.HasLocalSave)PlayJournal.Reach(PlayJournal.First.Guest);
            action.gameObject.SetActive(false);
            note.gameObject.SetActive(false);
            progress.gameObject.SetActive(true);
            var token=destroyCancellationToken;
            string problem=Copy("자료를 불러오지 못했어요. 연결 상태와 저장 공간을 확인해 주세요.","Check your connection and free space, then try again.");
            try
            {
                Report(0,Copy("게임 준비 중","Starting up"));
                await Awaitable.NextFrameAsync(token);
                await EntryContent.Prepare(Report,token);
                PlayJournal.Reach(PlayJournal.First.Files);
                if(!Application.CanStreamedLevelBeLoaded("Main"))throw new InvalidOperationException("Missing Main scene.");
                problem=Copy("저장 기록을 열 수 없습니다. 기기 저장 공간을 확인해 주세요.","Unable to open your save. Check free space on this device.");
                Report(.8f,Copy("게스트 로그인 중","Signing in as guest"));
                await Awaitable.NextFrameAsync(token);
                // Load creates the expedition save. Persist a pending page before that first write.
                if(!ExpeditionProfile.HasLocalSave)PlayerPrefs.SetInt(StoryKey,1);
                GuestSession.SignIn();
                PlayJournal.Reach(PlayJournal.First.Login);
                int number=PlayerPrefs.GetInt(StoryKey,3);
                if(number==1 || number==2)await ReadStory(number,token);
                problem=Copy("광장을 열 수 없습니다. 설치 상태를 확인해 주세요.","The plaza could not open. Check your installation.");
                string opening=Copy("원정 광장으로 이동 중","Entering the plaza");
                var scene=SceneManager.LoadSceneAsync("Main");
                if(scene==null)throw new InvalidOperationException("Cannot load Main.");
                scene.allowSceneActivation=false;
                try
                {
                    while(scene.progress<.9f)
                    {
                        Report(.84f+.16f*scene.progress/.9f,opening);
                        await Awaitable.NextFrameAsync(token);
                    }
                    Report(1,opening);
                    await Awaitable.NextFrameAsync(token);
                }
                finally { scene.allowSceneActivation=true; }
            }
            catch(OperationCanceledException) { if(!token.IsCancellationRequested)Prompt(false); }
            catch(Exception e)
            {
                if(token.IsCancellationRequested)return;
                PlayJournal.EntryFailed();
                Debug.LogError("Entry failed: "+e.GetType().Name);
                note.text=problem;
                Prompt(true);
            }
        }
    }
}
