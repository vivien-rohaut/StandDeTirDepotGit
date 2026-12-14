using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to the root of a shooting stand that rises out of the ground.
/// Place the stand at its FINAL position in the scene: at the start of the game
/// it is moved underground, and Rise() brings it back up.
/// </summary>
public class StandRiser : MonoBehaviour
{
    [Tooltip("How far underground the stand is hidden at the start (meters). Must be taller than the stand.")]
    [SerializeField] private float hiddenDepth = 6f;
    [SerializeField] private float riseDuration = 3f;
    [Tooltip("Objects enabled once the stand has fully risen (for example the object holding the TargetSpawner)")]
    [SerializeField] private GameObject[] enableWhenRisen;

    private Vector3 finalPosition;
    private Vector3 hiddenPosition;
    private bool hasRisen;

    private void Awake()
    {
        finalPosition = transform.position;
        hiddenPosition = finalPosition + Vector3.down * hiddenDepth;
        transform.position = hiddenPosition;

        foreach (GameObject obj in enableWhenRisen)
            if (obj != null) obj.SetActive(false);
    }

    /// <summary>Makes the stand rise from the ground. Can be called from a UnityEvent.</summary>
    public void Rise()
    {
        if (hasRisen) return;
        hasRisen = true;
        StartCoroutine(RiseRoutine());
    }

    private IEnumerator RiseRoutine()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / riseDuration;
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(hiddenPosition, finalPosition, eased);
            yield return null;
        }

        transform.position = finalPosition;

        foreach (GameObject obj in enableWhenRisen)
            if (obj != null) obj.SetActive(true);
    }
}