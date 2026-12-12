using System;
using UnityEngine;
using YG;


public static class GameStats
{
    public const float SaveInterval = 5f;

    public const float UrgentInterval = 1f;

    private static bool dirty;
    private static bool urgent;
    private static float lastSave = -999f;

    public static SavesYG Data => YG2.saves;

    public static long NowUnix() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public static int Today() => DayOf(NowUnix());
    public static int DayOf(long unixSeconds) => (int)((unixSeconds + LocalOffsetSeconds()) / 86400);

    private static long LocalOffsetSeconds()
    {
        double seconds = (DateTime.Now - DateTime.UtcNow).TotalSeconds;
        return (long)(Math.Round(seconds / 900.0) * 900.0); 
    }

    public static void MarkDirty() => dirty = true;

    public static void MarkUrgent()
    {
        dirty = true;
        urgent = true;
    }

    public static void Flush(bool force = false)
    {
        if (!dirty) return;

        float interval = urgent ? UrgentInterval : SaveInterval;
        if (!force && Time.unscaledTime - lastSave < interval) return;

        lastSave = Time.unscaledTime;
        dirty = false;
        urgent = false;
        Data.lastSeenUnix = NowUnix(); 
        YG2.SaveProgress();
    }

    public static void EnsureToday()
    {
        int today = Today();
        if (Data.missionDay == today) return;

        Data.missionDay = today;
        Data.dailyClicks = 0;
        Data.dailyCoins = 0;
        Data.dailyUpgrades = 0;
        Data.m1Claimed = false;
        Data.m2Claimed = false;
        Data.m3Claimed = false;
        Data.dailyAds = 0;
        Data.dailyRewardClaims = 0;
        Data.dailySeconds = 0;
        Data.dailySpent = 0;
        Data.dailyAutoUpgrades = 0;
        Data.dailySkins = 0;
        Data.missionClaimedMask = 0;
        Data.dailyPower = 0;
        MarkDirty();
    }

    public static void AddAdWatched() { EnsureToday(); Data.dailyAds++; Data.totalAds++; MarkDirty(); }

    public static void TrackVisit()
    {
        if (Data == null) return;

        int today = Today();
        int last = Data.lastVisitDay;
        if (last == today) return;

        Data.visitStreak = (last != 0 && today - last == 1) ? Data.visitStreak + 1 : 1;
        Data.lastVisitDay = today;
        MarkDirty();
    }
    public static void AddDailyRewardClaim() { EnsureToday(); Data.dailyRewardClaims++; MarkDirty(); }
    public static void AddPlaySecond() { EnsureToday(); Data.dailySeconds++; MarkDirty(); }
    public static void AddSpent(long amount) { if (amount <= 0) return; EnsureToday(); Data.dailySpent += amount; MarkDirty(); }
    public static void AddAutoUpgrade() { EnsureToday(); Data.dailyAutoUpgrades++; MarkDirty(); }
    public static void AddSkinBought() { EnsureToday(); Data.dailySkins++; MarkDirty(); }

    public static void AddClick(long power)
    {
        EnsureToday();
        Data.totalClicks++;
        Data.dailyClicks++;
        AddEarned(power);
    }

    public static void AddEarned(long amount)
    {
        EnsureToday();
        Data.totalCoinsEarned += amount;
        AddLifetime(amount);
        Data.dailyCoins += amount;
        MarkDirty();
    }

    public static void AddLifetime(long amount)
    {
        if (amount <= 0) return;
        Data.lifetimeCoins += amount;
        MarkDirty();
    }

    public static void AddUpgrade()
    {
        EnsureToday();
        Data.upgradesBought++;
        Data.dailyUpgrades++;
        MarkDirty();
    }

    public static void ResetAll()
    {
        var d = Data;
        d.coins = 0;
        d.walletCoins = 0;
        d.walletMigrated = true;
        d.lastSeenUnix = 0;
        d.clickLevel = 1;
        d.autoLevel = 0;
        d.totalClicks = 0;
        d.totalCoinsEarned = 0;
        d.upgradesBought = 0;
        d.playerLevel = 0;
        d.achievements.Clear();
        d.dailyLastClaim = 0;
        d.dailyStreak = 0;
        d.missionDay = 0;
        d.dailyClicks = 0;
        d.dailyCoins = 0;
        d.dailyUpgrades = 0;
        d.m1Claimed = false;
        d.m2Claimed = false;
        d.m3Claimed = false;
        d.boostX2End = 0;
        d.boostAutoEnd = 0;
        d.ownedSkins.Clear();
        d.equippedSkins.Clear();
        d.dailyAds = 0;
        d.dailyRewardClaims = 0;
        d.dailySeconds = 0;
        d.dailySpent = 0;
        d.dailyAutoUpgrades = 0;
        d.dailySkins = 0;
        d.totalAds = 0;
        d.visitStreak = 0;
        d.lastVisitDay = 0;
        d.missionClaimedMask = 0;
        d.dailyPower = 0;
        d.tutorialSeen = false; 
        MarkDirty();
    }
}