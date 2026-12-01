using System;
using UnityEngine;

namespace SevenBells
{
    // Every rewarded-video placement in the game. Rewarded video is the only ad format:
    // the player always chooses to watch, the reward is stated on the button, and declining
    // never blocks play.
    internal enum AdPlacement { Revive, FreeSummon, ShopSilver, ShopSeals, DoubleReward, DungeonEntry }

    // The ad network sits behind this. Plug an SDK in by assigning RewardedAds.Provider at startup.
    internal interface IRewardedAdProvider
    {
        bool IsReady(AdPlacement placement);
        // finished(true) only when the network confirms the reward was earned.
        void Show(AdPlacement placement, Action<bool> finished);
    }

    internal static class RewardedAds
    {
        const string DayKey = "SevenBells.Ads.Day", CountKey = "SevenBells.Ads.Count.", PassKey = "SevenBells.Ads.Pass";

        // Views allowed per local calendar day, by placement. Tune here.
        static readonly int[] DailyCaps = { 5, 3, 3, 2, 5, 2 };
        // Shop supplies granted per view.
        internal const int ShopSilverAmount = 60, ShopSealsAmount = 3;
        // Gate health restored by a revive, as a percentage of the maximum, plus a ward.
        internal const int ReviveHealthPercent = 50, ReviveWardPercent = 25;

        internal static IRewardedAdProvider Provider =
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            new SimulatedAds();
#else
            null;
#endif
        // Raised after a reward is delivered, for analytics.
        internal static event Action<AdPlacement> Rewarded;
        static bool showing;

        // An "ad-free pass" purchase would set this: rewards are then claimed without a video.
        internal static bool AdFree
        {
            get => PlayerPrefs.GetInt(PassKey, 0) != 0;
            set { PlayerPrefs.SetInt(PassKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        static int Today => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;
        static void RollDay()
        {
            if (PlayerPrefs.GetInt(DayKey, 0) == Today) return;
            PlayerPrefs.SetInt(DayKey, Today);
            foreach (AdPlacement placement in Enum.GetValues(typeof(AdPlacement))) PlayerPrefs.DeleteKey(CountKey + placement);
            PlayerPrefs.Save();
        }

        internal static int Cap(AdPlacement placement) => DailyCaps[(int)placement];
        internal static int Remaining(AdPlacement placement)
        {
            RollDay();
            return Mathf.Max(0, Cap(placement) - PlayerPrefs.GetInt(CountKey + placement, 0));
        }
        internal static bool Ready(AdPlacement placement) => AdFree || (Provider != null && Provider.IsReady(placement));
        internal static bool Available(AdPlacement placement) => !showing && Remaining(placement) > 0 && Ready(placement);

        // "오늘 2/3" for a button caption.
        internal static string TodayLabel(AdPlacement placement) => "오늘 " + Remaining(placement) + "/" + Cap(placement);
        internal static string Status(AdPlacement placement) =>
            Remaining(placement) == 0 ? "오늘 횟수를 모두 사용했습니다" : !Ready(placement) ? "광고 준비 중" : TodayLabel(placement);

        internal static void Show(AdPlacement placement, Action reward, Action notRewarded = null)
        {
            if (!Available(placement)) { notRewarded?.Invoke(); return; }
            void Grant()
            {
                PlayerPrefs.SetInt(CountKey + placement, PlayerPrefs.GetInt(CountKey + placement, 0) + 1);
                PlayerPrefs.Save();
                reward?.Invoke();
                Rewarded?.Invoke(placement);
            }
            if (AdFree) { Grant(); return; }
            showing = true;
            Provider.Show(placement, earned =>
            {
                showing = false;
                if (earned) Grant(); else notRewarded?.Invoke();
            });
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Stands in for the network in the editor and development builds: every view succeeds at once.
        sealed class SimulatedAds : IRewardedAdProvider
        {
            public bool IsReady(AdPlacement placement) => true;
            public void Show(AdPlacement placement, Action<bool> finished)
            {
                Debug.Log("[RewardedAds] simulated view: " + placement);
                finished(true);
            }
        }
#endif
    }

    public sealed partial class BellBattle
    {
        // The gate stands again after a rewarded revive.
        internal void Revive()
        {
            hp = Math.Max(1, ScaleHealth(RewardedAds.ReviveHealthPercent));
            shield = ScaleHealth(RewardedAds.ReviveWardPercent);
        }
    }
}
