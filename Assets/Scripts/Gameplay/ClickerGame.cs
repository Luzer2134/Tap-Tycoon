using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using YG;

public class ClickerGame : MonoBehaviour
{
    public static ClickerGame Instance;

    [Header("UI — основной")]
    public TextMeshProUGUI coinsText;
    public TextMeshProUGUI perClickText;
    public TextMeshProUGUI perSecondText;

    [Header("UI — Улучшение клика")]
    public TextMeshProUGUI clickLevelText;
    public TextMeshProUGUI clickUpgradeCostText;
    public Button clickUpgradeButton;

    [Header("UI — Автокликер")]
    public TextMeshProUGUI autoLevelText;
    public TextMeshProUGUI autoUpgradeCostText;
    public Button autoUpgradeButton;

    [Header("UI — Кнопки")]
    public Button tapButton;
    public Button resetButton;

    [Header("Настройки — Клик")]
    public int startClickCost = 100;
    public float clickCostGrowth = 1.15f;
    [Tooltip("Каждые N уровней сила клика умножается на Milestone Multiplier (0 — отключить)")]
    public int clickMilestoneEvery = 10;
    public float clickMilestoneMultiplier = 1.5f;

    [Header("Настройки — Автокликер")]
    public int startAutoCost = 500;
    public float autoCostGrowth = 1.12f;
    public int autoIncomePerLevel = 1;
    [Tooltip("Какая доля силы клика добавляется к доходу за каждый уровень автокликера (0.01 = 1%). Не ставьте много: автокликер перестанет отставать и стены не будет")]
    public float autoScaleWithClick = 0.01f;
    [Tooltip("Каждые N уровней автокликера доход умножается на Milestone Multiplier (0 — отключить)")]
    public int autoMilestoneEvery = 10;
    public float autoMilestoneMultiplier = 1.5f;

    [Header("Настройки — Доход в офлайне")]
    [Range(0f, 1f)] public float offlineEfficiency = 0.5f;   
    public float offlineMaxHours = 3f;                       
    public int offlineMinSeconds = 60;                      

    [Header("Настройки — Работа в фоне")]
    [Tooltip("Игру свернули или переключились на другое окно меньше чем на столько секунд: доход за это время начисляется сразу и полностью. Дольше — показывается окно «Пока вас не было»")]
    public int backgroundCatchUpSeconds = 120;

    private long coins = 0;
    private long coinsPerClick = 1;
    private long coinsPerSecond = 0;
    private int clickLevel = 1;
    private int autoLevel = 0;

    private float autoTimer = 0f;
    private double lastRealTime = -1.0;
    private bool loaded = false;
    private bool offlineChecked = false;

    public long CoinsPerSecond => coinsPerSecond;
    public long CoinsPerClick => coinsPerClick;
    public long Coins => coins;
    public bool IsLoaded => loaded;


    private int IncomeMultiplier => AdBoosts.Instance != null ? AdBoosts.Instance.Multiplier : 1;
    private long AdBonusPerSecond => AdBoosts.Instance != null ? AdBoosts.Instance.BonusPerSecond : 0;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

   
    private void OnEnable() { YG2.onGetSDKData += LoadFromSave; Loc.Changed += UpdateUI; }
    private void OnDisable() { YG2.onGetSDKData -= LoadFromSave; Loc.Changed -= UpdateUI; }

   
    private static void MakeFit(TextMeshProUGUI label)
    {
        if (label == null || label.enableAutoSizing) return;

        float size = label.fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Max(10f, size * 0.45f);
    }

    private void Start()
    {
        MakeFit(coinsText);
        MakeFit(perClickText);
        MakeFit(perSecondText);
        MakeFit(clickLevelText);
        MakeFit(clickUpgradeCostText);
        MakeFit(autoLevelText);
        MakeFit(autoUpgradeCostText);

        if (clickUpgradeButton != null) clickUpgradeButton.onClick.AddListener(OnUpgradeClick);
        if (autoUpgradeButton != null) autoUpgradeButton.onClick.AddListener(OnUpgradeAuto);
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(OnReset);
            if (!Debug.isDebugBuild) resetButton.gameObject.SetActive(false);
        }

        if (YG2.isSDKEnabled) LoadFromSave();
        UpdateUI();
    }

    private void Update()
    {
        if (!loaded) return;

        
        double nowReal = Time.realtimeSinceStartupAsDouble;
        float dt = lastRealTime < 0.0 ? 0f : (float)(nowReal - lastRealTime);
        lastRealTime = nowReal;

        if (YG2.nowAdsShow) dt = 0f;

      
        if (dt > backgroundCatchUpSeconds)
        {
            dt = 0f;
            CheckOffline(YG2.saves.lastSeenUnix);
        }

        long passive = coinsPerSecond + AdBonusPerSecond;
        if (passive > 0 && dt > 0f)
        {
            autoTimer += dt;
            int ticks = (int)autoTimer;
            if (ticks > 0)
            {
                autoTimer -= ticks;
                long gain = passive * IncomeMultiplier * ticks;
                coins += gain;
                GameStats.AddEarned(gain);
                Save();
                UpdateUI();
            }
        }

        GameStats.Flush();
    }

    private void OnApplicationPause(bool paused) { if (paused) StampAndFlush(); }
    private void OnApplicationFocus(bool focus) { if (!focus) StampAndFlush(); }


    private void StampAndFlush()
    {
        if (!loaded) return;
        GameStats.MarkDirty();
        GameStats.Flush(true);
    }
    private void OnDestroy() { if (Instance == this) GameStats.Flush(true); }



    private static long ToLong(double value)
    {
        const double cap = long.MaxValue / 2.0;
        return value >= cap ? (long)cap : (long)Math.Floor(value);
    }


    private long CalcClickPower(int level)
    {
        int steps = clickMilestoneEvery > 0 ? level / clickMilestoneEvery : 0;
        return Math.Max(1L, ToLong(level * Math.Pow(clickMilestoneMultiplier, steps)));
    }

   
    private long CalcAutoIncome(int level)
    {
        if (level <= 0) return 0;

        int steps = autoMilestoneEvery > 0 ? level / autoMilestoneEvery : 0;
        double perLevel = autoIncomePerLevel + coinsPerClick * (double)autoScaleWithClick;
        return Math.Max(1L, ToLong(level * perLevel * Math.Pow(autoMilestoneMultiplier, steps)));
    }

    private void RecalcStats()
    {
        coinsPerClick = CalcClickPower(clickLevel);
        coinsPerSecond = CalcAutoIncome(autoLevel);
    }

    private long GetClickCost()
    {
        return ToLong(Math.Round(startClickCost * Math.Pow(clickCostGrowth, clickLevel - 1)));
    }

    private long GetAutoCost()
    {
        return ToLong(Math.Round(startAutoCost * Math.Pow(autoCostGrowth, autoLevel)));
    }



    public void OnTap()
    {
        if (!loaded) return;

        long gain = coinsPerClick * IncomeMultiplier;
        coins += gain;
        GameStats.AddClick(gain);

        Save();
        UpdateUI();

        if (Achievements.Instance != null)
            Achievements.Instance.CheckAll();
    }

    public void OnUpgradeClick()
    {
        if (!loaded) return;

        long cost = GetClickCost();
        if (coins < cost) return;

        coins -= cost;
        clickLevel++;
        RecalcStats();
        GameStats.AddUpgrade();
        GameStats.AddSpent(cost);

        Save();
        UpdateUI();
        AfterUpgrade();
    }

    public void OnUpgradeAuto()
    {
        if (!loaded) return;

        long cost = GetAutoCost();
        if (coins < cost) return;

        coins -= cost;
        autoLevel++;
        RecalcStats();
        GameStats.AddUpgrade();
        GameStats.AddAutoUpgrade();
        GameStats.AddSpent(cost);

        Save();
        UpdateUI();
        AfterUpgrade();
    }

    private void AfterUpgrade()
    {
        if (Achievements.Instance != null) Achievements.Instance.CheckAll();
        if (LevelSystem.Instance != null) LevelSystem.Instance.OnUpgradeBought();
    }

   
    public void OnReset()
    {
        GameStats.ResetAll();
        GameStats.Flush(true);
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    
    public void AddCoins(long amount)
    {
        if (!loaded) return;
        coins += amount;
        GameStats.AddLifetime(amount);
        Save();
        UpdateUI();
    }

   
    public bool TrySpend(long amount)
    {
        if (!loaded || amount < 0 || coins < amount) return false;
        coins -= amount;
        GameStats.AddSpent(amount);
        Save();
        UpdateUI();
        return true;
    }

   
    private static void SetText(TextMeshProUGUI label, string value)
    {
        if (label != null && label.text != value) label.text = value;
    }

    private void UpdateUI()
    {
        SetText(coinsText, NumFormat.Short(coins));
        SetText(perClickText, "+" + NumFormat.Short(coinsPerClick));
        SetText(perSecondText, "+" + NumFormat.Short(coinsPerSecond) + Loc.T("per_sec"));

        SetText(clickLevelText, Loc.T("level_short") + " " + clickLevel);
        long clickCost = GetClickCost();
        SetText(clickUpgradeCostText, NumFormat.Short(clickCost));
        if (clickUpgradeButton != null) clickUpgradeButton.interactable = coins >= clickCost;

        SetText(autoLevelText, Loc.T("level_short") + " " + autoLevel);
        long autoCost = GetAutoCost();
        SetText(autoUpgradeCostText, NumFormat.Short(autoCost));
        if (autoUpgradeButton != null) autoUpgradeButton.interactable = coins >= autoCost;
    }



    
    private void Save()
    {
        var d = YG2.saves;
        d.walletCoins = coins;
        d.coins = (int)Math.Min(coins, (long)int.MaxValue); 
        d.clickLevel = clickLevel;
        d.autoLevel = autoLevel;
        GameStats.MarkDirty();
    }

   
    private void LoadFromSave()
    {
        var d = YG2.saves;
        long lastSeen = d.lastSeenUnix;

        if (!d.walletMigrated)
        {
            d.walletCoins = d.coins;
            d.walletMigrated = true;
            GameStats.MarkDirty();
        }

      
        long baseline = Math.Max(d.totalCoinsEarned, d.walletCoins);
        if (d.lifetimeCoins < baseline)
        {
            d.lifetimeCoins = baseline;
            GameStats.MarkDirty();
        }

        coins = d.walletCoins;
        clickLevel = Math.Max(1, d.clickLevel);
        autoLevel = Math.Max(0, d.autoLevel);
        RecalcStats();

        loaded = true;
        UpdateUI();

        if (!offlineChecked)
        {
            offlineChecked = true;
            CheckOffline(lastSeen);
        }
    }

    private void CheckOffline(long lastSeen)
    {
        if (lastSeen <= 0 || coinsPerSecond <= 0) return;

        long now = GameStats.NowUnix();
        long away = now - lastSeen;
        if (away < offlineMinSeconds) return;

        long capped = Math.Min(away, (long)(offlineMaxHours * 3600f));
        long amount = ToLong(coinsPerSecond * (double)capped * offlineEfficiency);
        if (amount <= 0) return;

        YG2.saves.lastSeenUnix = now;
        GameStats.MarkDirty();

        if (OfflineEarnings.Instance != null) OfflineEarnings.Instance.Offer(amount, away);
        else AddCoins(amount);
    }
}