using Fusion;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private float gravity = -18f;

    [Networked] private float verticalVelocity { get; set; }

    private CharacterController characterController;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    public override void FixedUpdateNetwork()
    {
        
        if (!Runner.IsServer)
            return;

        if (!GetInput(out NetworkInputData inputData))
            return;

        bool isGrounded = characterController != null ? characterController.isGrounded : transform.position.y <= 0.05f;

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

