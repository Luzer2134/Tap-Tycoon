using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;


[Serializable]
public class Achievement
{
    public string id;
    public string title;
    public string titleEn;
    public string description;
    public string descriptionEn;
    public int targetValue;
    public int reward;
    [HideInInspector] public bool unlocked;
}


public class Achievements : MonoBehaviour
{
    public static Achievements Instance;

    [Header("UI (если пусто, ищется по имени: Achievement, AchievementsButton, CloseButton)")]
    public GameObject achievementsPanel;
    public Button openButton;
    public Button closeButton;

    [Header("Шапка панели (если пусто, ищется по имени)")]
    public TMP_Text completedText;   
    public Slider progressSlider;    
    public Image progressFill;       

    [Header("Строки достижений (находятся сами; можно перетащить вручную)")]
    public Transform[] rows;
    [Tooltip("Как оформлено описание. В дизайне оно в скобках")]
    public string descriptionFormat = "({0})";

    [Header("Список достижений")]
    public Achievement[] achievements = DefaultAchievements();

    [Header("Старый способ (используется, только если строки не найдены)")]
    public TextMeshProUGUI[] titleTexts;
    public TextMeshProUGUI[] statusTexts;

    private class RowUI
    {
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text status;
    }

    private readonly List<RowUI> rowUi = new List<RowUI>();
    private bool initialized = false;
    private float checkTimer = 0f;


    private static Achievement[] DefaultAchievements()
    {
        return new[]
        {
            new Achievement { id = "first_tap", title = "Первый тап", titleEn = "First tap",
                description = "первый клик на котика", descriptionEn = "your first tap on the cat",
                targetValue = 1, reward = 100 },
            new Achievement { id = "new_level", title = "Новые горизонты", titleEn = "New horizons",
                description = "перейти впервые на следующий уровень", descriptionEn = "reach the next level for the first time",
                targetValue = 1, reward = 500 },
            new Achievement { id = "piggy_bank", title = "Копилка котика", titleEn = "Kitty's piggy bank",
                description = "заработать 5000 монет", descriptionEn = "earn 5000 coins",
                targetValue = 5000, reward = 1000 },
            new Achievement { id = "ad_pro", title = "Рекламный профи", titleEn = "Ad pro",
                description = "посмотреть рекламу 10 раз", descriptionEn = "watch ads 10 times",
                targetValue = 10, reward = 3000 },
            new Achievement { id = "regular_guest", title = "Постоянный гость", titleEn = "Regular guest",
                description = "заходи в игру 15 дней подряд", descriptionEn = "visit the game 15 days in a row",
                targetValue = 15, reward = 5000 },
            new Achievement { id = "click_legend", title = "Легенда кликов", titleEn = "Click legend",
                description = "100000 кликов", descriptionEn = "100,000 taps",
                targetValue = 100000, reward = 10000 },
        };
    }

    [ContextMenu("Заполнить достижения по умолчанию")]
    private void ResetAchievementsToDefaults()
    {
        achievements = DefaultAchievements();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("ТЕСТ: 14 дней подряд, последний заход вчера")]
    private void TestVisitStreak()
    {
        if (!YG2.isSDKEnabled) return;

        YG2.saves.visitStreak = 14;
        YG2.saves.lastVisitDay = GameStats.Today() - 1;
        GameStats.MarkDirty();

        GameStats.TrackVisit();   
        CheckAll();
        RefreshUI();
    }
#endif

    private static string Norm(string id) => id.Trim().ToLower();

    private void MigrateLegacyList()
    {
        bool legacy = achievements == null || achievements.Length == 0;

        if (!legacy)
        {
            legacy = true;
            foreach (var a in achievements)
            {
                string id = Norm(a.id);
                if (id != "first_upgrade" && id != "clicks_10" && id != "clicks_100" &&
                    id != "coins_1000" && id != "clicks_1000")
                {
                    legacy = false;
                    break;
                }
            }
        }

        if (legacy) achievements = DefaultAchievements();
    }


    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() { YG2.onGetSDKData += LoadFromSave; Loc.Changed += RefreshUI; }
    private void OnDisable() { YG2.onGetSDKData -= LoadFromSave; Loc.Changed -= RefreshUI; }

    private void Start()
    {
        Init();

        if (openButton != null) openButton.onClick.AddListener(OpenPanel);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

        if (achievementsPanel != null) achievementsPanel.SetActive(false);

        if (YG2.isSDKEnabled) LoadFromSave();
        RefreshUI();
    }

    private void Update()
    {
        if (!YG2.isSDKEnabled) return;

        checkTimer += Time.unscaledDeltaTime;
        if (checkTimer < 2f) return;
        checkTimer = 0f;

        GameStats.TrackVisit();
        CheckAll();
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;

        MigrateLegacyList();
        AutoFindUi();
        BindRows();
    }

    private void AutoFindUi()
    {
        if (achievementsPanel == null)
        {
            var t = SceneFind.ByName("Achievement");
            if (t != null) achievementsPanel = t.gameObject;
        }

        if (openButton == null)
        {
            var t = SceneFind.ByName("AchievementsButton");
            if (t != null) openButton = t.GetComponent<Button>();
        }

        if (achievementsPanel != null)
        {
            var root = achievementsPanel.transform;
            if (closeButton == null) closeButton = SceneFind.ChildComponent<Button>(root, "CloseButton");
            if (completedText == null) completedText = SceneFind.ChildComponent<TMP_Text>(root, "AchievementsProgressText");
            if (progressSlider == null) progressSlider = SceneFind.ChildComponent<Slider>(root, "AchievementsProgressBar");
        }
    }


    private static bool IsStatus(string s)
    {
        s = s.ToLowerInvariant();
        return s == "не открыто" || s == "открыто" || s == "получено" ||
               s == "locked" || s == "unlocked" || s == "claimed";
    }

    private void BindRows()
    {
        rowUi.Clear();

        var found = new List<Transform>();
        if (rows != null)
            foreach (var r in rows)
                if (r != null) found.Add(r);

        if (found.Count == 0 && achievementsPanel != null)
            found = FindRows(achievementsPanel.transform);

        foreach (var row in found) rowUi.Add(BindRow(row));

        if (rowUi.Count == 0 && (titleTexts == null || titleTexts.Length == 0))
            Debug.LogWarning("[Achievements] Не нашёл строки достижений на панели. Перетащите объекты строк в поле Rows.");
    }

    private static List<Transform> FindRows(Transform panel)
    {
        var result = new List<Transform>();

        foreach (var status in UiBind.Texts(panel))
        {
            if (!IsStatus(UiBind.Clean(status))) continue;

            for (Transform t = status.transform.parent; t != null && t != panel.parent; t = t.parent)
            {
                var texts = UiBind.Texts(t);

                int statuses = 0;
                bool hasDescription = false;
                foreach (var x in texts)
                {
                    string s = UiBind.Clean(x);
                    if (IsStatus(s)) statuses++;
                    else if (s.StartsWith("(")) hasDescription = true;
                }

                if (texts.Count >= 3 && hasDescription && statuses == 1)
                {
                    if (!result.Contains(t)) result.Add(t);
                    break;
                }
            }
        }

        return result;
    }

    private static RowUI BindRow(Transform row)
    {
        var ui = new RowUI();
        var rest = new List<TMP_Text>();

        foreach (var t in UiBind.Texts(row))
        {
            string s = UiBind.Clean(t);

            if (ui.status == null && IsStatus(s)) ui.status = t;
            else if (ui.description == null && s.StartsWith("(")) ui.description = t;
            else rest.Add(t);
        }

        TMP_Text best = null;
        foreach (var t in rest)
        {
            string text = UiBind.Clean(t);
            if (UiBind.IsNumber(text)) continue;
            if (best == null || text.Length > UiBind.Clean(best).Length) best = t;
        }

        ui.title = best != null ? best : (rest.Count > 0 ? rest[0] : null);
        return ui;
    }


    private void LoadFromSave()
    {
        Init();
        if (achievements == null) return;

        var unlockedIds = YG2.saves.achievements;
        foreach (var a in achievements)
            a.unlocked = unlockedIds.Contains(Norm(a.id));

        GameStats.TrackVisit();
        CheckAll();
        RefreshUI();
    }

    public void CheckAll()
    {
        if (!YG2.isSDKEnabled || achievements == null) return;

        if (ClickerGame.Instance == null || !ClickerGame.Instance.IsLoaded) return;

        var d = YG2.saves;
        bool changed = false;

        foreach (var a in achievements)
        {
            if (a.unlocked) continue;
            if (GetProgress(a.id, d) < a.targetValue) continue;

            a.unlocked = true;
            d.achievements.Add(Norm(a.id));
            GameStats.MarkDirty();
            changed = true;

            ClickerGame.Instance.AddCoins(a.reward);
            Debug.Log("[Achievement] Открыто: " + a.title + " (+" + a.reward + ")");
        }

        if (changed) RefreshUI();
    }

    private long GetProgress(string id, SavesYG d)
    {
        switch (Norm(id))
        {
            case "first_tap": return d.totalClicks;
            case "new_level": return d.playerLevel;
            case "piggy_bank": return d.totalCoinsEarned;
            case "ad_pro": return d.totalAds;
            case "regular_guest": return d.visitStreak;
            case "click_legend": return d.totalClicks;

            case "first_upgrade": return d.upgradesBought;
            case "clicks_10":
            case "clicks_100":
            case "clicks_1000": return d.totalClicks;
            case "coins_1000": return d.totalCoinsEarned;
        }

        Debug.LogWarning("Неизвестный id ачивки: '" + id + "'");
        return 0;
    }


    private void RefreshUI()
    {
        Init();
        if (achievements == null) return;

        int done = 0;
        foreach (var a in achievements)
            if (a.unlocked) done++;

        for (int i = 0; i < rowUi.Count && i < achievements.Length; i++)
        {
            var ui = rowUi[i];
            var a = achievements[i];

            UiBind.SetText(ui.title, Loc.Pick(a.title, a.titleEn));

            string desc = Loc.Pick(a.description, a.descriptionEn);
            UiBind.SetText(ui.description, string.IsNullOrEmpty(desc) ? "" : string.Format(descriptionFormat, desc));

            UiBind.SetText(ui.status, Loc.T(a.unlocked ? "got" : "locked"));
        }

        if (titleTexts != null && statusTexts != null)
        {
            for (int i = 0; i < achievements.Length && i < titleTexts.Length && i < statusTexts.Length; i++)
            {
                UiBind.SetText(titleTexts[i], Loc.Pick(achievements[i].title, achievements[i].titleEn));
                UiBind.SetText(statusTexts[i], Loc.T(achievements[i].unlocked ? "got" : "locked"));
            }
        }

        UiBind.SetText(completedText, Loc.F("ach_done", done, achievements.Length));

        float fraction = achievements.Length > 0 ? (float)done / achievements.Length : 0f;
        if (progressSlider != null) progressSlider.normalizedValue = fraction;
        if (progressFill != null) progressFill.fillAmount = fraction;
    }

    public void OpenPanel()
    {
        RefreshUI();
        if (achievementsPanel != null) achievementsPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ClosePanel()
    {
        if (achievementsPanel != null) achievementsPanel.SetActive(false);
        Time.timeScale = 1f;

        AdService.ShowInterstitial();
    }
}