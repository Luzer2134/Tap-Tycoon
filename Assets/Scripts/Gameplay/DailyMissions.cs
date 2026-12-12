using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;

public enum MissionType
{
    Clicks,         
    CoinsEarned,      
    UpgradesBought,  
    WatchAds,          
    PlayMinutes,      
    ClaimDailyReward, 
    SpendCoins,        
    AutoUpgrades,    
    BuySkins,          
    CompleteMissions   
}

[Serializable]
public class MissionData
{
    public MissionType type = MissionType.Clicks;

    [Tooltip("Цель. Для CoinsEarned и SpendCoins это «сколько кликов приблизительно» (умножается на силу клика)")]
    public long target = 100;

    [Tooltip("Награда в монетах. При включённом масштабировании умножается на силу клика на начало дня")]
    public long reward = 200;
}

public class DailyMissions : MonoBehaviour
{
    public static DailyMissions Instance;

    [Header("UI")]
    public GameObject missionsPanel;
    public Button openButton;
    public Button closeButton;

    [Header("Карточки миссий (в том же порядке, что и список ниже)")]
    public MissionItemUI[] items;

    [Header("Миссии дня")]
    public MissionData[] missions = DefaultMissions();

    [Header("Масштабирование")]
    [Tooltip("Награды (и цель «заработай монет») растут вместе с силой клика, зафиксированной в начале дня")]
    public bool scaleWithPower = true;

    private float secondTimer = 0f;
    private float refreshTimer = 0f;

    private static MissionData[] DefaultMissions()
    {
        return new[]
        {
            new MissionData { type = MissionType.Clicks,         target = 200, reward = 250 },
            new MissionData { type = MissionType.UpgradesBought, target = 5,   reward = 500 },
            new MissionData { type = MissionType.AutoUpgrades,   target = 2,   reward = 700 },
            new MissionData { type = MissionType.PlayMinutes,    target = 10,  reward = 600 },
            new MissionData { type = MissionType.SpendCoins,     target = 500, reward = 800 },
            new MissionData { type = MissionType.WatchAds,       target = 5,   reward = 1200 },
            new MissionData { type = MissionType.WatchAds,       target = 20,  reward = 6000 },
        };
    }

    [ContextMenu("Заполнить миссии по умолчанию")]
    private void ResetMissionsToDefaults()
    {
        missions = DefaultMissions();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("ТЕСТ: наступил новый день")]
    private void TestNewDay()
    {
        if (!YG2.isSDKEnabled) return;

        YG2.saves.missionDay = GameStats.Today() - 1;
        GameStats.MarkDirty();
        GameStats.EnsureToday();
        EnsureSnapshot();
        RefreshUI();
    }
#endif

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadFromSave;
        Loc.Changed += RefreshUI;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadFromSave;
        Loc.Changed -= RefreshUI;
    }

    private void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenPanel);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

        if (items != null)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == null) continue;

                int index = i;
                if (item.claimButton != null)
                    item.claimButton.onClick.AddListener(() => Claim(index, false));

                if (item.adClaimButton != null)
                    item.adClaimButton.onClick.AddListener(
                        () => AdService.ShowRewarded("mission_x2", () => Claim(index, true)));
            }
        }

        if (missionsPanel != null) missionsPanel.SetActive(false);

        if (YG2.isSDKEnabled) LoadFromSave();
    }

    private void Update()
    {
        if (!YG2.isSDKEnabled) return;


        if (!YG2.nowAdsShow)
        {
            secondTimer = Mathf.Min(secondTimer + Time.unscaledDeltaTime, 2f);
            while (secondTimer >= 1f)
            {
                secondTimer -= 1f;
                GameStats.AddPlaySecond();
            }
        }

        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.5f)
        {
            refreshTimer = 0f;
            EnsureSnapshot();
            if (missionsPanel != null && missionsPanel.activeSelf) RefreshUI();
        }
    }

    private void LoadFromSave()
    {
        EnsureSnapshot();
        RefreshUI();
    }

    private void EnsureSnapshot()
    {
        if (!YG2.isSDKEnabled) return;

        GameStats.EnsureToday();
        var d = YG2.saves;

        if (d.dailyPower <= 0 && ClickerGame.Instance != null && ClickerGame.Instance.IsLoaded)
        {
            d.dailyPower = Math.Max(1L, ClickerGame.Instance.CoinsPerClick);
            GameStats.MarkDirty();
        }
    }


    private long Power => scaleWithPower ? Math.Max(1L, YG2.saves.dailyPower) : 1L;

    private long GetTarget(int i)
    {
        var m = missions[i];
        if (m.type == MissionType.CoinsEarned || m.type == MissionType.SpendCoins)
            return Math.Max(1L, m.target * Power);
        return Math.Max(1L, m.target);
    }

    private long GetReward(int i)
    {
        return Math.Max(1L, missions[i].reward * Power);
    }

    private long GetProgress(int i)
    {
        var d = YG2.saves;
        switch (missions[i].type)
        {
            case MissionType.Clicks: return d.dailyClicks;
            case MissionType.CoinsEarned: return d.dailyCoins;
            case MissionType.UpgradesBought: return d.dailyUpgrades;
            case MissionType.WatchAds: return d.dailyAds;
            case MissionType.PlayMinutes: return d.dailySeconds / 60;
            case MissionType.ClaimDailyReward: return d.dailyRewardClaims;
            case MissionType.SpendCoins: return d.dailySpent;
            case MissionType.AutoUpgrades: return d.dailyAutoUpgrades;
            case MissionType.BuySkins: return d.dailySkins;
            case MissionType.CompleteMissions: return CountBits(d.missionClaimedMask);
        }
        return 0;
    }

    private static int CountBits(int mask)
    {
        int count = 0;
        while (mask != 0) { count += mask & 1; mask >>= 1; }
        return count;
    }

    private bool IsClaimed(int i)
    {
        return (YG2.saves.missionClaimedMask & (1 << i)) != 0;
    }

    private string Title(int i, long target)
    {
        string t = NumFormat.Short(target);
        switch (missions[i].type)
        {
            case MissionType.Clicks: return Loc.F("m_clicks", t);
            case MissionType.CoinsEarned: return Loc.F("m_coins", t);
            case MissionType.UpgradesBought: return Loc.F("m_upgrades", t);
            case MissionType.WatchAds: return Loc.F("m_ads", t);
            case MissionType.PlayMinutes: return Loc.F("m_minutes", t);
            case MissionType.ClaimDailyReward: return Loc.T("m_daily");
            case MissionType.SpendCoins: return Loc.F("m_spend", t);
            case MissionType.AutoUpgrades: return Loc.F("m_auto", t);
            case MissionType.BuySkins: return Loc.F("m_skins", t);
            case MissionType.CompleteMissions: return Loc.F("m_missions", t);
        }
        return "";
    }


    private void RefreshUI()
    {
        if (!YG2.isSDKEnabled || items == null || missions == null) return;

        GameStats.EnsureToday();

        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            if (item == null) continue;

            bool exists = i < missions.Length;
            if (item.gameObject.activeSelf != exists) item.gameObject.SetActive(exists);
            if (!exists) continue;

            long target = GetTarget(i);
            long progress = Math.Min(GetProgress(i), target);
            bool claimed = IsClaimed(i);
            bool canClaim = !claimed && progress >= target;

            if (item.titleText != null) item.titleText.text = Title(i, target);
            if (item.progressText != null) item.progressText.text = NumFormat.Short(progress) + " / " + NumFormat.Short(target);
            if (item.rewardText != null) item.rewardText.text = "+" + NumFormat.Short(GetReward(i));
            if (item.progressFill != null) item.progressFill.fillAmount = target > 0 ? (float)progress / target : 0f;

            if (item.claimButton != null) item.claimButton.interactable = canClaim;
            if (item.claimText != null) item.claimText.text = Loc.T(claimed ? "m_claimed" : "claim");
            if (item.adClaimButton != null)
            {
                item.adClaimButton.interactable = canClaim;

                var adLabel = item.adClaimButton.GetComponentInChildren<TextMeshProUGUI>();
                string adText = Loc.T("claim_x2");
                if (adLabel != null && adLabel.text != adText) adLabel.text = adText;
            }
            if (item.claimedMark != null) item.claimedMark.SetActive(claimed);
        }
    }

    private void Claim(int index, bool doubled)
    {
        if (!YG2.isSDKEnabled || missions == null || index < 0 || index >= missions.Length || index > 30) return;

        EnsureSnapshot();

        if (IsClaimed(index) || GetProgress(index) < GetTarget(index)) return;

        YG2.saves.missionClaimedMask |= 1 << index;

        long reward = GetReward(index);
        if (doubled) reward *= 2;

        GameStats.MarkDirty();

        if (ClickerGame.Instance != null)
            ClickerGame.Instance.AddCoins(reward);

        RefreshUI();
    }

    public void OnGameplayUpdate() { RefreshUI(); }

    public void OpenPanel()
    {
        EnsureSnapshot();
        RefreshUI();
        if (missionsPanel != null) missionsPanel.SetActive(true);
    }

    public void ClosePanel()
    {
        if (missionsPanel != null) missionsPanel.SetActive(false);

        AdService.ShowInterstitial();
    }
}