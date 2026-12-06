using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;



public class OfflineEarnings : MonoBehaviour
{
    public static OfflineEarnings Instance;

    [Header("UI")]
    public GameObject panel;
    public TextMeshProUGUI amountText;   
    public TextMeshProUGUI awayText;     
    public Button claimButton;
    public Button claimX2Button;

    private long pending = 0;
    private bool waiting = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void Start()
    {
        if (claimButton != null) claimButton.onClick.AddListener(() => Claim(false));
        if (claimX2Button != null)
            claimX2Button.onClick.AddListener(() => AdService.ShowRewarded("offline_x2", () => Claim(true)));

        if (panel != null) panel.SetActive(false);
    }


    public void Offer(long amount, long awaySeconds)
    {
        pending = amount;

        if (amountText != null) amountText.text = "+" + NumFormat.Short(amount);
        if (awayText != null) awayText.text = Loc.T("offline_away") + " " + FormatAway(awaySeconds);

        if (!waiting) StartCoroutine(ShowWhenFree());
    }


    private IEnumerator ShowWhenFree()
    {
        waiting = true;

        yield return new WaitForSecondsRealtime(0.5f);
        while (IsOtherPanelOpen()) yield return null;

        if (panel != null)
        {
            panel.SetActive(true);
        }
        else
        {
            Claim(false);
        }

        waiting = false;
    }

    private void Claim(bool doubled)
    {
        if (pending <= 0) return;

        long amount = doubled ? pending * 2 : pending;
        pending = 0;

        if (ClickerGame.Instance != null)
            ClickerGame.Instance.AddCoins(amount);

        if (panel != null) panel.SetActive(false);
    }


    private static bool IsOtherPanelOpen()
    {
        var tutorial = TutorialPanel.Instance;
        if (tutorial != null && (tutorial.WillShowFirst || (tutorial.panel != null && tutorial.panel.activeSelf)))
            return true;

        var daily = DailyReward.Instance;
        if (daily != null && daily.dailyPanel != null && daily.dailyPanel.activeSelf)
            return true;

        return false;
    }

    private static string FormatAway(long seconds)
    {
        long hours = seconds / 3600;
        long minutes = (seconds % 3600) / 60;

        if (hours > 0) return hours + Loc.T("h_short") + " " + minutes + Loc.T("min_short");
        return System.Math.Max(1L, minutes) + Loc.T("min_short");
    }
}