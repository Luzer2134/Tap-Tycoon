using System;
using YG;


public static class AdService
{

    public static bool InterstitialsEnabled = false;

    public static void ShowInterstitial()
    {
        if (InterstitialsEnabled) YG2.InterstitialAdvShow();
    }

    public static void ShowRewarded(string id, Action onReward)
    {
        YG2.RewardedAdvShow(id, () =>
        {
            GameStats.AddAdWatched();
            if (onReward != null) onReward();
        });
    }
}