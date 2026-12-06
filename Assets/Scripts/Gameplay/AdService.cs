using System;
using YG;


public static class AdService
{
    public static void ShowRewarded(string id, Action onReward)
    {
        YG2.RewardedAdvShow(id, () =>
        {
            GameStats.AddAdWatched();
            if (onReward != null) onReward();
        });
    }
}