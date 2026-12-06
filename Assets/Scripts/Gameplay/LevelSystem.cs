using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YG;

public class LevelSystem : MonoBehaviour
{
    public static LevelSystem Instance;

    [Header("UI")]
    public Image backgroundImage;
    public Image characterImage;
    public Image progressFill;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI levelText;

    [Header("Уровни")]
    public LevelData[] levels;

    private int currentLevel = 0;
    private bool ready = false;

    [System.Serializable]
    public class LevelData
    {
        public string name;
        public string nameEn;
        public Sprite background;
        public Sprite character;
        public int requiredUpgrades;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable() { YG2.onGetSDKData += LoadFromSave; Loc.Changed += OnLanguageChanged; }
    private void OnDisable() { YG2.onGetSDKData -= LoadFromSave; Loc.Changed -= OnLanguageChanged; }

    private void OnLanguageChanged() { if (ready) ApplyLevel(); }

    private void Start()
    {
        if (YG2.isSDKEnabled) LoadFromSave();
    }

    private bool HasLevels => levels != null && levels.Length > 0;

    private void LoadFromSave()
    {
        if (!HasLevels) return;

        currentLevel = Mathf.Clamp(YG2.saves.playerLevel, 0, levels.Length - 1);
        ready = true;

        ApplyLevel();
        UpdateUI();
    }

    public void OnUpgradeBought()
    {
        if (!ready) return;

        while (true)
        {
            int next = GetNextRequiredUpgrades();
            if (next < 0 || YG2.saves.upgradesBought < next) break;
            LevelUp();
        }

        UpdateUI();
    }

    private int GetNextRequiredUpgrades()
    {
        int nextIndex = currentLevel + 1;
        if (nextIndex >= levels.Length) return -1;
        return levels[nextIndex].requiredUpgrades;
    }

    private void LevelUp()
    {
        currentLevel++;
        YG2.saves.playerLevel = currentLevel;
        GameStats.MarkDirty();

        ApplyLevel();
        Debug.Log("[Level] Новый уровень: " + levels[currentLevel].name);
    }

    private void ApplyLevel()
    {
        var lvl = levels[currentLevel];

        if (backgroundImage != null && lvl.background != null)
            backgroundImage.sprite = lvl.background;

        if (characterImage != null && lvl.character != null)
            characterImage.sprite = lvl.character;

        if (levelText != null)
            levelText.text = Loc.Pick(lvl.name, lvl.nameEn);
    }

    private void UpdateUI()
    {
        if (!ready) return;

        int upgrades = YG2.saves.upgradesBought;
        int nextRequired = GetNextRequiredUpgrades();

        if (nextRequired == -1)
        {
            if (progressFill != null) progressFill.fillAmount = 1f;
            if (progressText != null) progressText.text = "MAX";
            return;
        }

        int prevRequired = currentLevel == 0 ? 0 : levels[currentLevel].requiredUpgrades;
        int progressInLevel = upgrades - prevRequired;
        int neededForNext = Mathf.Max(1, nextRequired - prevRequired);

        float percent = Mathf.Clamp01((float)progressInLevel / neededForNext);

        if (progressFill != null) progressFill.fillAmount = percent;
        if (progressText != null) progressText.text = progressInLevel + " / " + neededForNext;
    }
}