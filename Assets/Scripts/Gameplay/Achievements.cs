using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using YG;

[Serializable]
public class Achievement
{
    public string id;
    public string title;
    public string titleEn;
    public string description;
    public int targetValue;
    public int reward;
    [HideInInspector] public bool unlocked;
}

public class Achievements : MonoBehaviour
{
    public static Achievements Instance;

    [Header("UI")]
    public GameObject achievementsPanel;
    public Button openButton;
    public Button closeButton;

    [Header("Список достижений")]
    public Achievement[] achievements;

    [Header("UI строки достижений")]
    public TextMeshProUGUI[] titleTexts;
    public TextMeshProUGUI[] statusTexts;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() { YG2.onGetSDKData += LoadFromSave; Loc.Changed += RefreshUI; }
    private void OnDisable() { YG2.onGetSDKData -= LoadFromSave; Loc.Changed -= RefreshUI; }

    private void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenPanel);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

        if (achievementsPanel != null) achievementsPanel.SetActive(false);

        if (YG2.isSDKEnabled) LoadFromSave();
        RefreshUI();
    }

    private static string Norm(string id) => id.Trim().ToLower();

    private void LoadFromSave()
    {
        var unlockedIds = YG2.saves.achievements;
        foreach (var a in achievements)
            a.unlocked = unlockedIds.Contains(Norm(a.id));

        RefreshUI();
    }

    public void CheckAll()
    {
        if (!YG2.isSDKEnabled) return;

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

            if (ClickerGame.Instance != null)
                ClickerGame.Instance.AddCoins(a.reward);

            Debug.Log("[Achievement] Открыто: " + a.title + " (+" + a.reward + ")");
        }

        if (changed) RefreshUI();
    }

    private long GetProgress(string id, SavesYG d)
    {
        switch (Norm(id))
        {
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
        if (achievements == null || titleTexts == null || statusTexts == null) return;

        for (int i = 0; i < achievements.Length && i < titleTexts.Length && i < statusTexts.Length; i++)
        {
            if (titleTexts[i] != null)
                titleTexts[i].text = Loc.Pick(achievements[i].title, achievements[i].titleEn);

            if (statusTexts[i] != null)
                statusTexts[i].text = Loc.T(achievements[i].unlocked ? "got" : "locked");
        }
    }

    public void OpenPanel()
    {
        if (achievementsPanel != null) achievementsPanel.SetActive(true);
        Time.timeScale = 0f;
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (achievementsPanel != null) achievementsPanel.SetActive(false);
        Time.timeScale = 1f;


        YG2.InterstitialAdvShow();
    }
}
