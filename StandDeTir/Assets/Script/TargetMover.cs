using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// How the target moves vertically relative to its spawn point.
/// </summary>
public enum VerticalMode
{
    /// <summary>Oscillates above and below the spawn point.</summary>
    Centered,
    /// <summary>The spawn point is the top (e.g. inside the ceiling). The target comes down from it and goes back up into it.</summary>
    HangFromSpawn,
    /// <summary>The spawn point is the bottom (e.g. inside the floor or counter). The target rises from it and goes back down into it.</summary>
    RiseFromSpawn
}

/// <summary>
/// Moves the target back and forth along the local X axis (relative to its parent),
/// and optionally up and down along the local Y axis.
/// The spawn point itself never moves: the target only moves around/away from it.
/// When hit: stops, waits, then either sinks (Centered) or goes back into the spawn point
/// (HangFromSpawn / RiseFromSpawn), then notifies the spawner and destroys itself.
/// </summary>
public class TargetMover : MonoBehaviour
{
    [Header("Horizontal movement")]
    [Tooltip("Distance from the spawn point to each horizontal extremity (meters)")]
    [SerializeField] private float amplitude = 2f;
    [Tooltip("Horizontal speed (m/s)")]
    [SerializeField] private float speed = 2f;

    [Header("Vertical movement")]
    [Tooltip("Centered: moves above and below the spawn point.\n" +
             "HangFromSpawn: spawn point is the ceiling, the target comes down from it.\n" +
             "RiseFromSpawn: spawn point is the floor, the target rises from it.")]
    [SerializeField] private VerticalMode verticalMode = VerticalMode.Centered;
    [Tooltip("Max vertical distance from the spawn point (meters). 0 = no vertical movement.")]
    [SerializeField] private float amplitudeHigh = 0f;
    [Tooltip("Vertical speed (m/s)")]
    [SerializeField] private float verticalSpeed = 1f;
    [Tooltip("HangFromSpawn / RiseFromSpawn only: time the target stays hidden in the spawn point before coming out (seconds)")]
    [SerializeField] private float hiddenPause = 0.5f;
    [Tooltip("HangFromSpawn / RiseFromSpawn only: if false, the target comes out once, then stays fully out " +
             "and only moves horizontally. Amplitude High is then how far it hangs from the spawn point, " +
             "and Vertical Speed is the speed at which it comes out.")]
    [SerializeField] private bool oscillateVertically = true;

    [Header("Score")]
    [SerializeField] private int points = 10;

    [Header("Hit behavior")]
    [Tooltip("Time the target stays still after being hit (seconds)")]
    [SerializeField] private float hitDelay = 1f;
    [Tooltip("Speed at which the target sinks, or goes back into the spawn point (m/s)")]
    [SerializeField] private float sinkSpeed = 3f;
    [Tooltip("Centered mode only: how far the target sinks before being destroyed (meters)")]
    [SerializeField] private float sinkDistance = 2f;
    [SerializeField] private Color hitColor = Color.green;

    /// <summary>Raised right before this target is destroyed.</summary>
    public event Action<TargetMover> Removed;

    public bool IsHit { get; private set; }

    private Vector3 centerPosition;     // local position of the spawn point
    private float offset;               // current distance along local X
    private float direction;            // +1 = moving right, -1 = moving left
    private float verticalOffset;       // current distance along local Y
    private float verticalDirection;    // +1 = moving up, -1 = moving down
    private float verticalMin;
    private float verticalMax;
    private float pauseTimer;
    private Renderer[] renderers;
    private Collider[] colliders;

    // True when the spawn point is the vertical anchor (target hides inside it)
    private bool UsesAnchor => verticalMode != VerticalMode.Centered && amplitudeHigh > 0f;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
    }

    private void Start()
    {
        centerPosition = transform.localPosition;

        // Start on a random horizontal extremity, heading toward the opposite one
        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        offset = side * amplitude;
        direction = -side;

        SetupVertical();
        ApplyOffset();
    }

    private void SetupVertical()
    {
        switch (verticalMode)
        {
            case VerticalMode.Centered:
                verticalMin = -amplitudeHigh;
                verticalMax = amplitudeHigh;
                verticalOffset = UnityEngine.Random.Range(verticalMin, verticalMax);
                verticalDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                break;

            case VerticalMode.HangFromSpawn:
                verticalMin = -amplitudeHigh;
                verticalMax = 0f;
                verticalOffset = 0f;
                verticalDirection = -1f;
                break;

            case VerticalMode.RiseFromSpawn:
                verticalMin = 0f;
                verticalMax = amplitudeHigh;
                verticalOffset = 0f;
                verticalDirection = 1f;
                break;
        }

        // Start hidden in the spawn point for a moment
        if (UsesAnchor)
            pauseTimer = hiddenPause;
    }

    private void Update()
    {
        if (IsHit) return;

        // Horizontal
        offset += direction * speed * Time.deltaTime;
        if (Mathf.Abs(offset) >= amplitude)
        {
            offset = Mathf.Clamp(offset, -amplitude, amplitude);
            direction = -Mathf.Sign(offset);
        }

        // Vertical (only if enabled)
        if (amplitudeHigh > 0f)
            UpdateVertical();

        ApplyOffset();
    }

    private void UpdateVertical()
    {
        // Waiting hidden inside the spawn point
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        // Come out of the spawn point once, then stay fully out
        if (UsesAnchor && !oscillateVertically)
        {
            float extendedOffset = verticalMode == VerticalMode.HangFromSpawn ? verticalMin : verticalMax;
            verticalOffset = Mathf.MoveTowards(verticalOffset, extendedOffset, verticalSpeed * Time.deltaTime);
            return;
        }

        verticalOffset += verticalDirection * verticalSpeed * Time.deltaTime;

        if (verticalOffset >= verticalMax)
        {
            verticalOffset = verticalMax;
            verticalDirection = -1f;
        }
        else if (verticalOffset <= verticalMin)
        {
            verticalOffset = verticalMin;
            verticalDirection = 1f;
        }

        // Back inside the spawn point: hide for a moment before coming out again
        if (UsesAnchor && Mathf.Approximately(verticalOffset, 0f))
            pauseTimer = hiddenPause;
    }

    private void ApplyOffset()
    {
        transform.localPosition = centerPosition
            + Vector3.right * offset
            + Vector3.up * verticalOffset;
    }

    /// <summary>Called by the Weapon script when the target is hit.</summary>
    public void Hit()
    {
        if (IsHit) return;
        IsHit = true;

        // Disable colliders so bullets pass through the target
        foreach (Collider col in colliders)
            col.enabled = false;

        foreach (Renderer rend in renderers)
            rend.material.color = hitColor;

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.AddCoins(points);

        StartCoroutine(UsesAnchor ? RetractSequence() : SinkSequence());
    }

    /// <summary>Goes back into the spawn point (ceiling or floor), then disappears.</summary>
    private IEnumerator RetractSequence()
    {
        yield return new WaitForSeconds(hitDelay);

        while (!Mathf.Approximately(verticalOffset, 0f))
        {
            verticalOffset = Mathf.MoveTowards(verticalOffset, 0f, sinkSpeed * Time.deltaTime);
            ApplyOffset();
            yield return null;
        }

        Removed?.Invoke(this);
        Destroy(gameObject);
    }

    /// <summary>Sinks straight down in the world, then disappears.</summary>
    private IEnumerator SinkSequence()
    {
        yield return new WaitForSeconds(hitDelay);

        float sunk = 0f;
        while (sunk < sinkDistance)
        {
            float step = sinkSpeed * Time.deltaTime;
            transform.position += Vector3.down * step;
            sunk += step;
            yield return null;
        }

        Removed?.Invoke(this);
        Destroy(gameObject);
    }
}