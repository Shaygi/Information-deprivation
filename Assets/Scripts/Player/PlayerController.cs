
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.0f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private Transform cameraTransform;

    private CharacterController characterController;
    private PlayerInputActions inputActions;

    private Vector2 moveInput;
    private Vector2 lookInput;

    private float verticalVelocity;
    private float cameraPitch;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        inputActions = new PlayerInputActions();

        if (cameraTransform == null)
        {
            Debug.LogError(
                "PlayerController: Camera Transform wurde nicht zugewiesen.",
                this
            );
        }
    }

    private void OnEnable()
    {
        if (inputActions == null)
            return;

        inputActions.Player.Move.performed += OnMove;
        inputActions.Player.Move.canceled += OnMove;

        inputActions.Player.Look.performed += OnLook;
        inputActions.Player.Look.canceled += OnLook;

        inputActions.Player.Enable();

        ResetInputState();
    }

    private void OnDisable()
    {
        if (inputActions == null)
            return;

        inputActions.Player.Move.performed -= OnMove;
        inputActions.Player.Move.canceled -= OnMove;

        inputActions.Player.Look.performed -= OnLook;
        inputActions.Player.Look.canceled -= OnLook;

        inputActions.Player.Disable();

        ResetInputState();
        verticalVelocity = 0f;
    }

    private void OnDestroy()
    {
        inputActions?.Dispose();
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    private void OnLook(InputAction.CallbackContext context)
    {
        lookInput = context.ReadValue<Vector2>();
    }

    private void Start()
    {
        LockCursor();
    }

    private void Update()
    {
        if (!enabled || !gameObject.activeInHierarchy)
            return;

        if (cameraTransform == null || characterController == null)
            return;

        HandleLook();
        HandleMovement();
    }

    private void HandleLook()
    {
        float mouseX = lookInput.x * mouseSensitivity;
        float mouseY = lookInput.y * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch -= mouseY;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -89f,
            89f
        );

        cameraTransform.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector3 movement =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        movement = Vector3.ClampMagnitude(movement, 1f);

        if (characterController.isGrounded)
        {
            verticalVelocity = -0.5f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        movement.y = verticalVelocity;

        characterController.Move(
            movement * moveSpeed * Time.deltaTime
        );
    }

    public void ResetMovementState()
    {
        ResetInputState();

        verticalVelocity = 0f;

        if (characterController != null)
        {
            characterController.enabled = false;
            characterController.enabled = true;
        }
    }

    private void ResetInputState()
    {
        moveInput = Vector2.zero;
        lookInput = Vector2.zero;
    }

    public void ResetLookRotation(Quaternion playerRotation)
    {
        transform.rotation = playerRotation;

        cameraPitch = 0f;

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.identity;
        }

        ResetInputState();
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
