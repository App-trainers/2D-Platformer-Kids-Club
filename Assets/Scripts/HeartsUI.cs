using System.Collections;
using UnityEngine;

// The row of hearts under the coins text. PlayerHealth creates it when the level starts.
// The picture is Assets/Resources/Heart.png: replace that file to change the look.
public class HeartsUI : MonoBehaviour
{
    const float Size = 48f;
    const float Gap = 6f;
    static readonly Vector2 TopLeft = new Vector2(24f, -72f); // from the top left of the screen
    static readonly Color LostColor = new Color(0.25f, 0.2f, 0.2f, 0.5f);

    UnityEngine.UI.RawImage[] hearts;
    int shown;

    public static HeartsUI Create(int count)
    {
        Canvas canvas = CoinManager.Instance != null && CoinManager.Instance.coinsText != null
            ? CoinManager.Instance.coinsText.canvas
            : FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[HeartsUI] No Canvas in the scene, so the hearts are not shown.");
            return null;
        }

        var go = new GameObject("Hearts", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.rootCanvas.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = TopLeft;
        rt.sizeDelta = new Vector2(count * (Size + Gap) - Gap, Size);

        var ui = go.AddComponent<HeartsUI>();
        ui.Build(count);
        return ui;
    }

    void Build(int count)
    {
        var picture = Resources.Load<Texture2D>("Heart");
        hearts = new UnityEngine.UI.RawImage[count];
        shown = count;

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Heart " + (i + 1), typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(Size, Size);
            rt.anchoredPosition = new Vector2(Size * 0.5f + i * (Size + Gap), 0f);

            hearts[i] = go.GetComponent<UnityEngine.UI.RawImage>();
            hearts[i].texture = picture;
            hearts[i].raycastTarget = false;
        }
    }

    // Shows this many full hearts. The ones just lost pop and turn dark.
    public void Show(int count)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (i >= count && i < shown) StartCoroutine(LoseHeart(hearts[i]));
        }
        shown = count;
    }

    static IEnumerator LoseHeart(UnityEngine.UI.RawImage heart)
    {
        const float duration = 0.35f;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float t = time / duration;
            heart.color = Color.Lerp(Color.white, LostColor, t);
            heart.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        heart.color = LostColor;
        heart.rectTransform.localScale = Vector3.one;
    }
}
