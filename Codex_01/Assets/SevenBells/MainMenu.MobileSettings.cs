#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.EventSystems;
using Print = SevenBells.GuildPostcardGraphic.Print;
using static SevenBells.GuildSettings;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        bool showingMobileSettings,confirmAccountDeletion;
        string accountState,alertMessage;
        int newsState;
        float nextMobileCheck;
        PermissionCallbacks notificationRequest;

        void OpenMobileSettings()
        {
            showingMobileSettings=true;
            confirmAccountDeletion=false;
            alertMessage="";
            RefreshMobileSettings();
        }

        void TickMobileSettings()
        {
            if(!showingMobileSettings || !settingsPage || !overlay || !MobileServices.Remote ||
               Time.unscaledTime<nextMobileCheck)return;
            nextMobileCheck=Time.unscaledTime+.75f;
            if(newsState!=MobileServices.NewsState() || accountState!=MobileServices.AccountState())
                RefreshMobileSettings();
        }

        void RefreshMobileSettings()
        {
            if(!showingMobileSettings || !settingsPage || !overlay)return;
            settingsPage.gameObject.SetActive(false);
            Destroy(settingsPage.gameObject);
            bool online=MobileServices.Remote;
            newsState=MobileServices.NewsState();
            accountState=MobileServices.AccountState();
            float height=online?1012:728, top=height*.5f;
            settingsPage=GuildPostcardGraphic.Make("MobilePreferences",overlay,Print.SettingsPaper).rectTransform;
            Anchor(settingsPage,Middle,Vector2.zero,new Vector2(SettingsFrameWidth,height));
            SettingsLabel(settingsPage,"Title",online?Copy("계정 및 알림","Account & alerts"):Copy("마을 알림","Town alerts"),
                0,top-76,SettingsBodyWidth,58,37,GuildPostcardGraphic.IvoryType);
            float y=top-158;
            void Toggle(string name,string label,int bit,bool enabled)
            {
                SettingsLabel(settingsPage,name+"Title",label,-86,y,352,58,PaperBodySize,
                    GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleLeft);
                var toggle=SettingAction(settingsPage,name,184,y,156,62,enabled?Copy("켜짐","On"):Copy("꺼짐","Off"),
                    enabled?Print.SwitchOn:Print.SwitchOff,()=>ToggleAlert(bit,!enabled));
                var knob=GuildPostcardGraphic.Make("Knob",toggle.transform,Print.BrassKnob);
                Anchor(knob.rectTransform,Middle,new Vector2(enabled?47:-47,0),Vector2.one*46);
                y-=82;
            }
            Toggle("ConstructionAlert",Copy("건설 · 증축 완료","Construction complete"),1,(MobileServices.Mask&1)!=0);
            Toggle("MillAlert",Copy("물레방앗간 창고 가득 참","Watermill full"),2,(MobileServices.Mask&2)!=0);
            Toggle("DeliveryAlert",Copy("배달 도착","Delivery ready"),4,(MobileServices.Mask&4)!=0);
            bool wantsNews=newsState is 1 or 2 or 4;
            if(online)Toggle("NewsAlert",Copy("서비스 공지","Service notices"),8,wantsNews);
            string message=alertMessage;
            if(string.IsNullOrEmpty(message))
            {
                if((MobileServices.Mask!=0 && !MobileServices.Allowed(false)) || (wantsNews && !MobileServices.Allowed(true)))
                    message=Copy("기기 설정에서 알림을 허용해 주세요.","Allow notifications in device settings.");
                else message=newsState switch
                {
                    2=>Copy("공지 알림을 연결하고 있어요.","Subscribing to notices…"),
                    3 or 5=>Copy("공지 수신을 껐어요. 서버에 반영 중입니다.","Muted. Waiting for the server."),
                    4=>Copy("공지 연결 실패. 다시 열 때 재시도합니다.","Notices unavailable. Retrying on resume."),
                    _=>Copy("절전 모드에서는 알림이 늦어질 수 있어요.","Battery saver may delay alerts.")
                };
            }
            SettingsLabel(settingsPage,"NotificationStatus",message,0,y+10,SettingsBodyWidth,52,PaperDetailSize,GuildPostcardGraphic.Tide);
            SettingAction(settingsPage,"AndroidNotifications",0,y-53,SettingsBodyWidth,64,
                Copy("기기 알림 설정","Device notification settings"),Print.Choice,MobileServices.Settings);
            y-=143;
            if(online)
            {
                bool signed=accountState is "signed" or "deleteFailed",working=accountState=="busy";
                if(!signed)confirmAccountDeletion=false;
                SectionTitle(settingsPage,"AccountTitle",Copy("Google 계정","Google account"),y);
                string info=accountState switch
                {
                    "failed"=>Copy("인증 실패 · 계정과 연결 상태를 확인하세요.","Sign-in failed. Check your connection."),
                    "cancelled"=>Copy("인증을 취소했어요.","Sign-in canceled."),
                    "deleted"=>Copy("게임 계정을 삭제했어요. 기기 기록은 유지돼요.","Account deleted. Local save kept."),
                    "busy"=>Copy("계정을 확인하고 있어요.","Checking your account…"),
                    _ when confirmAccountDeletion=>Copy("계정을 삭제할까요? 기기 기록은 유지돼요.","Delete game account? Local save stays."),
                    "deleteFailed"=>Copy("삭제 실패 · 같은 계정으로 인증해 주세요.","Deletion failed. Use the same account."),
                    "signed"=>Copy("로그인됨 · 진행도는 이 기기에만 저장돼요.","Signed in · Save is on this device only."),
                    _=>Copy("로그인해도 진행도는 이 기기에만 저장돼요.","Sign-in does not back up your local save.")
                };
                SettingsLabel(settingsPage,"AccountStatus",info,0,y-56,SettingsBodyWidth,50,PaperDetailSize,GuildPostcardGraphic.WalnutInk);
                if(signed)
                {
                    SettingAction(settingsPage,"CancelOrLogout",-135,y-130,254,70,
                        confirmAccountDeletion?Copy("취소","Cancel"):Copy("로그아웃","Sign out"),Print.Choice,()=>{
                            if(!confirmAccountDeletion)MobileServices.Account("signOut");
                            confirmAccountDeletion=false;RefreshMobileSettings();
                        });
                    SettingAction(settingsPage,"DeleteGameAccount",135,y-130,254,70,
                        confirmAccountDeletion?Copy("삭제 확인","Confirm"):Copy("계정 삭제","Delete"),Print.Dismiss,()=>{
                            if(confirmAccountDeletion)MobileServices.Account("deleteAccount");
                            confirmAccountDeletion=!confirmAccountDeletion;RefreshMobileSettings();
                        });
                }
                else if(!working)
                    MobileServices.SignInButton(settingsPage,new Vector2(0,y-130),
                        ()=>{MobileServices.Account("signIn");RefreshMobileSettings();});
                y-=209;
            }
            SettingsLabel(settingsPage,"DeviceSave",Copy("이 기기의 기록","Device save")+"  ·  "+GuestSession.ShortId,
                0,y,SettingsBodyWidth,44,PaperDetailSize,GuildPostcardGraphic.WalnutInk);
            var back=SettingAction(settingsPage,"BackToSettings",0,-top+82,SettingsBodyWidth,84,
                Copy("돌아가기","Back"),Print.ChoiceActive,()=>BuildGuildSettings(false));
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(back.gameObject);
        }

        void ToggleAlert(int bit,bool enable)
        {
            if(notificationRequest!=null)return;
            alertMessage="";
            if(enable && MobileServices.NeedsPermission && !Permission.HasUserAuthorizedPermission(MobileServices.PermissionName))
            {
                notificationRequest=new PermissionCallbacks();
                notificationRequest.PermissionGranted+=_=>{
                    notificationRequest=null;
                    if(this && settingsPage && showingMobileSettings)ApplyAlert(bit,true);
                };
                notificationRequest.PermissionDenied+=_=>{
                    notificationRequest=null;
                    if(!this)return;
                    alertMessage=Copy("기기 알림 설정에서 권한을 허용해 주세요.","Allow notifications in device settings.");
                    RefreshMobileSettings();
                };
                Permission.RequestUserPermission(MobileServices.PermissionName,notificationRequest);
                return;
            }
            ApplyAlert(bit,enable);
        }

        void ApplyAlert(int bit,bool enable)
        {
            if(enable && !MobileServices.Allowed(bit==8))
                alertMessage=Copy("기기 설정에서 알림을 허용해 주세요.","Allow notifications in device settings.");
            else if(bit==8)MobileServices.News(enable);
            else MobileServices.UpdatePlan(profile,enable?MobileServices.Mask|bit:MobileServices.Mask&~bit);
            RefreshMobileSettings();
        }
    }
}
#endif
