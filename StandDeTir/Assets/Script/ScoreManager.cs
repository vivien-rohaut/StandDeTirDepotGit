using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Keeps track of the player's coins.
/// - Coins: spendable balance (goes down when spending).
/// - TotalEarned: all coins ever earned (never goes down). Used for target tier progression.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [FormerlySerializedAs("scoreText")]
    [SerializeField] private TMP_Text coinsText;
    [Tooltip("Coins given at the start. Useful to test the slot machine quickly.")]
    [SerializeField] private int startingCoins = 0;

    public int Coins { get; private set; }
    public int TotalEarned { get; private set; }

    /// <summary>Raised whenever the coin balance changes.</summary>
    public event Action Changed;

    private void Awake()
    {
        Instance = this;
        Coins = startingCoins;
        TotalEarned = 0;
        UpdateUI();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        Coins += amount;
        TotalEarned += amount;
        UpdateUI();
    }

    /// <summary>Spends coins if the player has enough. Returns true on success.</summary>
    public bool TrySpend(int amount)
    {
        if (amount > Coins) return false;

        Coins -= amount;
        UpdateUI();
        return true;
    }

    private void UpdateUI()
    {
        if (coinsText != null)
            coinsText.text = $"Coins: {Coins}";

        Changed?.Invoke();
    }
}