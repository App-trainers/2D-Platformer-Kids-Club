using TMPro;
using UnityEngine;

// Keeps the coin count and shows it on the UI text.
// Put this on the coins text object (Canvas > Text (TMP)).
public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    public TMP_Text coinsText;
    public string prefix = "Coins: ";

    public int Coins { get; private set; }

    void Awake()
    {
        Instance = this;
        if (coinsText == null) coinsText = GetComponent<TMP_Text>();
        UpdateText();
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        UpdateText();
    }

    void UpdateText()
    {
        if (coinsText != null) coinsText.text = prefix + Coins;
    }
}
