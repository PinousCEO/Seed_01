using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        [Header("Published documents (HTTPS)")]
        [SerializeField] string privacyPolicyUrl;
        [SerializeField] string privacyPolicyEnglishUrl;
        [SerializeField] string termsOfServiceUrl;
        const string SupportEmail="ceo@pinous.co.kr";
        AudioSource settingsSample;
        RectTransform settingsPage;
        GameObject settingsOpener;

        static readonly Vector2 Middle = new Vector2(.5f,.5f);
        const int PaperBodySize=24, PaperDetailSize=22;
        const float SettingsFrameWidth=616, SettingsSideInset=46, SettingsVerticalInset=40;
        const float SettingsTitleHeight=64, SettingsBodyTop=140, SettingsGap=20;
        const float SoundHeight=136, MotionHeight=68, LanguageHeight=124, DocumentsHeight=332, GuestHeight=68, CloseHeight=84;
        const float SettingsFrameHeight=SettingsBodyTop+SoundHeight+MotionHeight+LanguageHeight+DocumentsHeight
            +GuestHeight+CloseHeight+5*SettingsGap+SettingsVerticalInset;
        const float SettingsBodyWidth = SettingsFrameWidth - 2 * SettingsSideInset;

        void StartGuildAudio()
        {
            settingsSample = GuildSettings.Source(gameObject);
        }

        void BuildSettingsButton(RectTransform header)
        {
            var button=UiKit.Panel("SettingsButton",header,Color.clear,0);
            Anchor(button.rectTransform,new Vector2(1,.5f),new Vector2(-36,0),new Vector2(84,86));
            var bezel=GuildPostcardGraphic.Make("Bezel",button.transform,GuildPostcardGraphic.Print.SettingsBezel);
            Anchor(bezel.rectTransform,Middle,Vector2.zero,Vector2.one*82);
            var icon=GuildNavigationEmblem.Settings(button.transform);
            Anchor(icon.rectTransform,Middle,Vector2.up,Vector2.one*54);
            settingsOpener=button.gameObject;
            // GuildPress already shows the tap. The shared canvas temporarily
            // disables input during a tab change, without dimming the cog.
            Click(button,ShowPlazaSettings).transition=Selectable.Transition.None;
        }

        void ShowPlazaSettings()
        {
            if (overlay || leaving || MenuTileWipe.Playing) return;
            if (plazaTools && plazaTools.gameObject.activeSelf) ShowPlazaTools(false);
            ClearExit();
            overlay=GuildPostcard.Overlay(root,"SettingsOverlay",new Color32(15,38,38,196));
            menuContent.interactable = menuContent.blocksRaycasts = false;
            BuildGuildSettings(false);
        }

        void BuildGuildSettings(bool focusLanguage,bool focusMotion=false)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            showingMobileSettings=false;
#endif
            if (settingsPage)
            {
                settingsPage.gameObject.SetActive(false);
                Destroy(settingsPage.gameObject);
            }
            settingsPage=GuildPostcardGraphic.Make("GuildSettings",overlay,Print.SettingsPaper).rectTransform;
            Anchor(settingsPage,Middle,Vector2.zero,new Vector2(SettingsFrameWidth,SettingsFrameHeight));
            var crest=GuildPostcardGraphic.Make("Crest",settingsPage,Print.SettingsBezel).rectTransform;
            Anchor(crest,new Vector2(.5f,1),Vector2.zero,Vector2.one*82);
            var gear=GuildNavigationEmblem.Settings(crest);
            gear.name="SettingsCrest";
            Anchor(gear.rectTransform,Middle,Vector2.up,Vector2.one*54);
            float titleY=SettingsFrameHeight*.5f-SettingsVerticalInset-SettingsTitleHeight*.5f;
            SettingsLabel(settingsPage,"Title",GuildSettings.Copy("설정","Settings"),0,titleY,SettingsBodyWidth,
                SettingsTitleHeight,39,GuildPostcardGraphic.IvoryType);
            var body=UiKit.Rect("SettingsBody",settingsPage);
            UiKit.Place(body,Vector2.zero,Vector2.one,new Vector2(SettingsSideInset,SettingsVerticalInset),
                new Vector2(-SettingsSideInset,-SettingsBodyTop));
            var stack = body.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = SettingsGap;
            stack.childAlignment = TextAnchor.MiddleCenter;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            var audioPanel = SettingsSection(body,"AudioControls",SoundHeight);
            AddVolumeRow(audioPanel,SoundChannel.Music,"배경음악","Music",36);
            AddVolumeRow(audioPanel,SoundChannel.Effects,"효과음","Effects",-36);
            var motion=SettingsSection(body,"Motion",MotionHeight);
            var motionIcon=GuildPostcardGraphic.Make("Icon",motion,Print.MotionBadge);
            Anchor(motionIcon.rectTransform,Middle,new Vector2(-SettingsBodyWidth*.5f+24,0),new Vector2(47,40));
            SettingsLabel(motion,"MotionTitle",GuildSettings.Copy("UI 애니메이션","UI motion"),-46,0,310,60,
                PaperBodySize,GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft);
            bool motionOn=GuildSettings.Motion;
            var motionButton=SettingAction(motion,"ToggleMotion",SettingsBodyWidth*.5f-78,0,156,62,
                motionOn?GuildSettings.Copy("켜짐","On"):GuildSettings.Copy("꺼짐","Off"),
                motionOn?Print.SwitchOn:Print.SwitchOff,()=>{
                    GuildSettings.Motion=!GuildSettings.Motion;
                    BuildGuildSettings(false,true);
                });
            var thumb=GuildPostcardGraphic.Make("SwitchKnob",motionButton.transform,Print.BrassKnob);
            Anchor(thumb.rectTransform,Middle,new Vector2(motionOn?47:-47,0),Vector2.one*46);
            var languages=SettingsSection(body,"Languages",LanguageHeight);
            SectionTitle(languages,"LanguageHeading",GuildSettings.Copy("설정창 언어","Settings language"),42);
            var korean = LanguageButton(languages,false);
            var english = LanguageButton(languages,true);
            var documents = SettingsSection(body,"Documents",DocumentsHeight);
            SectionTitle(documents,"DocumentsHeading",GuildSettings.Copy("안내","Information"),142);
            InformationRow(documents,"ReplayPrologue",GuildSettings.Copy("프롤로그 다시 보기","Replay prologue"),
                "›",84,64,()=>PlayPrologue(),30);
            string privacy=GuildSettings.English && !string.IsNullOrWhiteSpace(privacyPolicyEnglishUrl)
                ? privacyPolicyEnglishUrl : privacyPolicyUrl;
            DocumentRow(documents,"PrivacyPolicy",GuildSettings.Copy("개인정보 처리방침","Privacy policy"),privacy,12);
            InformationRow(documents,"SupportEmail",GuildSettings.Copy("고객 문의","Support"),SupportEmail+"  ›",-60,300,
                ()=>Application.OpenURL("mailto:"+SupportEmail));
            DocumentRow(documents,"TermsOfService",GuildSettings.Copy("이용약관","Terms of service"),termsOfServiceUrl,-132);
            foreach (float y in new[] {48f,-24f,-96f})
            {
                var line=UiKit.Panel("DocumentRule",documents,new Color32(178,105,39,104),0);
                line.raycastTarget=false;
                Anchor(line.rectTransform,Middle,new Vector2(0,y),new Vector2(SettingsBodyWidth,1.5f));
            }
            var account=SettingsSection(body,"GuestAccount",GuestHeight);
#if UNITY_ANDROID && !UNITY_EDITOR
            if(MobileServices.Available)
                SettingAction(account,"MobileSettings",-100,0,324,60,
                    MobileServices.Remote?GuildSettings.Copy("계정 및 알림","Account & alerts"):GuildSettings.Copy("마을 알림","Town alerts"),
                    Print.Choice,OpenMobileSettings);
            else
#endif
            SettingsLabel(account,"Guest",GuildSettings.Copy("이 기기의 게스트","Device guest")+"  ·  "+GuestSession.ShortId,
                -100,0,324,60,PaperDetailSize,GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft);
            SettingAction(account,"ReturnToTitle",SettingsBodyWidth*.5f-90,0,180,60,GuildSettings.Copy("로그아웃","Sign out"),Print.Choice,()=>{
                if(leaving || !Application.CanStreamedLevelBeLoaded("Entry"))return;
#if UNITY_ANDROID && !UNITY_EDITOR
                if(MobileServices.Remote)
                {
                    if(MobileServices.AccountState()=="busy"){OpenMobileSettings();return;}
                    MobileServices.Account("signOut");
                }
#endif
                leaving=true;
                GuestSession.SignOut();
                UnityEngine.SceneManagement.SceneManager.LoadScene("Entry");
            });
            var footer=SettingsSection(body,"Footer",CloseHeight);
            var close=SettingAction(footer,"CloseButton",0,0,SettingsBodyWidth,CloseHeight,
                GuildSettings.Copy("닫기","Close"),Print.Dismiss,CloseGuildSettings);
            if(!focusLanguage && !focusMotion)GuildMotion.Open(overlay,settingsPage);
            if(focusMotion)GuildMotion.Pulse((RectTransform)motionButton.transform,.07f);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(focusMotion?motionButton.gameObject:focusLanguage ? (GuildSettings.English ? english : korean).gameObject : close.gameObject);
        }

        static RectTransform SettingsSection(RectTransform body,string name,float height)
        {
            var section=UiKit.Rect(name,body);
            var layout=section.gameObject.AddComponent<LayoutElement>();
            layout.minHeight=layout.preferredHeight=height;
            return section;
        }

        void SectionTitle(RectTransform group,string name,string caption,float y)
        {
            var title=SettingsLabel(group,name,caption,0,y,SettingsBodyWidth,44,28,GuildPostcardGraphic.Tide,TextAnchor.MiddleLeft);
            float gap=title.preferredWidth+18, width=SettingsBodyWidth-gap;
            var rule=GuildPostcardGraphic.Make("Filigree",group,Print.SettingsRule);
            Anchor(rule.rectTransform,Middle,new Vector2(gap*.5f,y),new Vector2(width,16));
        }

        Button LanguageButton(RectTransform group,bool english)
        {
            const float gap=16, width=(SettingsBodyWidth-gap)*.5f;
            float x=(width+gap)*.5f*(english?1:-1);
            return SettingAction(group,english?"EnglishButton":"KoreanButton",x,-24,width,66,
                english?"English":"한국어",english==GuildSettings.English?Print.ChoiceActive:Print.Choice,() => {
                    if (GuildSettings.English==english) return;
                    GuildSettings.SetEnglish(english);
#if UNITY_ANDROID && !UNITY_EDITOR
                    MobileServices.Resume(profile);
#endif
                    BuildGuildSettings(true);
                });
        }

        Text SettingsLabel(Transform parent,string name,string copy,float x,float y,float w,float h,
            int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=UiKit.Label(name,parent,font,size,color,align);
            Anchor(label.rectTransform,Middle,new Vector2(x,y),new Vector2(w,h));
            label.alignByGeometry=true;
            label.text=copy;
            return label;
        }

        Button SettingAction(RectTransform group,string name,float x,float y,float w,float h,string caption,Print finish,UnityAction action)
        {
            var hit=UiKit.Panel(name,group,Color.clear,0);
            Anchor(hit.rectTransform,Middle,new Vector2(x,y),new Vector2(w,h));
            var face=GuildTheme.Inlay(hit.transform,finish);
            bool toggle=finish==Print.SwitchOn || finish==Print.SwitchOff;
            float offset=toggle?(finish==Print.SwitchOn?-21:21):0;
            var label=SettingsLabel(hit.transform,"Caption",caption,offset,0,toggle?82:w-24,h,finish==Print.Dismiss?32:PaperBodySize,
                finish==Print.Choice?GuildPostcardGraphic.WalnutInk:GuildPostcardGraphic.IvoryType);
            if(finish==Print.Dismiss)GuildTheme.CloseLettering(label);
            var button=Click(hit,action);
            button.targetGraphic=face;
            return button;
        }


        void AddVolumeRow(RectTransform group,SoundChannel channel,string ko,string en,float y)
        {
            var row=UiKit.Rect(channel+"Row",group);
            Anchor(row,Middle,new Vector2(0,y),new Vector2(SettingsBodyWidth,64));
            var glyph=Picture("Icon",row,"Settings/"+channel);
            Anchor(glyph.rectTransform,Middle,new Vector2(-SettingsBodyWidth*.5f+24,0),new Vector2(48,43));
            glyph.preserveAspect=true;
            SettingsLabel(row,"Name",GuildSettings.Copy(ko,en),-145,0,112,50,PaperBodySize,GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft);
            var percent=SettingsLabel(row,"Percentage","",SettingsBodyWidth*.5f-36,0,72,46,PaperBodySize,GuildPostcardGraphic.Tide,TextAnchor.MiddleRight);
            var hit=UiKit.Rect(channel+"Slider",row).gameObject.AddComponent<Image>();
            hit.color=Color.clear;
            UiKit.Place(hit.rectTransform,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(165,-32),new Vector2(-79,32));
            var slider=hit.gameObject.AddComponent<SettingsVolumeSlider>();
            slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;
            const float radius=19;
            // The centre of the jewel and the end of the fill share the same travel span.
            var rim=UiKit.Panel("Channel",hit.transform,new Color32(147,83,33,255),11);
            UiKit.Place(rim.rectTransform,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(radius-8,-10),new Vector2(8-radius,10));
            var track=UiKit.Panel("Track",rim.transform,new Color32(225,179,105,255),9);
            UiKit.Fill(track.rectTransform,2);
            var travel=UiKit.Rect("HandleArea",hit.transform);
            UiKit.Place(travel,Vector2.zero,Vector2.one,new Vector2(radius,0),new Vector2(-radius,0));
            var run=UiKit.Rect("FillArea",travel);
            UiKit.Place(run,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(0,-8),new Vector2(0,8));
            var fill=UiKit.Panel("Fill",run,new Color32(20,134,128,255),8);
            UiKit.Fill(fill.rectTransform);
            fill.rectTransform.offsetMin=Vector2.left*6;
            var sheen=UiKit.Panel("Shine",fill.transform,new Color32(141,242,201,165),2);
            UiKit.Place(sheen.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(5,-6),new Vector2(0,-2));
            slider.fillRect=fill.rectTransform;
            var handle=GuildPostcardGraphic.Make("BrassHandle",travel,Print.BrassKnob);
            handle.rectTransform.offsetMin=new Vector2(-radius,32-radius);
            handle.rectTransform.offsetMax=new Vector2(radius,radius-32);
            slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            slider.transition=Selectable.Transition.None;
            int value=GuildSettings.Percent(channel);
            slider.SetValueWithoutNotify(value);percent.text=value+"%";
            slider.onValueChanged.AddListener(v => {
                int level=Mathf.RoundToInt(v);
                GuildSettings.SetPercent(channel,level);percent.text=level+"%";
                if(channel==SoundChannel.Effects && settingsSample.isPlaying) settingsSample.Stop();
            });
            slider.Finished=() => {
                GuildMotion.Pulse(glyph.rectTransform,.14f);
                PlayerPrefs.Save();
                if(channel==SoundChannel.Effects)
                {
                    settingsSample.Stop();
                    settingsSample.volume=GuildSettings.Gain(channel);
                    settingsSample.clip=GameContent.Load<AudioClip>("TabTransitions/PaperSweep");
                    if(settingsSample.clip && settingsSample.volume>0)settingsSample.Play();
                }
            };
        }

        void DocumentRow(RectTransform group,string name,string caption,string address,float y)
        {
            bool published=Uri.TryCreate(address,UriKind.Absolute,out var url) && url.Scheme==Uri.UriSchemeHttps && !string.IsNullOrEmpty(url.Host);
            UnityAction open=null;
            if(published)open=()=>Application.OpenURL(url.AbsoluteUri);
            InformationRow(group,name,caption,published?"›":GuildSettings.Copy("게시 준비 중","Coming soon"),
                y,144,open,published?30:PaperDetailSize);
        }

        void InformationRow(RectTransform group,string name,string caption,string status,float y,float statusWidth,
            UnityAction open,int statusSize=PaperDetailSize)
        {
            bool published=open!=null;
            var face=UiKit.Panel(name,group,published?Color.white:Color.clear,8);
            var plate=face.rectTransform;
            Anchor(plate,Middle,new Vector2(0,y),new Vector2(SettingsBodyWidth,64));
            const float gap=16;
            float nameWidth=SettingsBodyWidth-gap-statusWidth;
            SettingsLabel(plate,"Name",caption,(nameWidth-SettingsBodyWidth)*.5f,0,nameWidth,48,PaperBodySize,
                GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft);
            SettingsLabel(plate,"Status",status,(SettingsBodyWidth-statusWidth)*.5f,0,statusWidth,48,
                statusSize,published?GuildPostcardGraphic.Tide:new Color32(132,80,40,255),TextAnchor.MiddleRight);
            var button=plate.gameObject.AddComponent<Button>();
            GuildPress.Bind(button);
            button.targetGraphic=face;face.raycastTarget=published;button.interactable=published;
            var colors=button.colors;
            colors.normalColor=colors.disabledColor=Color.clear;
            colors.highlightedColor=colors.selectedColor=new Color32(50,102,82,28);
            colors.pressedColor=new Color32(50,102,82,50);
            face.canvasRenderer.SetColor(Color.clear);
            button.colors=colors;
            if(published)button.onClick.AddListener(open);
        }

        void CloseGuildSettings()
        {
            settingsSample.Stop();
            PlayerPrefs.Save();
            settingsPage=null;
            DismissPlaza();
            if(EventSystem.current && settingsOpener) EventSystem.current.SetSelectedGameObject(settingsOpener);
        }

        void OnApplicationPause(bool paused)
        {
            if(paused && settingsPage) PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!paused && profile!=null && !leaving)
            {
                MobileServices.Resume(profile);
                alertMessage="";
                if(showingMobileSettings && settingsPage)RefreshMobileSettings();
            }
#endif
        }
    }
}
