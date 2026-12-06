#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Инструмент редактора: создаёт список из 7 карточек ежедневных миссий и подключает их к DailyMissions.
/// ВАЖНО: файл должен лежать в папке с именем Editor (например, Assets/Editor).
/// Как пользоваться: выделите в Hierarchy панель миссий и выберите меню Tools → Tap Tycoon → Create mission cards.
public static class MissionCardsBuilder
{
    private const int CardCount = 7;
    private const float CardHeight = 130f;

    [MenuItem("Tools/Tap Tycoon/Create mission cards")]
    public static void Build()
    {
        var panel = Selection.activeTransform as RectTransform;
        if (panel == null)
        {
            EditorUtility.DisplayDialog("Карточки миссий",
                "Сначала выделите в Hierarchy панель миссий (MissionPanel), потом запустите команду ещё раз.", "OK");
            return;
        }

        var missions = Object.FindAnyObjectByType<DailyMissions>();
        if (missions == null)
        {
            EditorUtility.DisplayDialog("Карточки миссий",
                "На сцене нет активного объекта со скриптом DailyMissions.", "OK");
            return;
        }

        // Проверяем, что в DailyMissions есть поле Items (оно есть только в новой версии скрипта)
        var so = new SerializedObject(missions);
        var itemsProp = so.FindProperty("items");
        if (itemsProp == null)
        {
            EditorUtility.DisplayDialog("Карточки миссий",
                "В скрипте DailyMissions нет поля Items. Скорее всего, в проекте старая версия DailyMissions.cs. " +
                "Замените её новой, подождите компиляцию и запустите команду ещё раз. Ничего не изменено.", "OK");
            return;
        }

        // Берём шрифт у счётчика монет: он точно поддерживает русские буквы
        TMP_FontAsset font = null;
        var game = Object.FindAnyObjectByType<ClickerGame>();
        if (game != null && game.coinsText != null) font = game.coinsText.font;

        // Если инструмент запускают повторно — заменяем старый список
        var old = panel.Find("MissionList");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Sprite ui = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var list = NewRect("MissionList", panel);
        Stretch(list);
        list.offsetMin = new Vector2(30f, 140f);    // отступы от краёв панели: снизу и слева
        list.offsetMax = new Vector2(-30f, -200f);  // справа и сверху (место под заголовок и крестик)

        var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var items = new MissionItemUI[CardCount];
        for (int i = 0; i < CardCount; i++)
            items[i] = BuildCard(list, i, ui, font);

        Undo.RegisterCreatedObjectUndo(list.gameObject, "Create mission cards");

        // Подключаем карточки к DailyMissions
        so.Update();
        itemsProp.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            itemsProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];

        var panelProp = so.FindProperty("missionsPanel");
        if (panelProp != null && panelProp.objectReferenceValue == null)
            panelProp.objectReferenceValue = panel.gameObject;

        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(missions.gameObject.scene);
        Selection.activeGameObject = list.gameObject;

        Debug.Log("[MissionCardsBuilder] Создано карточек: " + CardCount + ". Не забудьте сохранить сцену (Ctrl+S).");
    }

    private static MissionItemUI BuildCard(RectTransform parent, int index, Sprite ui, TMP_FontAsset font)
    {
        var card = NewRect("MissionCard" + (index + 1), parent);
        var bg = card.gameObject.AddComponent<Image>();
        bg.sprite = ui;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.12f, 0.12f, 0.20f, 0.95f);

        var le = card.gameObject.AddComponent<LayoutElement>();
        le.minHeight = CardHeight;
        le.preferredHeight = CardHeight;

        // Название
        var title = NewRect("Title", card);
        Place(title, 0.03f, 0.52f, 0.60f, 0.95f);
        var titleText = AddText(title, "Сделай 100 кликов", 34f, Color.white, TextAlignmentOptions.MidlineLeft, font);

        // Полоска прогресса
        var bar = NewRect("ProgressBar", card);
        Place(bar, 0.03f, 0.12f, 0.60f, 0.40f);
        var barImg = bar.gameObject.AddComponent<Image>();
        barImg.sprite = ui;
        barImg.type = Image.Type.Sliced;
        barImg.color = new Color(0f, 0f, 0f, 0.45f);

        var fill = NewRect("Fill", bar);
        Stretch(fill);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = ui;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0.47f;
        fillImg.color = new Color(1f, 0.78f, 0.2f, 1f);

        var progress = NewRect("ProgressText", bar);
        Stretch(progress);
        var progressText = AddText(progress, "47 / 100", 24f, Color.white, TextAlignmentOptions.Center, font);

        // Награда
        var reward = NewRect("Reward", card);
        Place(reward, 0.62f, 0.10f, 0.78f, 0.90f);
        var rewardText = AddText(reward, "+200", 36f, new Color(1f, 0.85f, 0.3f, 1f), TextAlignmentOptions.Center, font);

        // Кнопка «Забрать»
        var claim = NewRect("ClaimButton", card);
        Place(claim, 0.80f, 0.52f, 0.97f, 0.92f);
        var claimImg = claim.gameObject.AddComponent<Image>();
        claimImg.sprite = ui;
        claimImg.type = Image.Type.Sliced;
        claimImg.color = new Color(0.25f, 0.72f, 0.32f, 1f);
        var claimBtn = claim.gameObject.AddComponent<Button>();
        claimBtn.targetGraphic = claimImg;

        var claimLabelRect = NewRect("Label", claim);
        Stretch(claimLabelRect);
        var claimLabel = AddText(claimLabelRect, "Забрать", 26f, Color.white, TextAlignmentOptions.Center, font);

        // Кнопка «x2 за рекламу»
        var ad = NewRect("AdClaimButton", card);
        Place(ad, 0.80f, 0.08f, 0.97f, 0.48f);
        var adImg = ad.gameObject.AddComponent<Image>();
        adImg.sprite = ui;
        adImg.type = Image.Type.Sliced;
        adImg.color = new Color(0.95f, 0.60f, 0.15f, 1f);
        var adBtn = ad.gameObject.AddComponent<Button>();
        adBtn.targetGraphic = adImg;

        var adLabelRect = NewRect("Label", ad);
        Stretch(adLabelRect);
        AddText(adLabelRect, "x2", 26f, Color.white, TextAlignmentOptions.Center, font);

        // Подключаем всё к компоненту карточки
        var item = card.gameObject.AddComponent<MissionItemUI>();
        item.titleText = titleText;
        item.progressText = progressText;
        item.rewardText = rewardText;
        item.progressFill = fillImg;
        item.claimButton = claimBtn;
        item.claimText = claimLabel;
        item.adClaimButton = adBtn;
        return item;
    }

    // ---------- помощники ----------

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
    {
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI AddText(RectTransform rt, string text, float size, Color color,
        TextAlignmentOptions align, TMP_FontAsset font)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableAutoSizing = true;      // длинные русские названия сами уменьшатся
        t.fontSizeMin = size * 0.5f;
        t.fontSizeMax = size;
        t.raycastTarget = false;
        return t;
    }
}
#endif