using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using YG;


public class LeaderboardManager : MonoBehaviour
{
    [Header("Панель")]
    public GameObject panel;
    public Button openButton;    
    public Button closeButton;  

    [Header("Таблица")]
    public LeaderboardView view;

    [Tooltip("Запасное имя, если таблица не указана. Должно совпадать с названием в консоли")]
    public string nameLB = "totalCoins";

    [Header("Для гостей (не вошли в аккаунт)")]
    public GameObject loginHint;
    public Button loginButton;

    public enum ScoreSource
    {
        EarnedByPlaying,   
        AllCoinsEver       
    }

    [Header("Что считать в рейтинге")]
    public ScoreSource scoreSource = ScoreSource.EarnedByPlaying;

    [Header("Отправка и обновление")]
    [Tooltip("Как часто отправлять результат, сек")]
    public float submitInterval = 30f;
    [Tooltip("Как часто обновлять таблицу, пока панель открыта, сек")]
    public float refreshWhileOpen = 15f;

    private int lastSent = -1;
    private float submitTimer = 0f;
    private float openTimer = 0f;

    private LeaderboardYG pluginBoard;   

    private string BoardName
    {
        get
        {
            if (view != null && !string.IsNullOrEmpty(view.nameLB)) return view.nameLB;
            if (pluginBoard != null && !string.IsNullOrEmpty(pluginBoard.nameLB)) return pluginBoard.nameLB;
            return nameLB;
        }
    }

    private void OnEnable() { YG2.onGetSDKData += OnDataLoaded; }
    private void OnDisable() { YG2.onGetSDKData -= OnDataLoaded; }

    private void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (loginButton != null) loginButton.onClick.AddListener(() => YG2.OpenAuthDialog());

        if (panel != null) panel.SetActive(false);
        UpdateHint();

        SetupTable();
    }

   
    private void SetupTable()
    {
        if (view == null)
            view = FindAnyObjectByType<LeaderboardView>(FindObjectsInactive.Include);

        if (view != null)
        {
            if (view.listText == null)
                Debug.LogWarning("[Leaderboard] В LeaderboardView не указан List Text. Перетащите туда текст, в котором должна показываться таблица.");
            return;
        }

        var plugin = FindAnyObjectByType<LeaderboardYG>(FindObjectsInactive.Include);
        if (plugin != null && plugin.entriesText != null)
        {
            pluginBoard = plugin;
            plugin.updateLBMethod = LeaderboardYG.UpdateLBMethod.DoNotUpdate; 
            return;
        }

        
        if (plugin != null) plugin.enabled = false;

        if (panel != null)
        {
            var text = panel.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                var host = new GameObject("LeaderboardView");
                host.transform.SetParent(transform, false);
                host.SetActive(false);  

                var created = host.AddComponent<LeaderboardView>();
                created.nameLB = nameLB;
                created.listText = text;

                host.SetActive(true);
                view = created;
                return;
            }
        }

        Debug.LogWarning("[Leaderboard] Не нашёл, где показывать таблицу. Создайте на панели рейтинга обычный Text (UI → Legacy → Text) и запустите игру снова.");
    }

    private void Update()
    {
        submitTimer += Time.unscaledDeltaTime;
        if (submitTimer >= submitInterval)
        {
            submitTimer = 0f;
            Submit();
        }

        if (panel != null && panel.activeSelf)
        {
            openTimer += Time.unscaledDeltaTime;
            if (openTimer >= refreshWhileOpen)
            {
                openTimer = 0f;
                StartCoroutine(RefreshAfterSubmit());
            }
        }
    }

    private void OnApplicationPause(bool paused) { if (paused) Submit(); }

    private void OnDataLoaded()
    {
        UpdateHint();
        if (panel != null && panel.activeSelf) StartCoroutine(RefreshAfterSubmit());
    }

    private void UpdateHint()
    {
        if (loginHint != null)
            loginHint.SetActive(YG2.isSDKEnabled && !YG2.player.auth);
    }


    private bool Submit()
    {
        if (!YG2.isSDKEnabled || !YG2.player.auth) return false;

        long total = scoreSource == ScoreSource.AllCoinsEver
            ? YG2.saves.lifetimeCoins
            : YG2.saves.totalCoinsEarned;
        int score = (int)System.Math.Min(total, int.MaxValue);
        if (score <= 0 || score == lastSent) return false;

        lastSent = score;
        YG2.SetLeaderboard(BoardName, score);
        return true;
    }

    public void Open()
    {
        if (panel == null) return;

        panel.SetActive(true);
        Time.timeScale = 0f;
        openTimer = 0f;
        UpdateHint();
        StartCoroutine(RefreshAfterSubmit());
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        Time.timeScale = 1f;
    }

   
    private IEnumerator RefreshAfterSubmit()
    {
        bool sent = Submit();
        if (sent) yield return new WaitForSecondsRealtime(2f);

        if (panel != null && panel.activeSelf)
        {
            if (view != null) view.Request();
            else if (pluginBoard != null) pluginBoard.UpdateLB();
        }
    }
}
