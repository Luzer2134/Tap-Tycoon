using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;
using YG.Insides;
using YG.Utils.LB;


public class LeaderboardView : MonoBehaviour
{
    [Header("Лидерборд")]
    [Tooltip("Должно совпадать с техническим названием в консоли Яндекса")]
    public string nameLB = "totalCoins";
    [Range(1, 20)] public int quantityTop = 10;      
    [Range(1, 10)] public int quantityAround = 3;    

    [Header("Подиум и список (находятся сами по названиям, можно перетащить вручную)")]
    public RectTransform[] podium = new RectTransform[3];   
    public ScrollRect scroll;                                
    public RectTransform rowTemplate;                        
    [Range(3, 50)] public int maxRows = 20;

    [Header("Один текст (запасной режим)")]
    public Text listText;   
    public Text myPlaceText;   

    [Header("Проверка без Яндекса")]
    [Tooltip("Показывает пример рейтинга из выдуманных игроков: видно подиум, список, прокрутку и подсветку вашей строки. " +
             "Работает только в редакторе и в Development Build")]
    public bool demoMode = false;

    [Header("Оформление")]
    public string youColor = "#FFD34D";
    public Color youTint = new Color(1f, 0.85f, 0.35f, 1f);

    private class RowUI
    {
        public GameObject go;
        public RectTransform rt;
        public TMP_Text rank;
        public TMP_Text name;
        public TMP_Text score;
        public Image bg;
        public Color baseColor = Color.white;
    }

    private struct Entry
    {
        public int rank;
        public string name;
        public long score;
        public bool me;
    }

    private readonly List<RowUI> rows = new List<RowUI>();
    private readonly TMP_Text[] podiumLabels = new TMP_Text[3];
    private RectTransform content;

    private float rowHeight = 60f;
    private float rowSpacing = 10f;
    private Vector2 tmplAnchorX;     
    private float tmplPivotX = 0.5f;
    private float tmplPosX = 0f;
    private float tmplWidth = 0f;
    private bool useLayout = false;

    private bool rowsReady = false;
    private bool podiumBound = false;

    private LBData last;
    private bool hasData = false;

    private bool waiting = false;
    private float waitingSince = 0f;

    public bool HasRows { get { return rowsReady; } }

    public void AutoBind(Transform panelRoot)
    {
        if (panelRoot == null) return;

        if (podium == null || podium.Length < 3) podium = new RectTransform[3];

        string[] names = { "FirstPlace", "SecondPlace", "ThirdPlace" };
        for (int i = 0; i < 3; i++)
            if (podium[i] == null) podium[i] = SceneFind.Child(panelRoot, names[i]) as RectTransform;

        if (scroll == null)
        {
            var root = SceneFind.Child(panelRoot, "LeaderboardScrollView");
            if (root != null) scroll = root.GetComponent<ScrollRect>();
            if (scroll == null) scroll = panelRoot.GetComponentInChildren<ScrollRect>(true);
        }

        BindPodium();
        SetupRows();
    }

    private void BindPodium()
    {
        if (podiumBound || podium == null) return;
        podiumBound = true;

        for (int i = 0; i < 3 && i < podium.Length; i++)
        {
            var block = podium[i];
            if (block == null) continue;

            TMP_Text existing = null;
            TMP_Text placeDigit = null;
            foreach (var t in UiBind.Texts(block))
            {
                if (UiBind.IsNumber(UiBind.Clean(t))) { if (placeDigit == null) placeDigit = t; }
                else if (existing == null) existing = t;
            }

            podiumLabels[i] = existing != null ? existing : CreatePodiumLabel(block, placeDigit);
        }
    }

    private static TMP_Text CreatePodiumLabel(RectTransform block, TMP_Text styleFrom)
    {
        var go = new GameObject("PlayerLabel", typeof(RectTransform));
        go.layer = block.gameObject.layer;

        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(block, false);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 6f);
        rt.sizeDelta = new Vector2(Mathf.Max(120f, block.rect.width * 1.25f), 64f);

        var label = go.AddComponent<TextMeshProUGUI>();
        if (styleFrom != null) label.font = styleFrom.font;
        label.alignment = TextAlignmentOptions.Bottom;
        label.color = new Color(0.25f, 0.17f, 0.10f, 1f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 12f;
        label.fontSizeMax = 30f;
        label.raycastTarget = false;
        return label;
    }

    private void SetupRows()
    {
        if (rowsReady) return;
        if (scroll == null || scroll.content == null) return;

        content = scroll.content;

        if (rowTemplate == null)
        {
            foreach (Transform child in content)
            {
                if (UiBind.Texts(child).Count >= 2)
                {
                    rowTemplate = child as RectTransform;
                    break;
                }
            }
        }
        if (rowTemplate == null) return;

        rowHeight = rowTemplate.rect.height > 1f ? rowTemplate.rect.height : 60f;
        tmplAnchorX = new Vector2(rowTemplate.anchorMin.x, rowTemplate.anchorMax.x);
        tmplPivotX = rowTemplate.pivot.x;
        tmplPosX = rowTemplate.anchoredPosition.x;
        tmplWidth = rowTemplate.sizeDelta.x;

        var samples = new List<RectTransform>();
        foreach (Transform child in content)
        {
            var rt = child as RectTransform;
            if (rt != null) samples.Add(rt);
        }

        rowSpacing = samples.Count >= 2
            ? Mathf.Max(6f, Mathf.Abs(samples[0].anchoredPosition.y - samples[1].anchoredPosition.y) - rowHeight)
            : 10f;

        useLayout = content.GetComponent<LayoutGroup>() != null;

        foreach (var s in samples) s.gameObject.SetActive(false);

        if (!useLayout)
        {
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, content.sizeDelta.y);
        }

        rowsReady = true;
    }

    private static RowUI BindRow(Transform root)
    {
        var ui = new RowUI
        {
            go = root.gameObject,
            rt = root as RectTransform,
            bg = root.GetComponent<Image>()
        };
        if (ui.bg != null) ui.baseColor = ui.bg.color;

        var numbers = new List<TMP_Text>();
        foreach (var t in UiBind.Texts(root))
        {
            if (UiBind.IsNumber(UiBind.Clean(t))) numbers.Add(t);
            else if (ui.name == null) ui.name = t;
        }

        if (numbers.Count > 0) ui.rank = numbers[0];
        if (numbers.Count > 1) ui.score = numbers[numbers.Count - 1];
        return ui;
    }

    private RowUI CreateRow()
    {
        var go = Instantiate(rowTemplate.gameObject, content);
        go.name = "Row" + (rows.Count + 1);
        go.SetActive(true);

        var ui = BindRow(go.transform);
        rows.Add(ui);
        return ui;
    }

    private void OnEnable()
    {
        if (!rowsReady && scroll != null)
        {
            BindPodium();
            SetupRows();
        }

        if (!rowsReady && listText == null)
            Debug.LogWarning("[LeaderboardView] Не найден ни список с подиумом, ни List Text — таблица не сможет ничего показать.");

        YG2.onGetLeaderboard += OnData;
        Loc.Changed += Render;
        Render();
    }

    private void OnDisable()
    {
        YG2.onGetLeaderboard -= OnData;
        Loc.Changed -= Render;
    }

    public void Request()
    {
        if (!YG2.isSDKEnabled) return;

        waiting = true;
        waitingSince = Time.unscaledTime;
        Render();

        YG2.GetLeaderboard(nameLB, quantityTop, quantityAround, "nonePhoto");
    }

    private void OnData(LBData data)
    {
        if (data.technoName != nameLB) return;

        last = data;
        hasData = true;
        waiting = false;
        Render();
    }

    public void SetDemo(bool value)
    {
        value = value && Debug.isDebugBuild;
        if (demoMode == value) return;

        demoMode = value;
        Render();
    }

    private void Update()
    {
        if (waiting && Time.unscaledTime - waitingSince > 8f)
        {
            waiting = false;
            Render();
        }
    }


    private void Render()
    {
        if (rowsReady) RenderRows();
        else if (listText != null) RenderText();
    }

    private static string FormatScore(long value)
    {
        return value < 1000000 ? value.ToString() : NumFormat.Short(value);
    }

    private void RenderRows()
    {
        var entries = new List<Entry>();
        var podiumText = new string[3];
        string message = null;

        if (demoMode && Debug.isDebugBuild) BuildDemo(entries, podiumText);
        else if (hasData && last.players != null && last.players.Length > 0) BuildFromData(entries, podiumText);
        else message = Loc.T(waiting ? "lb_loading" : "lb_no_data");

        ApplyRows(entries, podiumText, message);
    }

    private void BuildFromData(List<Entry> entries, string[] podiumText)
    {
        string myId = YG2.player.id;

        foreach (var p in last.players)
        {
            bool me = p.uniqueID == myId;
            string shown = DisplayName(p.name, me, p.rank);

            if (p.rank >= 1 && p.rank <= 3)
            {
                string label = shown + "\n" + FormatScore(p.score);
                podiumText[p.rank - 1] = me ? "<color=" + youColor + ">" + label + "</color>" : label;
            }
            else if (p.rank >= 4)
            {
                entries.Add(new Entry { rank = p.rank, name = shown, score = p.score, me = me });
            }
        }
    }

    private void BuildDemo(List<Entry> entries, string[] podiumText)
    {
        string[] names = { "Барсик", "Мурка", "TapPro", "KlickMaster", "GameBro", "Лунтик", "", "Nika", "Fox", "Kira", "Tomas", "Alex" };
        long[] scores = { 2450000, 1900000, 1320500, 845300, 312000, 150670, 124900, 99800, 50800, 24000, 12000, 5080 };
        const int myRank = 7;

        for (int i = 0; i < names.Length; i++)
        {
            int rank = i + 1;
            bool me = rank == myRank;
            string shown = DisplayName(names[i], me, rank);

            if (rank <= 3)
            {
                string label = shown + "\n" + FormatScore(scores[i]);
                podiumText[rank - 1] = me ? "<color=" + youColor + ">" + label + "</color>" : label;
            }
            else
            {
                entries.Add(new Entry { rank = rank, name = shown, score = scores[i], me = me });
            }
        }
    }

    private void ApplyRows(List<Entry> entries, string[] podiumText, string message)
    {
        for (int i = 0; i < 3; i++)
            UiBind.SetText(podiumLabels[i], podiumText[i] ?? "");

        int count = Mathf.Min(entries.Count, maxRows);
        bool showMessage = message != null;
        int needed = showMessage ? 1 : count;

        while (rows.Count < needed) CreateRow();

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            bool active = i < needed;

            if (row.go.activeSelf != active) row.go.SetActive(active);
            if (!active) continue;

            if (showMessage)
            {
                UiBind.SetText(row.rank, "");
                UiBind.SetText(row.name, message);
                UiBind.SetText(row.score, "");
                if (row.bg != null) row.bg.color = row.baseColor;
            }
            else
            {
                var e = entries[i];
                UiBind.SetText(row.rank, e.rank.ToString());
                UiBind.SetText(row.name, e.name);
                UiBind.SetText(row.score, FormatScore(e.score));
                if (row.bg != null) row.bg.color = e.me ? youTint : row.baseColor;
            }

            if (!useLayout) PlaceRow(row, i);
        }

        if (!useLayout)
        {
            float total = needed * rowHeight + Mathf.Max(0, needed - 1) * rowSpacing + 8f;
            content.sizeDelta = new Vector2(content.sizeDelta.x, total);
        }
    }

    private void PlaceRow(RowUI row, int index)
    {
        var rt = row.rt;
        if (rt == null) return;

        rt.anchorMin = new Vector2(tmplAnchorX.x, 1f);
        rt.anchorMax = new Vector2(tmplAnchorX.y, 1f);
        rt.pivot = new Vector2(tmplPivotX, 1f);
        rt.sizeDelta = new Vector2(tmplWidth, rowHeight);
        rt.anchoredPosition = new Vector2(tmplPosX, -(4f + index * (rowHeight + rowSpacing)));
    }

    private void RenderText()
    {
        if (!hasData || last.players == null || last.players.Length == 0)
        {
            listText.text = Loc.T("lb_no_data");
            if (myPlaceText != null) myPlaceText.text = "";
            return;
        }

        var sb = new StringBuilder();
        int myRank = -1;
        int prevRank = 0;
        string myId = YG2.player.id;

        foreach (var p in last.players)
        {
            if (prevRank > 0 && p.rank - prevRank > 1) sb.AppendLine("...");
            prevRank = p.rank;

            bool me = p.uniqueID == myId;
            if (me) myRank = p.rank;

            string line = p.rank + ". " + DisplayName(p.name, me, p.rank) + "   " + p.score;
            if (me) line = "<color=" + youColor + ">" + line + "</color>";

            sb.AppendLine(line);
        }

        listText.text = sb.ToString();

        if (myPlaceText != null)
            myPlaceText.text = myRank > 0
                ? Loc.T("lb_your_place") + " " + myRank
                : Loc.T("lb_not_ranked");
    }

    private static string DisplayName(string name, bool me, int rank)
    {
        if (string.IsNullOrWhiteSpace(name) || name == InfoYG.ANONYMOUS)
            return me ? Loc.T("lb_you") : Loc.T("lb_player") + " " + rank;


        return name.Replace("<", "").Replace(">", "");
    }
}