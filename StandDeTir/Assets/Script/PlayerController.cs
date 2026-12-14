using UnityEngine;

/// <summary>
/// ZQSD (AZERTY) movement + mouse look.
/// Attach to a "Player" object with a CharacterController,
/// with the Main Camera as a child (at eye height, ~1.6 m).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private float verticalRotation;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Look();
        Move();

        // Escape unlocks the mouse during testing
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        verticalRotation = Mathf.Clamp(verticalRotation - mouseY, -80f, 80f);
        playerCamera.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    private void Move()
    {
        // KeyCodes are based on the physical key position (QWERTY names).
        // KeyCode.W/A/S/D are the keys labeled Z/Q/S/D on an AZERTY keyboard,
        // so this works for both AZERTY (ZQSD) and QWERTY (WASD) players.
        // Arrow keys also work.
        float x = 0f, z = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) z += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) z -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;

        Vector3 direction = (transform.right * x + transform.forward * z).normalized;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 movement = direction * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(movement * Time.deltaTime);
    }
}