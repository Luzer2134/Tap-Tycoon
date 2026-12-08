
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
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
    [HideInInspector] public bool claimed;
}

public class Achievements : MonoBehaviour
{
    public static Achievements Instance;

    [Header("Основной интерфейс")]
    public GameObject achievementsPanel;
    public Button openButton;
    public Button closeButton;

    [Header("Список достижений")]
    public Achievement[] achievements;

    [Header("Элементы карточек")]
    public TextMeshProUGUI[] titleTexts;
    public TextMeshProUGUI[] statusTexts;
    public TextMeshProUGUI[] rewardTexts;
    public Button[] claimButtons;

    [Header("Общий прогресс")]
    public Slider progressBar;
    public TextMeshProUGUI progressText;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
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
        if (openButton != null)
            openButton.onClick.AddListener(OpenPanel);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (achievementsPanel != null)
            achievementsPanel.SetActive(false);

        if (claimButtons != null)
        {
            for (int i = 0; i < claimButtons.Length; i++)
            {
                int index = i;

                if (claimButtons[i] != null)
                    claimButtons[i].onClick.AddListener(() => ClaimReward(index));
            }
        }

        if (YG2.isSDKEnabled)
            LoadFromSave();

        RefreshUI();
    }

    private static string Norm(string id)
    {
        return id.Trim().ToLowerInvariant();
    }

    private string ClaimedId(string id)
    {
        return "claimed_" + Norm(id);
    }

    private void LoadFromSave()
    {
        var saved = YG2.saves.achievements;

        if (saved == null)
            return;

        foreach (var a in achievements)
        {
            a.unlocked = saved.Contains(Norm(a.id));
            a.claimed = saved.Contains(ClaimedId(a.id));
        }

        RefreshUI();
    }

    public void CheckAll()
    {
        if (!YG2.isSDKEnabled)
            return;

        var data = YG2.saves;
        bool changed = false;

        foreach (var a in achievements)
        {
            if (a.unlocked)
                continue;

            if (GetProgress(a.id, data) < a.targetValue)
                continue;

            a.unlocked = true;
            data.achievements.Add(Norm(a.id));

            changed = true;

            Debug.Log("[Achievement] Открыто: " + a.title);
        }

        if (changed)
        {
            GameStats.MarkDirty();
            RefreshUI();
        }
    }

    public void ClaimReward(int index)
    {
        if (!YG2.isSDKEnabled)
            return;

        if (index < 0 || index >= achievements.Length)
            return;

        Achievement a = achievements[index];

        if (!a.unlocked || a.claimed)
            return;

        if (ClickerGame.Instance == null)
        {
            Debug.LogWarning("ClickerGame.Instance не найден!");
            return;
        }

        a.claimed = true;

        var saved = YG2.saves.achievements;

        if (!saved.Contains(ClaimedId(a.id)))
            saved.Add(ClaimedId(a.id));

        ClickerGame.Instance.AddCoins(a.reward);

        GameStats.MarkDirty();

        Debug.Log("[Achievement] Получена награда: " + a.reward);

        RefreshUI();
    }

    private long GetProgress(string id, SavesYG data)
    {
        switch (Norm(id))
        {
            case "first_upgrade":
                return data.upgradesBought;

            case "clicks_10":
            case "clicks_100":
            case "clicks_1000":
                return data.totalClicks;

            case "coins_1000":
                return data.totalCoinsEarned;
        }

        Debug.LogWarning("Неизвестный id ачивки: " + id);
        return 0;
    }

    private void RefreshUI()
    {
        if (achievements == null)
            return;

        int completed = 0;

        for (int i = 0; i < achievements.Length; i++)
        {
            Achievement a = achievements[i];

            if (a.unlocked)
                completed++;

            if (titleTexts != null && i < titleTexts.Length && titleTexts[i] != null)
                titleTexts[i].text = Loc.Pick(a.title, a.titleEn);

            if (statusTexts != null && i < statusTexts.Length && statusTexts[i] != null)
            {
                if (a.claimed)
                    statusTexts[i].text = "Получено";
                else if (a.unlocked)
                    statusTexts[i].text = "Доступно";
                else
                    statusTexts[i].text = "Закрыто";
            }

            if (rewardTexts != null && i < rewardTexts.Length && rewardTexts[i] != null)
                rewardTexts[i].text = "+" + a.reward + " монет";

            if (claimButtons != null && i < claimButtons.Length && claimButtons[i] != null)
            {
                claimButtons[i].gameObject.SetActive(a.unlocked);
                claimButtons[i].interactable = !a.claimed;

                TMP_Text buttonText = claimButtons[i].GetComponentInChildren<TMP_Text>();

                if (buttonText != null)
                    buttonText.text = a.claimed ? "Получено" : "Получить";
            }
        }

        if (progressBar != null)
        {
            progressBar.maxValue = achievements.Length;
            progressBar.value = completed;
        }

        if (progressText != null)
            progressText.text = "Выполнено " + completed + " из " + achievements.Length;
    }

    public void OpenPanel()
    {
        if (achievementsPanel != null)
            achievementsPanel.SetActive(true);

        Time.timeScale = 0f;
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (achievementsPanel != null)
            achievementsPanel.SetActive(false);

        Time.timeScale = 1f;
        YG2.InterstitialAdvShow();
    }
}
