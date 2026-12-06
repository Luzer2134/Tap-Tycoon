using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YG;

[Serializable]
public class SkinData
{
    public string id;          
    public string nameRu;
    public string nameEn;
    public int price = 500;
    [Tooltip("Номер слоя наложения: 0, 1, 2... В одном слое одновременно может быть надет один скин")]
    public int slot = 0;
    [Tooltip("Картинка, которая накладывается на кота (того же размера, что и кот, с прозрачным фоном)")]
    public Sprite sprite;
    [Tooltip("Маленькая иконка для списка. Если пусто — используется основная картинка")]
    public Sprite icon;
}


public class ShopSkins : MonoBehaviour
{
    public static ShopSkins Instance;

    [Header("Скины")]
    public SkinData[] skins;

    [Header("Наложение на кота: по одному Image на каждый слот (slot 0, 1, 2...)")]
    public Image[] overlays;

    [Header("Список в магазине")]
    public Transform container;    
    public SkinItemUI itemPrefab;

    [Header("ИЛИ: карточки, нарисованные в сцене вручную (в том же порядке, что и Skins)")]
    public SkinItemUI[] manualItems;

    private readonly List<SkinItemUI> items = new List<SkinItemUI>();
    private float refreshTimer = 0f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += OnDataLoaded;
        Loc.Changed += RefreshUI;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= OnDataLoaded;
        Loc.Changed -= RefreshUI;
    }

    private void Start()
    {
        BuildList();

        if (overlays != null)
            foreach (var img in overlays)
            {
                if (img == null) continue;
                img.raycastTarget = false; 
                img.enabled = false;      
            }

        if (YG2.isSDKEnabled) OnDataLoaded();
    }

    private bool wasVisible = false;


    private bool IsShopVisible()
    {
        foreach (var item in items)
            if (item != null && item.gameObject.activeInHierarchy) return true;
        return false;
    }

    private void Update()
    {
        bool visible = IsShopVisible();

  
        if (visible && !wasVisible)
        {
            refreshTimer = 0f;
            RefreshUI();
        }
        wasVisible = visible;

        if (!visible) return; 

        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer < 0.5f) return;
        refreshTimer = 0f;


        RefreshUI();
    }

    private static void SetText(TMPro.TextMeshProUGUI label, string value)
    {
        if (label != null && label.text != value) label.text = value;
    }

    private static void SetActiveIfChanged(GameObject go, bool value)
    {
        if (go != null && go.activeSelf != value) go.SetActive(value);
    }

    private void OnDataLoaded()
    {
        ApplyOverlays();
        RefreshUI();
    }


    private void BuildList()
    {
        if (skins == null || skins.Length == 0)
        {
            Debug.LogWarning("[ShopSkins] Список Skins пуст — заполните его в Inspector (размер 4 и данные каждого скина), иначе покупка не сработает.");
            return;
        }

        if (manualItems != null && manualItems.Length > 0)
        {
            if (manualItems.Length != skins.Length)
                Debug.LogWarning("[ShopSkins] Manual Items (" + manualItems.Length + ") и Skins (" + skins.Length + ") должны быть одинакового размера и в одном порядке.");

            for (int i = 0; i < manualItems.Length && i < skins.Length; i++)
            {
                int index = i;
                var card = manualItems[i];
                if (card == null || card.actionButton == null)
                    Debug.LogWarning("[ShopSkins] У карточки " + i + " не указан Action Button.");
                else
                    card.actionButton.onClick.AddListener(() => OnAction(index));
                items.Add(card);
            }
            return;
        }


        if (container == null || itemPrefab == null) return;

        for (int i = 0; i < skins.Length; i++)
        {
            var s = skins[i];
            var item = Instantiate(itemPrefab, container);

            if (item.icon != null) item.icon.sprite = s.icon != null ? s.icon : s.sprite;

            int index = i;
            if (item.actionButton != null)
                item.actionButton.onClick.AddListener(() => OnAction(index));

            items.Add(item);
        }
    }

    private void RefreshUI()
    {
        if (!YG2.isSDKEnabled || skins == null) return;

        long coins = ClickerGame.Instance != null ? ClickerGame.Instance.Coins : 0;

        for (int i = 0; i < items.Count && i < skins.Length; i++)
        {
            var s = skins[i];
            var item = items[i];
            if (item == null) continue;

            bool owned = IsOwned(s.id);
            bool equipped = IsEquipped(s.id);

            if (!string.IsNullOrEmpty(s.nameRu))
                SetText(item.nameText, Loc.Pick(s.nameRu, s.nameEn));

            SetText(item.priceText, item.pricePrefix + s.price);
            SetActiveIfChanged(item.priceRoot, !owned);
            SetActiveIfChanged(item.equippedMark, equipped);

            SetText(item.actionText, !owned ? Loc.T("buy") : (equipped ? Loc.T("unequip") : Loc.T("equip")));

            if (item.actionButton != null)
                item.actionButton.interactable = owned || coins >= s.price;
        }
    }

    private void OnAction(int index)
    {
        if (!YG2.isSDKEnabled) return;

        var s = skins[index];
        var d = YG2.saves;
        EnsureLists();

        if (!IsOwned(s.id))
        {
            if (ClickerGame.Instance == null || !ClickerGame.Instance.TrySpend(s.price)) return;

            d.ownedSkins.Add(s.id);
            GameStats.AddSkinBought();
            Equip(s); 
        }
        else if (IsEquipped(s.id))
        {
            d.equippedSkins.Remove(s.id);
        }
        else
        {
            Equip(s);
        }

        GameStats.MarkDirty();
        GameStats.Flush(true);

        ApplyOverlays();
        RefreshUI();
    }

    private void Equip(SkinData s)
    {
        var d = YG2.saves;
        d.equippedSkins.RemoveAll(id => SlotOf(id) == s.slot); 
        d.equippedSkins.Add(s.id);
    }


    private void ApplyOverlays()
    {
        if (!YG2.isSDKEnabled || overlays == null) return;
        EnsureLists();

        foreach (var img in overlays)
        {
            if (img == null) continue;
            img.sprite = null;
            img.enabled = false;
        }

        foreach (var id in YG2.saves.equippedSkins)
        {
            var s = Find(id);
            if (s == null || s.sprite == null) continue;
            if (s.slot < 0 || s.slot >= overlays.Length || overlays[s.slot] == null) continue;

            overlays[s.slot].sprite = s.sprite;
            overlays[s.slot].enabled = true;
        }
    }

    private void EnsureLists()
    {
        var d = YG2.saves;
        if (d.ownedSkins == null) d.ownedSkins = new List<string>();
        if (d.equippedSkins == null) d.equippedSkins = new List<string>();
    }

    private bool IsOwned(string id)
    {
        EnsureLists();
        return YG2.saves.ownedSkins.Contains(id);
    }

    private bool IsEquipped(string id)
    {
        EnsureLists();
        return YG2.saves.equippedSkins.Contains(id);
    }

    private SkinData Find(string id)
    {
        if (skins == null) return null;
        foreach (var s in skins) if (s.id == id) return s;
        return null;
    }

    private int SlotOf(string id)
    {
        var s = Find(id);
        return s != null ? s.slot : -1;
    }
}