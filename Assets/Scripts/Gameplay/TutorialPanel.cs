using UnityEngine;
using UnityEngine.UI;
using YG;


public class TutorialPanel : MonoBehaviour
{
    public static TutorialPanel Instance;

    [Header("UI")]
    public GameObject panel;
    public Button openButton;   
    public Button closeButton; 

    [Header("Настройки")]
    public bool showOnFirstStart = true;


    public bool WillShowFirst =>
        showOnFirstStart && YG2.isSDKEnabled && !YG2.saves.tutorialSeen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() { YG2.onGetSDKData += CheckFirstStart; }
    private void OnDisable() { YG2.onGetSDKData -= CheckFirstStart; }

    private void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);

        if (panel != null) panel.SetActive(false);

        if (YG2.isSDKEnabled) CheckFirstStart();
    }

    private void CheckFirstStart()
    {
        if (panel == null || panel.activeSelf) return;
        if (WillShowFirst) Open();
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        Time.timeScale = 1f;

        if (YG2.isSDKEnabled)
        {
            YG2.saves.tutorialSeen = true;
            GameStats.MarkDirty();
        }


        if (DailyReward.Instance != null)
            DailyReward.Instance.CheckDaily();
    }
}
