using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YG;


public class AdBoosts : MonoBehaviour
{
    public static AdBoosts Instance;

    [Header("Буст: x2 доход")]
    public Button x2Button;
    public TextMeshProUGUI x2Label;
    public int x2Multiplier = 2;
    public int x2DurationSeconds = 60;

    [Header("Буст: бесплатный автодоход")]
    public Button autoButton;
    public TextMeshProUGUI autoLabel;
    public int autoDurationSeconds = 60;
    [Tooltip("Сколько «кликов» в секунду приносит буст (умножается на силу клика)")]
    public int autoClicksPerSecond = 3;
    [Tooltip("Минимум монет в секунду от буста")]
    public int autoMinPerSecond = 5;

    private int multiplier = 1;
    private long bonusPerSecond = 0;
    private long x2Left = 0;
    private long autoLeft = 0;
    private float refreshTimer = 0f;

    public int Multiplier => multiplier;
    public long BonusPerSecond => bonusPerSecond;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void Start()
    {
        if (x2Button != null)
            x2Button.onClick.AddListener(() => YG2.RewardedAdvShow("boost_x2", ActivateX2));

        if (autoButton != null)
            autoButton.onClick.AddListener(() => YG2.RewardedAdvShow("boost_auto", ActivateAuto));

        Recalc();
    }

    private void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < 0.25f) return;
        refreshTimer = 0f;
        Recalc();
    }

    private void ActivateX2()
    {
        var d = YG2.saves;
        long now = GameStats.NowUnix();
        d.boostX2End = System.Math.Max(d.boostX2End, now) + x2DurationSeconds;
        GameStats.MarkDirty();
        GameStats.Flush(true);
        Recalc();
    }

    private void ActivateAuto()
    {
        var d = YG2.saves;
        long now = GameStats.NowUnix();
        d.boostAutoEnd = System.Math.Max(d.boostAutoEnd, now) + autoDurationSeconds;
        GameStats.MarkDirty();
        GameStats.Flush(true);
        Recalc();
    }

    private void Recalc()
    {
        if (!YG2.isSDKEnabled) return;

        var d = YG2.saves;
        long now = GameStats.NowUnix();

        x2Left = System.Math.Max(0, d.boostX2End - now);
        autoLeft = System.Math.Max(0, d.boostAutoEnd - now);

        multiplier = x2Left > 0 ? Mathf.Max(1, x2Multiplier) : 1;

        if (autoLeft > 0 && ClickerGame.Instance != null)
            bonusPerSecond = System.Math.Max((long)autoMinPerSecond, ClickerGame.Instance.CoinsPerClick * autoClicksPerSecond);
        else
            bonusPerSecond = 0;

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (x2Button != null) x2Button.interactable = x2Left <= 0;
        if (autoButton != null) autoButton.interactable = autoLeft <= 0;

        if (x2Label != null)
            x2Label.text = x2Left > 0 ? "x" + x2Multiplier + "  " + Format(x2Left) : "x" + x2Multiplier + " " + Loc.T("income");

        if (autoLabel != null)
            autoLabel.text = autoLeft > 0 ? Loc.T("boost_auto") + "  " + Format(autoLeft) : Loc.T("boost_auto");
    }

    private static string Format(long seconds)
    {
        return (seconds / 60) + ":" + (seconds % 60).ToString("00");
    }
}
