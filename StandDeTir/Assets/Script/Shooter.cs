using UnityEngine;

/// <summary>
/// Attach to the Main Camera. Left click = raycast shot from the center of the screen.
/// </summary>
public class Shooter : MonoBehaviour
{
    [SerializeField] private float range = 50f;
    [SerializeField] private LayerMask shootMask = ~0; // everything by default

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            Shoot();
    }

    private void Shoot()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, range, shootMask))
        {
            // GetComponentInParent works even if the collider is on a child object
            TargetMover target = hit.collider.GetComponentInParent<TargetMover>();
            if (target != null)
                target.Hit();
        }

        Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 1f);
    }
}