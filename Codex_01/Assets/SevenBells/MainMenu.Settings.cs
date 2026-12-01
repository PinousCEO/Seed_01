using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        [Header("Published documents (HTTPS)")]
        [SerializeField] string privacyPolicyUrl;
        [SerializeField] string termsOfServiceUrl;
        AudioSource guildMusic, settingsSample;
        RectTransform settingsPage;
        GameObject settingsOpener;

        static readonly Vector2 Middle = new Vector2(.5f,.5f);
        static readonly Color SettingsPaper = new Color32(255,234,192,255);
        static readonly Color Patina = new Color32(27,99,91,255);
        static readonly Color Bronze = new Color32(177,132,70,255);

        void StartGuildAudio()
        {
            guildMusic = GuildSettings.Source(gameObject);
            guildMusic.clip = GuildSettings.Clip("GuildTheme");
            guildMusic.loop = true;
            guildMusic.volume = GuildSettings.Gain(SoundChannel.Music);
            if (guildMusic.clip) guildMusic.Play();
            settingsSample = GuildSettings.Source(gameObject);
        }

        void ShowPlazaSettings()
        {
            if (overlay || leaving) return;
            settingsOpener = pages.Find("SettingsButton")?.gameObject;
            var shade = UiKit.Rect("SettingsOverlay",root).gameObject.AddComponent<Image>();
            shade.color = new Color32(14,31,33,142);
            overlay = shade.rectTransform;
            UiKit.Fill(overlay);
            shade.raycastTarget = true;
            menuContent.interactable = menuContent.blocksRaycasts = false;
            BuildGuildSettings(false);
        }

        void BuildGuildSettings(bool focusLanguage)
        {
            if (settingsPage)
            {
                settingsPage.gameObject.SetActive(false);
                Destroy(settingsPage.gameObject);
            }
            settingsPage = Picture("GuildSettings",overlay,"Settings/GuildFrame").rectTransform;
            Anchor(settingsPage,Middle,Vector2.zero,new Vector2(616,770));
            SettingsLabel(settingsPage,"Title",GuildSettings.Copy("설정","Settings"),0,285,450,56,39,Cream);
            var audioPanel = SettingPlate("AudioControls",settingsPage,0,127,524,169,SettingsPaper,Bronze,18);
            AddVolumeRow(audioPanel,SoundChannel.Music,"배경음악","Music",36);
            AddVolumeRow(audioPanel,SoundChannel.Effects,"효과음","Effects",-36);
            SectionTitle("LanguageHeading",GuildSettings.Copy("설정창 언어","Settings language"),-21);
            var korean = LanguageButton(false,-121);
            var english = LanguageButton(true,121);
            SectionTitle("DocumentsHeading",GuildSettings.Copy("안내","Information"),-150);
            DocumentRow("PrivacyPolicy",GuildSettings.Copy("개인정보 처리방침","Privacy policy"),privacyPolicyUrl,-201);
            DocumentRow("TermsOfService",GuildSettings.Copy("이용약관","Terms of service"),termsOfServiceUrl,-262);
            var close = SettingAction("CloseButton",0,-333,185,53,GuildSettings.Copy("닫기","Close"),true,CloseGuildSettings);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(focusLanguage ? (GuildSettings.English ? english : korean).gameObject : close.gameObject);
        }

        void SectionTitle(string name,string caption,float y)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var line=UiKit.Panel(side<0?"LeftRule":"RightRule",settingsPage,Bronze,1);
                Anchor(line.rectTransform,Middle,new Vector2(side*177,y),new Vector2(125,2));
            }
            SettingsLabel(settingsPage,name,caption,0,y,220,42,25,ParchmentInk);
        }

        Button LanguageButton(bool english,float x)
        {
            return SettingAction(english?"EnglishButton":"KoreanButton",x,-82,223,60,
                english?"English":"한국어",english==GuildSettings.English,() => {
                    if (GuildSettings.English==english) return;
                    GuildSettings.SetEnglish(english);
                    BuildGuildSettings(true);
                });
        }

        static RectTransform SettingPlate(string name,Transform parent,float x,float y,float w,float h,
            Color surface,Color trim,int radius)
        {
            var rim=UiKit.Panel(name,parent,trim,radius).rectTransform;
            Anchor(rim,Middle,new Vector2(x,y),new Vector2(w,h));
            var inside=UiKit.Panel("Surface",rim,surface,radius-2);
            UiKit.Fill(inside.rectTransform,2);
            return rim;
        }

        Text SettingsLabel(Transform parent,string name,string copy,float x,float y,float w,float h,
            int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label=UiKit.Label(name,parent,font,size,color,align);
            Anchor(label.rectTransform,Middle,new Vector2(x,y),new Vector2(w,h));
            label.text=copy;
            FitLine(label,w,h,Mathf.Max(14,size-4));
            return label;
        }

        Button SettingAction(string name,float x,float y,float w,float h,string caption,bool accent,UnityAction action)
        {
            var plate=SettingPlate(name,settingsPage,x,y,w,h,accent?Patina:SettingsPaper,Bronze,22);
            var hit=plate.Find("Surface").GetComponent<Image>();
            SettingsLabel(plate,"Caption",caption,0,0,w-14,h,25,accent?Cream:ParchmentInk);
            var button=plate.gameObject.AddComponent<Button>();
            hit.raycastTarget=true;button.targetGraphic=hit;button.onClick.AddListener(action);
            return button;
        }

        void AddVolumeRow(RectTransform group,SoundChannel channel,string ko,string en,float y)
        {
            var row=UiKit.Rect(channel+"Row",group);
            Anchor(row,Middle,new Vector2(0,y),new Vector2(504,64));
            var glyph=Picture("Icon",row,"Settings/"+channel);
            Anchor(glyph.rectTransform,Middle,new Vector2(-222,0),new Vector2(49,43));
            SettingsLabel(row,"Name",GuildSettings.Copy(ko,en),-140,0,102,50,23,ParchmentInk,TextAnchor.MiddleLeft);
            SettingPlate("ValueWell",row,211,0,77,42,new Color32(248,222,175,255),new Color32(216,183,129,255),13);
            var percent=SettingsLabel(row,"Percentage","",212,0,72,46,23,TealInk);
            var hit=UiKit.Rect(channel+"Slider",row).gameObject.AddComponent<Image>();
            hit.color=Color.clear;
            Anchor(hit.rectTransform,Middle,new Vector2(41,0),new Vector2(248,62));
            var slider=hit.gameObject.AddComponent<SettingsVolumeSlider>();
            slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;
            var track=UiKit.Panel("Track",hit.transform,new Color32(177,150,110,255),7);
            UiKit.Place(track.rectTransform,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(12,-7),new Vector2(-12,7));
            var fill=UiKit.Panel("Fill",track.transform,Patina,6);
            UiKit.Fill(fill.rectTransform);
            slider.fillRect=fill.rectTransform;
            var travel=UiKit.Rect("HandleArea",hit.transform);
            UiKit.Place(travel,Vector2.zero,Vector2.one,new Vector2(12,0),new Vector2(-12,0));
            var handle=UiKit.Panel("BrassHandle",travel,Bronze,13);
            handle.rectTransform.sizeDelta=new Vector2(27,0);
            handle.rectTransform.offsetMin=new Vector2(-13.5f,16);
            handle.rectTransform.offsetMax=new Vector2(13.5f,-16);
            var highlight=UiKit.Panel("Highlight",handle.transform,new Color32(255,213,128,255),10);
            UiKit.Fill(highlight.rectTransform,3);
            slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
            int value=GuildSettings.Percent(channel);
            slider.SetValueWithoutNotify(value);percent.text=value+"%";
            slider.onValueChanged.AddListener(v => {
                int level=Mathf.RoundToInt(v);
                GuildSettings.SetPercent(channel,level);percent.text=level+"%";
                if(channel==SoundChannel.Music) guildMusic.volume=GuildSettings.Gain(channel);
                else if(settingsSample.isPlaying) settingsSample.Stop();
            });
            slider.Finished=() => {
                PlayerPrefs.Save();
                if(channel==SoundChannel.Effects)
                {
                    settingsSample.Stop();
                    settingsSample.volume=GuildSettings.Gain(channel);
                    settingsSample.clip=Resources.Load<AudioClip>("TabTransitions/PaperSweep");
                    if(settingsSample.clip && settingsSample.volume>0)settingsSample.Play();
                }
            };
        }

        void DocumentRow(string name,string caption,string address,float y)
        {
            bool published=Uri.TryCreate(address,UriKind.Absolute,out var url) && url.Scheme==Uri.UriSchemeHttps && !string.IsNullOrEmpty(url.Host);
            var plate=SettingPlate(name,settingsPage,0,y,524,55,SettingsPaper,Bronze,12);
            SettingsLabel(plate,"Name",caption,-63,0,332,47,23,published?ParchmentInk:new Color32(97,84,62,255),TextAnchor.MiddleLeft);
            SettingsLabel(plate,"Status",published?"›":GuildSettings.Copy("게시 준비 중","Coming soon"),177,0,130,44,
                published?30:18,published?TealInk:new Color32(105,85,58,255),TextAnchor.MiddleRight);
            var button=plate.gameObject.AddComponent<Button>();
            var face=plate.Find("Surface").GetComponent<Image>();
            button.targetGraphic=face;face.raycastTarget=published;button.interactable=published;
            var colors=button.colors;colors.disabledColor=Color.white;button.colors=colors;
            if(published)button.onClick.AddListener(()=>Application.OpenURL(url.AbsoluteUri));
        }

        void CloseGuildSettings()
        {
            settingsSample.Stop();
            PlayerPrefs.Save();
            settingsPage=null;
            ClosePlazaDialog();
            if(EventSystem.current && settingsOpener) EventSystem.current.SetSelectedGameObject(settingsOpener);
        }

        void OnApplicationPause(bool paused)
        {
            if(paused && settingsPage) PlayerPrefs.Save();
        }
    }
}
