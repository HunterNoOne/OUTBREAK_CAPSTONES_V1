using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private float gravity = -18f;

    [Networked] private float verticalVelocity { get; set; }

    private float localVerticalVelocity = 0f;
    private CharacterController characterController;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // Fallback khi chạy Offline / Local Scene không qua Fusion Runner
        if (Object == null || !Object.IsValid || Runner == null || !Runner.IsRunning)
        {
            HandleLocalMovement(Time.deltaTime);
        }
    }

    private void HandleLocalMovement(float dt)
    {
        Vector2 moveInput = Vector2.zero;
        bool jump = false;

        // Đọc input từ New Input System hoặc Legacy Input
        try
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1f;

                if (Keyboard.current.spaceKey.isPressed) jump = true;
            }
        }
        catch { }

        if (moveInput == Vector2.zero)
        {
            try
            {
                moveInput.x = Input.GetAxisRaw("Horizontal");
                moveInput.y = Input.GetAxisRaw("Vertical");
                if (Input.GetKey(KeyCode.Space)) jump = true;
            }
            catch { }
        }

        bool isGrounded = characterController != null ? characterController.isGrounded : (transform.position.y <= 1.05f);

        if (isGrounded && localVerticalVelocity < 0f)
        {
            localVerticalVelocity = -2f;
        }

        if (jump && isGrounded)
        {
            localVerticalVelocity = jumpForce;
        }

        localVerticalVelocity += gravity * dt;

        // Fall protection in offline / testing mode: If player falls below floor level, recover back onto floor
        if (transform.position.y < -5f)
        {
            localVerticalVelocity = 0f;
            if (characterController != null)
            {
                characterController.enabled = false;
                transform.position = new Vector3(transform.position.x, 1.05f, transform.position.z);
                characterController.enabled = true;
            }
            else
            {
                transform.position = new Vector3(transform.position.x, 1.05f, transform.position.z);
            }
        }

        float yaw = 0f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            yaw = cam.transform.eulerAngles.y;
        }

        Vector3 horizontalMove = Vector3.zero;
        if (moveInput.sqrMagnitude > 0.001f)
        {
            if (moveInput.sqrMagnitude > 1f)
                moveInput.Normalize();

            Quaternion cameraRotation = Quaternion.Euler(0f, yaw, 0f);
            horizontalMove = cameraRotation * new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;

            Vector3 lookDirection = new Vector3(horizontalMove.x, 0f, horizontalMove.z);
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * dt);
            }
        }

        Vector3 finalVelocity = horizontalMove + Vector3.up * localVerticalVelocity;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(finalVelocity * dt);
        }
        else
        {
            transform.position += finalVelocity * dt;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Runner.IsServer)
            return;

        if (!GetInput(out NetworkInputData inputData))
            return;

        bool isGrounded = characterController != null ? characterController.isGrounded : (transform.position.y <= 1.05f);

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // Slight downward pressure to keep character grounded on uneven surfaces
        }

        // Jump logic
        if (inputData.Jump && isGrounded)
        {
            verticalVelocity = jumpForce;
        }

        // Apply Gravity over time
        verticalVelocity += gravity * Runner.DeltaTime;

        // Horizontal Movement relative to camera Yaw
        Vector2 moveInput = inputData.Move;
        Vector3 horizontalMove = Vector3.zero;

        if (moveInput.sqrMagnitude > 0.001f)
        {
            if (moveInput.sqrMagnitude > 1f)
                moveInput.Normalize();

            // Calculate movement vector relative to Camera horizontal angle (Yaw)
            Quaternion cameraRotation = Quaternion.Euler(0f, inputData.Yaw, 0f);
            horizontalMove = cameraRotation * new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;

            // Smoothly rotate the character model to face the movement direction
            Vector3 lookDirection = new Vector3(horizontalMove.x, 0f, horizontalMove.z);
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Runner.DeltaTime);
            }
        }

        // Combined velocity
        Vector3 finalVelocity = horizontalMove + Vector3.up * verticalVelocity;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(finalVelocity * Runner.DeltaTime);
        }
        else
        {
            transform.position += finalVelocity * Runner.DeltaTime;
        }
    }
}

