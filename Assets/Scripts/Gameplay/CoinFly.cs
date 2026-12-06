using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class CoinFly : MonoBehaviour, IPointerDownHandler
{
    [Header("Монетка")]
    [Tooltip("Картинка монеты (та же, что на счётчике)")]
    public Sprite coinSprite;
    public Vector2 coinSize = new Vector2(60f, 60f);
    [Range(1, 8)] public int coinsPerTap = 2;
    [Tooltip("Максимум монет на экране одновременно. При частых тапах монет автоматически вылетает меньше")]
    public int maxActiveCoins = 14;

    [Header("Разлёт")]
    public float burstSpeed = 550f;
    public float gravity = 1900f;
    [Tooltip("Сколько живёт монета, если не летит к счётчику (сек)")]
    public float lifetime = 0.7f;

    [Header("Лететь к счётчику (необязательно)")]
    [Tooltip("Иконка монеты на счётчике. Если указать, монеты после разлёта улетают к ней")]
    public RectTransform target;
    public float flyToTargetAfter = 0.3f;
    public float flyToTargetTime = 0.45f;

    private class Coin
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float age;
        public bool flying;
        public Vector2 flyStart;
    }

    private readonly List<Coin> active = new List<Coin>();
    private readonly Queue<Coin> pool = new Queue<Coin>();

    private Canvas rootCanvas;
    private RectTransform canvasRect;
    private RectTransform coinLayer;  

    private void Awake()
    {
        var c = GetComponentInParent<Canvas>();
        if (c != null)
        {
            rootCanvas = c.rootCanvas;
            canvasRect = rootCanvas.GetComponent<RectTransform>();
            CreateCoinLayer();
        }
    }

    private void CreateCoinLayer()
    {
        var go = new GameObject("CoinLayer", typeof(RectTransform), typeof(Canvas));
        go.layer = rootCanvas.gameObject.layer;

        coinLayer = go.GetComponent<RectTransform>();
        coinLayer.SetParent(canvasRect, false);
        coinLayer.anchorMin = Vector2.zero;
        coinLayer.anchorMax = Vector2.one;
        coinLayer.offsetMin = Vector2.zero;
        coinLayer.offsetMax = Vector2.zero;

        var layerCanvas = go.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = rootCanvas.sortingOrder + 5; 
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        BurstAtScreenPoint(eventData.position);
    }


    public void BurstAtScreenPoint(Vector2 screenPos)
    {
        if (coinSprite == null || canvasRect == null) return;

        Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, cam, out Vector2 local))
            return;


        int count = active.Count > maxActiveCoins / 2 ? 1 : coinsPerTap;
        for (int i = 0; i < count; i++)
        {
            if (active.Count >= maxActiveCoins) break;
            Spawn(local);
        }
    }

    private void Spawn(Vector2 pos)
    {
        Coin coin = pool.Count > 0 ? pool.Dequeue() : CreateCoin();

        coin.age = 0f;
        coin.flying = false;
        coin.img.sprite = coinSprite;
        coin.img.color = Color.white;
        coin.rt.sizeDelta = coinSize;
        coin.rt.localScale = Vector3.one;
        coin.rt.localPosition = new Vector3(pos.x, pos.y, 0f);
        coin.rt.gameObject.SetActive(true);


        float angle = Random.Range(40f, 140f) * Mathf.Deg2Rad;
        float speed = burstSpeed * Random.Range(0.6f, 1f);
        coin.vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

        active.Add(coin);
    }

    private Coin CreateCoin()
    {
        var go = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(coinLayer != null ? coinLayer : canvasRect, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;

        return new Coin { rt = rt, img = img };
    }

    private void Update()
    {
        if (active.Count == 0) return;

        float dt = Time.unscaledDeltaTime;

        Vector2 targetPos = Vector2.zero;
        bool hasTarget = target != null && canvasRect != null;
        if (hasTarget)
        {
            Vector3 p = canvasRect.InverseTransformPoint(target.position);
            targetPos = new Vector2(p.x, p.y);
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            var c = active[i];
            c.age += dt;

            if (hasTarget && c.age >= flyToTargetAfter)
            {
                if (!c.flying)
                {
                    c.flying = true;
                    c.flyStart = c.rt.localPosition;
                }

                float t = Mathf.Clamp01((c.age - flyToTargetAfter) / flyToTargetTime);
                float eased = t * t; 
                Vector2 pos = Vector2.Lerp(c.flyStart, targetPos, eased);
                c.rt.localPosition = new Vector3(pos.x, pos.y, 0f);
                c.rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t);

                if (t >= 1f) Release(i);
                continue;
            }

            c.vel.y -= gravity * dt;
            Vector3 lp = c.rt.localPosition;
            lp.x += c.vel.x * dt;
            lp.y += c.vel.y * dt;
            c.rt.localPosition = lp;

            if (!hasTarget)
            {
                float a = 1f - Mathf.Clamp01(c.age / lifetime);
                c.img.color = new Color(1f, 1f, 1f, a);
                if (c.age >= lifetime) Release(i);
            }
        }
    }

    private void Release(int index)
    {
        var c = active[index];
        c.rt.gameObject.SetActive(false);
        active.RemoveAt(index);
        pool.Enqueue(c);
    }

    private void OnDisable()
    {
        for (int i = active.Count - 1; i >= 0; i--) Release(i);
    }
}