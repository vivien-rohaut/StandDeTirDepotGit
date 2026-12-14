using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One possible prize of the slot machine.
/// The effect is configured in the Inspector through the On Win event.
/// </summary>
[Serializable]
public class SlotReward
{
    public string displayName = "Reward";
    [Tooltip("Higher weight = more likely to be drawn")]
    public float weight = 1f;
    [Tooltip("If true, this reward can only be won once (it is then removed from the pool)")]
    public bool oneTimeOnly = true;
    [Tooltip("What happens when the reward is won")]
    public UnityEvent onWin;

    [NonSerialized] public bool won;
}

/// <summary>
/// Slot machine: the player pays coins, the machine spins and gives a random reward.
/// Each spin costs a bit more than the previous one.
/// </summary>
public class SlotMachine : MonoBehaviour, IInteractable
{
    [Header("Rewards")]
    [SerializeField] private SlotReward[] rewards;

    [Header("Cost")]
    [SerializeField] private int spinCost = 50;
    [Tooltip("Added to the cost after every spin")]
    [SerializeField] private int costIncreasePerSpin = 25;

    [Header("Spin")]
    [SerializeField] private float spinDuration = 2f;
    [SerializeField] private float resultDisplayTime = 2f;
    [Tooltip("Text on the machine screen (3D TextMeshPro or UI text)")]
    [SerializeField] private TMP_Text screenText;

    private int currentCost;
    private bool isSpinning;
    private Coroutine messageRoutine;

    private void Awake()
    {
        currentCost = spinCost;
    }

    private void Start()
    {
        ShowIdle();
    }

    // ---- IInteractable ----

    public string GetPrompt()
    {
        if (isSpinning) return "";
        if (!HasRewardsLeft()) return "Out of order";
        return $"[E] Spin ({currentCost} coins)";
    }

    public void Interact()
    {
        if (isSpinning || !HasRewardsLeft()) return;

        if (ScoreManager.Instance == null || !ScoreManager.Instance.TrySpend(currentCost))
        {
            ShowMessage("Not enough coins!", 1.5f);
            return;
        }

        currentCost += costIncreasePerSpin;
        StartCoroutine(SpinRoutine());
    }

    // ---- Spin logic ----

    private IEnumerator SpinRoutine()
    {
        isSpinning = true;
        if (messageRoutine != null) StopCoroutine(messageRoutine);

        SlotReward result = PickReward();

        // Cycle through reward names, slowing down over time
        float elapsed = 0f;
        float interval = 0.08f;
        while (elapsed < spinDuration)
        {
            SetScreen(rewards[UnityEngine.Random.Range(0, rewards.Length)].displayName);
            yield return new WaitForSeconds(interval);
            elapsed += interval;
            interval *= 1.08f;
        }

        if (result != null)
        {
            result.won = true;
            SetScreen($"YOU WON!\n{result.displayName}");
            result.onWin?.Invoke();
        }

        yield return new WaitForSeconds(resultDisplayTime);

        isSpinning = false;
        ShowIdle();
    }

    private SlotReward PickReward()
    {
        float totalWeight = 0f;
        foreach (SlotReward reward in rewards)
            if (IsAvailable(reward)) totalWeight += reward.weight;

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        SlotReward lastAvailable = null;

        foreach (SlotReward reward in rewards)
        {
            if (!IsAvailable(reward)) continue;

            lastAvailable = reward;
            roll -= reward.weight;
            if (roll <= 0f) return reward;
        }

        return lastAvailable;
    }

    private bool IsAvailable(SlotReward reward)
    {
        return reward.weight > 0f && !(reward.oneTimeOnly && reward.won);
    }

    private bool HasRewardsLeft()
    {
        foreach (SlotReward reward in rewards)
            if (IsAvailable(reward)) return true;

        return false;
    }

    // ---- Screen ----

    private void ShowIdle()
    {
        SetScreen(HasRewardsLeft() ? $"SLOT MACHINE\n{currentCost} coins" : "OUT OF ORDER");
    }

    private void ShowMessage(string message, float duration)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(message, duration));
    }

    private IEnumerator MessageRoutine(string message, float duration)
    {
        SetScreen(message);
        yield return new WaitForSeconds(duration);
        ShowIdle();
    }

    private void SetScreen(string text)
    {
        if (screenText != null)
            screenText.text = text;
    }
}