using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;


public class DailyReward : MonoBehaviour
{
    public static DailyReward Instance;

    [Header("UI (если пусто, ищется по имени: DailyPanel, ClaimButton, ExitButton, StreakText, RewardText, DailyButton)")]
    public GameObject dailyPanel;
    public TextMeshProUGUI rewardText; 
    public TextMeshProUGUI streakText;  
    public Button claimButton;
    public Button openButton;            
    public Button closeButton;          

    [Header("Карточки дней (находятся сами; если карточки не позеленели, перетащите сюда 5 карточек)")]
    public RectTransform[] dayCards;

    [Header("Вид")]
    public Color claimedColor = new Color(0.10f, 0.75f, 0.35f, 0.9f);
    [Tooltip("Закрывать окно сразу после получения. Выключено: видно зелёную карточку и награду следующего дня")]
    public bool closeOnClaim = false;
    [Tooltip("Награды умножаются на силу клика")]
    public bool scaleWithPower = true;

    [Header("Проверка")]
    [Tooltip("ТОЛЬКО ДЛЯ ТЕСТОВ. 0 = раз в календарный день (так и должно быть в релизе)")]
    public float testCooldownHours = 0f;

    private const int Days = 5;
    private static readonly int[] BaseRewards = { 250, 300, 350, 450, 500 };
    private static readonly Regex DayLabel = new Regex(@"^(День|Day)\s*\d+$", RegexOptions.IgnoreCase);

    private class Card
    {
        public Image bg;
        public Image overlay;
        public TMP_Text label;
        public TMP_Text reward;
    }

    private readonly List<Card> cards = new List<Card>();
    private bool initialized;
    private int dismissedDay = -1;
    private float recheckTimer, refreshTimer;
    private long memLastClaim;      
    private int memStreak;
    private string lastLog = "";


    private void Awake() { if (Instance == null) Instance = this; }

    private void OnEnable() { YG2.onGetSDKData += CheckDaily; Loc.Changed += RefreshUI; }
    private void OnDisable() { YG2.onGetSDKData -= CheckDaily; Loc.Changed -= RefreshUI; }

    private void Start()
    {
        Init();

        if (claimButton != null) claimButton.onClick.AddListener(Claim);
        if (openButton != null) openButton.onClick.AddListener(OpenFromButton);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
        if (dailyPanel != null) dailyPanel.SetActive(false);

        if (YG2.isSDKEnabled) CheckDaily();
    }

    private void Update()
    {
        recheckTimer += Time.unscaledDeltaTime;
        if (recheckTimer >= 20f) { recheckTimer = 0f; CheckDaily(); }

        if (dailyPanel != null && dailyPanel.activeSelf)
        {
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 1f) { refreshTimer = 0f; RefreshUI(); }
        }
    }

    private void OnApplicationFocus(bool focus) { if (focus) CheckDaily(); }
    private void OnApplicationPause(bool paused) { if (!paused) CheckDaily(); }


    private void Init()
    {
        if (initialized) return;
        initialized = true;

        if (dailyPanel == null) { var t = SceneFind.ByName("DailyPanel"); if (t != null) dailyPanel = t.gameObject; }
        if (openButton == null) { var t = SceneFind.ByName("DailyButton"); if (t != null) openButton = t.GetComponent<Button>(); }

        if (dailyPanel != null)
        {
            var root = dailyPanel.transform;
            if (claimButton == null) claimButton = SceneFind.ChildComponent<Button>(root, "ClaimButton");
            if (closeButton == null) closeButton = SceneFind.ChildComponent<Button>(root, "ExitButton");
            if (streakText == null) streakText = SceneFind.ChildComponent<TextMeshProUGUI>(root, "StreakText");
            if (rewardText == null) rewardText = SceneFind.ChildComponent<TextMeshProUGUI>(root, "RewardText");
            BindCards();
        }

        Debug.Log("[DailyReward] Панель: " + (dailyPanel != null ? dailyPanel.name : "НЕ НАЙДЕНА") +
                  " | карточек дней найдено: " + cards.Count + " из " + Days +
                  (cards.Count < Days ? " (перетащите 5 карточек в поле Day Cards)" : ""));
    }

    private static int NumberOf(string s)
    {
        int n = 0;
        foreach (char c in s) if (char.IsDigit(c)) n = n * 10 + (c - '0');
        return n;
    }

    private static string Val(TMP_Text t) { return t != null && t.text != null ? t.text.Trim() : ""; }

    private static Rect WorldRect(Transform t)
    {
        var rt = t as RectTransform;
        if (rt == null) return new Rect(t.position, Vector2.zero);
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
    }

    private void BindCards()
    {
        cards.Clear();

        if (dayCards != null && dayCards.Length > 0)
        {
            foreach (var root in dayCards) if (root != null) cards.Add(BindRoot(root));
        }
        else
        {
            BindFlat();
        }

        cards.RemoveAll(c => c.label == null);
        cards.Sort((a, b) => NumberOf(Val(a.label)).CompareTo(NumberOf(Val(b.label))));
    }

    private Card BindRoot(Transform root)
    {
        var card = new Card();

        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (card.label == null && DayLabel.IsMatch(Val(t))) card.label = t;
            else if (card.reward == null) card.reward = t;
        }

        card.bg = root.GetComponent<Image>();
        if (card.bg == null)
        {
            float best = 0f;
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                float area = img.rectTransform.rect.width * img.rectTransform.rect.height;
                if (area > best) { best = area; card.bg = img; }
            }
        }

        if (card.bg != null) card.overlay = MakeOverlay(card.bg);
        return card;
    }

    private void BindFlat()
    {
        var texts = new List<TMP_Text>(dailyPanel.GetComponentsInChildren<TMP_Text>(true));
        var images = new List<Image>(dailyPanel.GetComponentsInChildren<Image>(true));
        var used = new HashSet<Image>();

        Rect panelRect = WorldRect(dailyPanel.transform);
        float panelArea = panelRect.width * panelRect.height;

        foreach (var label in texts)
        {
            if (!DayLabel.IsMatch(Val(label))) continue;

            Vector2 lc = WorldRect(label.transform).center;
            Image bg = null, fallback = null;
            TMP_Text reward = null;
            float bestArea = float.MaxValue, fallbackArea = float.MaxValue;

            foreach (var img in images)
            {
                if (used.Contains(img)) continue;

                Rect r = WorldRect(img.transform);
                float area = r.width * r.height;
                if (area <= 0f || area >= panelArea * 0.5f || !r.Contains(lc)) continue;

                if (area < fallbackArea) { fallbackArea = area; fallback = img; }

                TMP_Text found = null;
                float dist = float.MaxValue;
                foreach (var t in texts)
                {
                    if (t == label || DayLabel.IsMatch(Val(t))) continue;
                    Vector2 c = WorldRect(t.transform).center;
                    if (!r.Contains(c)) continue;
                    float d = (c - lc).sqrMagnitude;
                    if (d < dist) { dist = d; found = t; }
                }

                if (found != null && area < bestArea) { bestArea = area; bg = img; reward = found; }
            }

            if (bg == null) bg = fallback;
            if (bg == null) continue;

            used.Add(bg);
            cards.Add(new Card { bg = bg, label = label, reward = reward, overlay = MakeOverlay(bg) });
        }
    }

    private Image MakeOverlay(Image bg)
    {
        var go = new GameObject("ClaimedOverlay", typeof(RectTransform), typeof(Image));
        go.layer = bg.gameObject.layer;

        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(bg.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.sprite = bg.sprite;
        img.type = bg.type;
        img.raycastTarget = false;
        img.color = claimedColor;
        img.enabled = false;
        return img;
    }


    private long Power
    {
        get
        {
            if (!scaleWithPower || ClickerGame.Instance == null) return 1L;
            return System.Math.Max(1L, ClickerGame.Instance.CoinsPerClick);
        }
    }

    private long RewardFor(int index) { return BaseRewards[index % Days] * Power; }

    private void Heal()
    {
        var d = YG2.saves;
        if (memLastClaim > d.dailyLastClaim)
        {
            Debug.LogWarning("[DailyReward] Сохранение откатилось назад (последнее получение " + d.dailyLastClaim + " → " + memLastClaim + "). Восстанавливаю.");
            d.dailyLastClaim = memLastClaim;
            d.dailyStreak = memStreak;
            GameStats.MarkUrgent();
        }
    }

    private bool CanClaim()
    {
        var d = YG2.saves;
        if (d.dailyLastClaim == 0) return true;

        if (testCooldownHours > 0f)
            return (GameStats.NowUnix() - d.dailyLastClaim) / 3600.0 >= testCooldownHours;

        return GameStats.Today() > GameStats.DayOf(d.dailyLastClaim);
    }

    private int GetStreak()
    {
        var d = YG2.saves;
        if (d.dailyLastClaim == 0) return 0;

        if (testCooldownHours > 0f)
            return (GameStats.NowUnix() - d.dailyLastClaim) / 3600.0 >= 48.0 ? 0 : d.dailyStreak;

        int gap = GameStats.Today() - GameStats.DayOf(d.dailyLastClaim);
        return gap <= 1 ? d.dailyStreak : 0;
    }


    public void CheckDaily()
    {
        if (!YG2.isSDKEnabled) return;
        Init();
        Heal();

        if (dailyPanel == null || dailyPanel.activeSelf) return;
        if (YG2.nowAdsShow) return;
        if (TutorialPanel.Instance != null && TutorialPanel.Instance.WillShowFirst) return;
        if (dismissedDay == GameStats.Today()) return;

        if (CanClaim()) Show();
    }

    private void Show()
    {
        if (dailyPanel == null) return;
        RefreshUI();
        dailyPanel.SetActive(true);
    }

    public void OpenFromButton() { if (YG2.isSDKEnabled) Show(); }

    public void ClosePanel()
    {
        if (dailyPanel != null) dailyPanel.SetActive(false);
        if (YG2.isSDKEnabled) dismissedDay = GameStats.Today();
    }

    private void Claim()
    {
        if (!YG2.isSDKEnabled) return;
        Heal();
        if (!CanClaim()) return;

        int streak = GetStreak();
        long reward = RewardFor(streak % Days);

        var d = YG2.saves;
        d.dailyStreak = streak + 1;
        d.dailyLastClaim = GameStats.NowUnix();
        memStreak = d.dailyStreak;
        memLastClaim = d.dailyLastClaim;

        GameStats.MarkUrgent();
        GameStats.AddDailyRewardClaim();

        if (ClickerGame.Instance != null) ClickerGame.Instance.AddCoins(reward);
        GameStats.Flush(true);

        if (closeOnClaim) ClosePanel();
        else RefreshUI();
    }


    private void RefreshUI()
    {
        Init();
        if (!YG2.isSDKEnabled) return;
        Heal();

        bool canClaim = CanClaim();
        int streak = GetStreak();

        int current = streak % Days;                                                  
        int claimed = canClaim ? current : (streak > 0 ? ((streak - 1) % Days) + 1 : 0); 

        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (c.label != null) c.label.text = Loc.T("day") + " " + (i + 1);
            if (c.reward != null) c.reward.text = NumFormat.Short(RewardFor(i));
            if (c.overlay != null) c.overlay.enabled = i < claimed;
        }

        if (rewardText != null) rewardText.text = NumFormat.Short(RewardFor(current));
        if (streakText != null) streakText.text = Loc.T("day") + " " + (current + 1) + "/" + Days;

        if (claimButton != null)
        {
            claimButton.interactable = canClaim;
            var label = claimButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = Loc.T(canClaim ? "daily_claim" : "daily_claimed");
        }

        if (Debug.isDebugBuild)
        {
            string s = "можно забрать=" + canClaim + " серия=" + streak + " день=" + (current + 1) + " зелёных=" + claimed +
                       " карточек=" + cards.Count + " сохранённая серия=" + d_streak() + " последнее получение=" + YG2.saves.dailyLastClaim;
            if (s != lastLog) { lastLog = s; Debug.Log("[DailyReward] " + s); }
        }
    }

    private int d_streak() { return YG2.saves.dailyStreak; }

#if UNITY_EDITOR
    [ContextMenu("ТЕСТ: наступил следующий день")]
    private void TestNextDay() { Shift(1); }

    [ContextMenu("ТЕСТ: пропущено 2 дня (серия заново)")]
    private void TestMissed() { Shift(2); }

    [ContextMenu("ТЕСТ: сбросить награды")]
    private void TestReset()
    {
        if (!YG2.isSDKEnabled) return;
        YG2.saves.dailyLastClaim = 0; YG2.saves.dailyStreak = 0;
        memLastClaim = 0; memStreak = 0; dismissedDay = -1;
        GameStats.MarkDirty(); RefreshUI(); CheckDaily();
    }

    private void Shift(int days)
    {
        if (!YG2.isSDKEnabled || YG2.saves.dailyLastClaim == 0) return;
        YG2.saves.dailyLastClaim -= 86400L * days;
        memLastClaim = YG2.saves.dailyLastClaim;
        dismissedDay = -1;
        GameStats.MarkDirty(); RefreshUI(); CheckDaily();
    }
#endif
}