using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// A group of target prefabs unlocked at a given score.
/// </summary>
[Serializable]
public class TargetTier
{
    [Tooltip("Score needed to unlock this tier")]
    public int minScore;
    [Tooltip("Prefabs that can spawn while this is the highest unlocked tier")]
    public TargetMover[] prefabs;
}

/// <summary>
/// Spawns one target at each spawn point.
/// The prefab is picked randomly from the highest tier unlocked by the current score.
/// When a target is removed, a new one is spawned at the same point after a short delay.
/// </summary>
public class TargetSpawner : MonoBehaviour
{
    [Tooltip("Each spawn point is a lane. Its local X axis is the direction the target moves along.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Needs a tier with minScore = 0, otherwise nothing spawns at the start.")]
    [SerializeField] private TargetTier[] tiers;
    [SerializeField] private float respawnDelay = 0.5f;

    private void Start()
    {
        foreach (Transform point in spawnPoints)
            Spawn(point);
    }

    private void Spawn(Transform point)
    {
        TargetMover prefab = PickPrefab();
        if (prefab == null)
        {
            // Nothing available yet: try again later
            StartCoroutine(RespawnAfterDelay(point));
            return;
        }

        // Parent the target to the spawn point so it moves along the point's local X axis
        TargetMover target = Instantiate(prefab, point);
        target.transform.localPosition = Vector3.zero;
        target.transform.localRotation = Quaternion.identity;

        target.Removed += _ => StartCoroutine(RespawnAfterDelay(point));
    }

    private TargetMover PickPrefab()
    {
        // Tiers use the total coins ever earned, so spending coins never downgrades the targets
        int score = ScoreManager.Instance != null ? ScoreManager.Instance.TotalEarned : 0;

        // Find the highest tier unlocked by the current score
        TargetTier current = null;
        foreach (TargetTier tier in tiers)
        {
            if (score >= tier.minScore && (current == null || tier.minScore > current.minScore))
                current = tier;
        }

        if (current == null || current.prefabs == null || current.prefabs.Length == 0)
        {
            Debug.LogWarning("TargetSpawner: no tier with prefabs is unlocked for the current score.");
            return null;
        }

        return current.prefabs[UnityEngine.Random.Range(0, current.prefabs.Length)];
    }

    private IEnumerator RespawnAfterDelay(Transform point)
    {
        yield return new WaitForSeconds(respawnDelay);
        Spawn(point);
    }
}