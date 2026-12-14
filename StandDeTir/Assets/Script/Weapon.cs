using UnityEngine;

/// <summary>
/// First-person weapon.
/// Attach to a "WeaponHolder" object that is a child of the player camera.
/// The weapon model (and later the hands) go inside the holder.
/// Left click = shoot, right click (hold) = aim down sights.
/// </summary>
public class Weapon : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to use Camera.main")]
    [SerializeField] private Camera playerCamera;

    [Header("Shooting")]
    [SerializeField] private float range = 50f;
    [Tooltip("Shots per second")]
    [SerializeField] private float fireRate = 4f;
    [Tooltip("Hold the button to keep shooting")]
    [SerializeField] private bool automatic = false;
    [Tooltip("If true, the player must hold right click to be able to shoot")]
    [SerializeField] private bool requireAimToShoot = false;
    [SerializeField] private LayerMask shootMask = ~0; // everything by default

    [Header("Weapon position (local to the camera)")]
    [SerializeField] private Vector3 hipPosition = new Vector3(0.25f, -0.25f, 0.5f);
    [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.15f, 0.4f);
    [SerializeField] private float aimSpeed = 12f;

    [Header("Aim zoom")]
    [Tooltip("Camera FOV multiplier while aiming (lower = more zoom)")]
    [SerializeField] private float aimFovMultiplier = 0.75f;

    [Header("Recoil")]
    [Tooltip("How far the weapon is pushed back on each shot (meters)")]
    [SerializeField] private float recoilKickback = 0.05f;
    [Tooltip("How much the weapon tilts up on each shot (degrees)")]
    [SerializeField] private float recoilRotation = 4f;
    [SerializeField] private float recoilRecovery = 15f;

    public bool IsAiming { get; private set; }

    private float normalFov;
    private float nextShotTime;
    private float recoil;           // 1 right after a shot, decays to 0
    private Vector3 currentPosition;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        normalFov = playerCamera.fieldOfView;
        currentPosition = hipPosition;
        transform.localPosition = hipPosition;
    }

    private void Update()
    {
        IsAiming = Input.GetMouseButton(1);

        HandleShooting();
        UpdateWeaponTransform();
        UpdateFov();
    }

    private void HandleShooting()
    {
        bool wantsToShoot = automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (!wantsToShoot) return;
        if (Time.time < nextShotTime) return;
        if (requireAimToShoot && !IsAiming) return;

        nextShotTime = Time.time + 1f / fireRate;
        Shoot();
    }

    private void Shoot()
    {
        // The ray starts at the center of the screen so it matches the crosshair
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, range, shootMask))
        {
            // GetComponentInParent works even if the collider is on a child object
            TargetMover target = hit.collider.GetComponentInParent<TargetMover>();
            if (target != null)
                target.Hit();
        }

        Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 1f);

        recoil = 1f;
    }

    private void UpdateWeaponTransform()
    {
        // Smoothly move between hip and aim positions
        Vector3 targetPosition = IsAiming ? aimPosition : hipPosition;
        currentPosition = Vector3.Lerp(currentPosition, targetPosition, aimSpeed * Time.deltaTime);

        // Recoil decays back to zero
        recoil = Mathf.Lerp(recoil, 0f, recoilRecovery * Time.deltaTime);

        transform.localPosition = currentPosition + Vector3.back * (recoilKickback * recoil);
        transform.localRotation = Quaternion.Euler(-recoilRotation * recoil, 0f, 0f);
    }

    private void UpdateFov()
    {
        float targetFov = IsAiming ? normalFov * aimFovMultiplier : normalFov;
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, aimSpeed * Time.deltaTime);
    }

    // ---- Upgrades (public so they can be called from a UnityEvent, e.g. a slot machine reward) ----

    [Header("Upgrade limits")]
    [SerializeField] private float maxFireRate = 12f;

    /// <summary>Adds to the fire rate (shots per second), up to the maximum.</summary>
    public void IncreaseFireRate(float amount)
    {
        fireRate = Mathf.Min(fireRate + amount, maxFireRate);
    }

    /// <summary>Turns automatic fire on or off.</summary>
    public void SetAutomatic(bool value)
    {
        automatic = value;
    }

    /// <summary>Increases the zoom when aiming (0.1 = 10% more zoom).</summary>
    public void IncreaseAimZoom(float amount)
    {
        aimFovMultiplier = Mathf.Clamp(aimFovMultiplier - amount, 0.2f, 1f);
    }

    /// <summary>Reduces the recoil (0.3 = 30% less recoil).</summary>
    public void ReduceRecoil(float factor)
    {
        float multiplier = 1f - Mathf.Clamp01(factor);
        recoilKickback *= multiplier;
        recoilRotation *= multiplier;
    }
}