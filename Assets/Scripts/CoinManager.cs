using System.Collections;
using TMPro;
using UnityEngine;

// Keeps the coin count and shows it on the UI text.
// Put this on the coins text object (Canvas > Text (TMP)).
// Collected coins fly from the level to the text; the number goes up when they arrive.
// The flight works in screen pixels, so the Canvas must be "Screen Space - Overlay".
public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    public TMP_Text coinsText;
    public string prefix = "Coins: ";

    [Header("Fly to text effect")]
    [Min(0.05f)] public float flyDuration = 0.6f;
    [Tooltip("How much the path curves, as a part of the distance to the text.")]
    public float arc = 0.25f;
    [Tooltip("Coin size when it reaches the text (1 = same size as in the level).")]
    public float endScale = 0.5f;
    [Tooltip("How much the text grows when a coin arrives.")]
    public float textPunch = 0.25f;
    [Min(0.05f)] public float punchDuration = 0.2f;

    public int Coins { get; private set; } // real count, updated right away

    int shownCoins; // count on the text, updated when the flying coin arrives
    Vector3 textScale = Vector3.one;
    Coroutine punch;

    void Awake()
    {
        Instance = this;
        if (coinsText == null) coinsText = GetComponent<TMP_Text>();
        if (coinsText != null) textScale = coinsText.rectTransform.localScale;

        if (!TryGetComponent(out CoinTextStyle style)) style = gameObject.AddComponent<CoinTextStyle>();
        style.Apply(coinsText);

        UpdateText();
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        Show(amount);
    }

    // Same as AddCoins, but a copy of the coin flies to the text first.
    public void AddCoins(int amount, SpriteRenderer coin)
    {
        Camera cam = Camera.main;
        if (coin == null || cam == null || coinsText == null || coinsText.canvas == null)
        {
            AddCoins(amount);
            return;
        }

        Coins += amount;
        StartCoroutine(Fly(amount, CreateFlyingCoin(coin, cam)));
    }

    // Makes a UI image that looks exactly like the coin, at the same place on the screen.
    RectTransform CreateFlyingCoin(SpriteRenderer coin, Camera cam)
    {
        Canvas canvas = coinsText.canvas.rootCanvas;
        var go = new GameObject("Flying Coin", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);

        var image = go.GetComponent<UnityEngine.UI.Image>();
        image.sprite = coin.sprite;
        image.color = coin.color;
        image.preserveAspect = true;
        image.raycastTarget = false;

        Bounds b = coin.bounds;
        Vector2 min = cam.WorldToScreenPoint(b.min);
        Vector2 max = cam.WorldToScreenPoint(b.max);
        rt.sizeDelta = (max - min) / canvas.scaleFactor;
        rt.position = (min + max) * 0.5f;
        return rt;
    }

    IEnumerator Fly(int amount, RectTransform coin)
    {
        Vector2 start = coin.position;

        for (float time = 0f; time < flyDuration; time += Time.deltaTime)
        {
            float t = time / flyDuration;
            float move = t * t * (3f - 2f * t); // slow start, slow end

            // Curved path (Bezier) from the coin to the text.
            Vector2 end = coinsText.rectTransform.TransformPoint(coinsText.textBounds.center);
            Vector2 path = end - start;
            Vector2 middle = (start + end) * 0.5f + new Vector2(path.y, -path.x) * arc;
            coin.position = Vector2.Lerp(Vector2.Lerp(start, middle, move), Vector2.Lerp(middle, end, move), move);

            // A small pop at the start, then shrink on the way.
            float pop = 0.3f * Mathf.Sin(Mathf.Clamp01(t / 0.4f) * Mathf.PI);
            coin.localScale = Vector3.one * (Mathf.Lerp(1f, endScale, move) + pop);
            yield return null;
        }

        Destroy(coin.gameObject);
        Show(amount);
        if (punch != null) StopCoroutine(punch);
        punch = StartCoroutine(PunchText());
    }

    IEnumerator PunchText()
    {
        for (float time = 0f; time < punchDuration; time += Time.deltaTime)
        {
            float grow = Mathf.Sin(time / punchDuration * Mathf.PI) * textPunch;
            coinsText.rectTransform.localScale = textScale * (1f + grow);
            yield return null;
        }
        coinsText.rectTransform.localScale = textScale;
        punch = null;
    }

    void Show(int amount)
    {
        shownCoins += amount;
        UpdateText();
    }

    void UpdateText()
    {
        if (coinsText != null) coinsText.text = prefix + shownCoins;
    }
}
