using UnityEngine;
using TMPro;
using UnityEngine.UI;
using YG;

public class DailyReward : MonoBehaviour
{
    public static DailyReward Instance;

    [Header("UI")]
    public GameObject dailyPanel;
    public TextMeshProUGUI rewardText;
    public TextMeshProUGUI streakText;
    public Button claimButton;
    public Button claimX2Button; 

    [Header("Настройки")]
    public int[] rewards = { 100, 150, 200, 300, 400, 500, 1000 };

    [Tooltip("Через сколько часов можно забрать следующую награду. Для тестов ставьте 0.0005, для релиза — 24")]
    public float cooldownHours = 24f;

    [Tooltip("Если прошло больше часов — серия обнуляется")]
    public float streakResetHours = 48f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() { YG2.onGetSDKData += CheckDaily; }
    private void OnDisable() { YG2.onGetSDKData -= CheckDaily; }

    private void Start()
    {
        if (claimButton != null) claimButton.onClick.AddListener(() => Claim(false));
        if (claimX2Button != null)
            claimX2Button.onClick.AddListener(() => AdService.ShowRewarded("daily_x2", () => Claim(true)));

        if (dailyPanel != null) dailyPanel.SetActive(false);

        if (YG2.isSDKEnabled) CheckDaily();
    }

    private double HoursSinceLastClaim()
    {
        return (GameStats.NowUnix() - YG2.saves.dailyLastClaim) / 3600.0;
    }

    private bool CanClaim()
    {
        if (YG2.saves.dailyLastClaim == 0) return true;
        return HoursSinceLastClaim() >= cooldownHours;
    }


    private int GetStreak()
    {
        var d = YG2.saves;
        if (d.dailyLastClaim == 0) return 0;
        return HoursSinceLastClaim() >= streakResetHours ? 0 : d.dailyStreak;
    }

    private int GetReward(int streak)
    {
        if (rewards == null || rewards.Length == 0) return 100;
        return rewards[streak % rewards.Length];
    }

    public void CheckDaily()
    {
        if (!YG2.isSDKEnabled) return;
        if (dailyPanel == null || dailyPanel.activeSelf) return;

 
        if (TutorialPanel.Instance != null && TutorialPanel.Instance.WillShowFirst) return;

        if (CanClaim()) OpenPanel();
    }

    private void OpenPanel()
    {
        int streak = GetStreak();
        int len = Mathf.Max(1, rewards.Length);

        if (rewardText != null) rewardText.text = "+" + GetReward(streak);
        if (streakText != null) streakText.text = Loc.T("day") + " " + ((streak % len) + 1) + " / " + len;

        dailyPanel.SetActive(true);
    }

    private void Claim(bool doubled)
    {
        if (!YG2.isSDKEnabled || !CanClaim()) return;

        int streak = GetStreak();
        int reward = GetReward(streak);
        if (doubled) reward *= 2;

        var d = YG2.saves;
        d.dailyStreak = streak + 1;
        d.dailyLastClaim = GameStats.NowUnix();
        GameStats.MarkDirty();
        GameStats.AddDailyRewardClaim(); 

        if (ClickerGame.Instance != null)
            ClickerGame.Instance.AddCoins(reward);

        GameStats.Flush(true);

        if (dailyPanel != null) dailyPanel.SetActive(false);
    }
}