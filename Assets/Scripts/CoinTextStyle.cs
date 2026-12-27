using TMPro;
using UnityEngine;

// The look of the coins text: gold like the coin, with a dark brown outline and shadow
// so it is easy to read over the sky and the desert.
// CoinManager adds this by itself. To change the values, add it to the coins text object yourself.
public class CoinTextStyle : MonoBehaviour
{
    // The outline and shadow are in this material (TextMesh Pro/Resources/Fonts & Materials).
    const string MaterialPath = "Fonts & Materials/LiberationSans SDF - Coins";

    [Header("Colors")]
    public Color topColor = new Color(1f, 0.95f, 0.4f);
    public Color bottomColor = new Color(1f, 0.7f, 0.12f);

    [Header("Text")]
    public float fontSize = 44f;

    public void Apply(TMP_Text text)
    {
        if (text == null) return;

        // The material only works with the font it was made for.
        var material = Resources.Load<Material>(MaterialPath);
        if (material != null && text.font != null && material.mainTexture == text.font.atlasTexture)
            text.fontSharedMaterial = material;

        text.color = Color.white; // the gradient is multiplied by this color
        text.enableVertexGradient = true;
        text.colorGradientPreset = null;
        text.colorGradient = new VertexGradient(topColor, topColor, bottomColor, bottomColor);

        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap; // big numbers stay on one line
    }
}
