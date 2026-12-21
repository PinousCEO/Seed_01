#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace SevenBells
{
    // No cloud state is written into the single local expedition save.
    internal static class MobileServices
    {
        const string Java="com.pinous.sevenbells.mobile.";
        public const string PermissionName="android.permission.POST_NOTIFICATIONS";
        internal static int Mask { get; private set; }
        internal static bool Remote { get; private set; }
        internal static bool Available { get; private set; }
        internal static bool NeedsPermission { get; private set; }
        static string scheduled;

        [Serializable] sealed class Schedule { public TownReminders.Reminder[] rows; }

        // Unity owns this reference and updates it after activity recreation.
        static AndroidJavaObject Activity=>UnityEngine.Android.AndroidApplication.currentActivity;

        internal static UnityEngine.UI.Button SignInButton(RectTransform parent,Vector2 at,UnityEngine.Events.UnityAction clicked)
        {
            var image=UiKit.Rect("GoogleSignIn",parent).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture=Resources.Load<Texture2D>("UiArt/GoogleSignIn");
            image.rectTransform.sizeDelta=new Vector2(306,68);
            image.rectTransform.anchoredPosition=at;
            var button=image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=image;
            button.transition=UnityEngine.UI.Selectable.Transition.None;
            button.onClick.AddListener(clicked);
            return button;
        }

        internal static void Resume(ExpeditionProfile profile)
        {
            try
            {
                using var town=new AndroidJavaClass(Java+"TownNotifications");
                var activity=Activity;
                using var build=new AndroidJavaClass("android.os.Build$VERSION");
                NeedsPermission=build.GetStatic<int>("SDK_INT")>=33;
                town.CallStatic("setup",activity,GuildSettings.English);
                Mask=town.CallStatic<int>("choices",activity);
                Remote=town.CallStatic<bool>("hasRemote");
                Available=true;
                scheduled=null;
                if(profile!=null)OnSaved(profile);
                if(Remote)
                {
                    using var fcm=new AndroidJavaClass(Java+"RemoteNotices");
                    fcm.CallStatic("reconcile",activity);
                }
            }
            catch(AndroidJavaException)
            {
                Available=false;
                Remote=false;
                Debug.LogWarning("Android services unavailable. Local play continues.");
            }
        }

        internal static void OnSaved(ExpeditionProfile profile)
        {
            if(!Available || Mask==0)return;
            try { UpdatePlan(profile,Mask); }
            catch(Exception) { Debug.LogWarning("Town reminder update deferred until next resume."); }
        }

        internal static void UpdatePlan(ExpeditionProfile profile,int mask)
        {
            var plan=TownReminders.Plan(profile,TownBook.ClockMs,GuildSettings.English);
            string json=JsonUtility.ToJson(new Schedule{rows=plan});
            if(mask==Mask && scheduled==json)return;
            using var town=new AndroidJavaClass(Java+"TownNotifications");
            var activity=Activity;
            town.CallStatic("replace",activity,mask,json);
            Mask=mask;
            scheduled=json;
        }

        internal static bool Allowed(bool remote)
        {
            using var town=new AndroidJavaClass(Java+"TownNotifications");
            var activity=Activity;
            return town.CallStatic<bool>("permitted",activity,remote);
        }

        internal static void Settings()
        {
            using var town=new AndroidJavaClass(Java+"TownNotifications");
            var activity=Activity;
            town.CallStatic("permissions",activity);
        }

        internal static int NewsState()
        {
            if(!Remote)return 0;
            using var fcm=new AndroidJavaClass(Java+"RemoteNotices");
            var activity=Activity;
            return fcm.CallStatic<int>("state",activity);
        }

        internal static void News(bool enabled)
        {
            using var fcm=new AndroidJavaClass(Java+"RemoteNotices");
            var activity=Activity;
            fcm.CallStatic("setEnabled",activity,enabled);
        }

        internal static string AccountState()
        {
            if(!Remote)return "";
            try
            {
                using var auth=new AndroidJavaClass(Java+"GoogleAccount");
                return auth.CallStatic<string>("state");
            }
            catch(AndroidJavaException) { return "failed"; }
        }

        internal static void Account(string command)
        {
            if(!Remote)return;
            using var auth=new AndroidJavaClass(Java+"GoogleAccount");
            var activity=Activity;
            auth.CallStatic(command,activity);
        }
    }
}
#endif
