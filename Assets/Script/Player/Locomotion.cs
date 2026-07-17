using System.Globalization;
using System.Security.Claims;
using Unity.Android.Gradle.Manifest;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;

public class Locomotion : MonoBehaviour
{
    [SerializeField] private FoxholeAimSystem foxholeAimSystem;
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 1.5f;
    [SerializeField] private float runSpeed = 3f;
    [SerializeField] private float speedSmoothTime = 0.1f;
    [SerializeField] private float turnSmoothTime = 0.1f;


    private float speedSmoothVelocity;
    public float currentSpeed;
    private float turnSmoothVelocity;


    [Header("Gravity")]
    [SerializeField] private float gravity = -12f;
    private float velocityY;

    [Header("Components")]
    [SerializeField] private Animator animator;
    [SerializeField] private CharacterController characterController;

    // Movement direction
    private Vector3 moveDirection = Vector3.zero;
    private Vector2 inputDir;

    // State
    public bool isAim = false;


    private void Update()
    {
        if (Input.GetKey(KeyCode.Mouse1))
        {
            isAim = true;
        }
        else
        {
            isAim = false;
        }
        MovementCalculationUpdate();
        Movement();
    }
    private void Movement()
    {
        if (isAim == false)
        {
            NormalMovement();
        }
        else
        {
            Strafing();
        }
    }
    private void NormalMovement()
    {

        if (inputDir != Vector2.zero)
        {
            float targetRotation = Mathf.Atan2(inputDir.x, inputDir.y) * Mathf.Rad2Deg + Camera.main.transform.eulerAngles.y;
            transform.eulerAngles = Vector3.up * Mathf.SmoothDampAngle(transform.eulerAngles.y, targetRotation, ref turnSmoothVelocity, turnSmoothTime);
        }

        Vector3 velocity = transform.forward * currentSpeed + Vector3.up * velocityY;
        characterController.Move(velocity * Time.deltaTime);


        float animationSpeedPercent = ((Input.GetKey(KeyCode.LeftShift)) ? currentSpeed / runSpeed : currentSpeed / walkSpeed * .5f);
        animator.SetFloat("speedPercent", animationSpeedPercent, speedSmoothTime, Time.deltaTime);
        animator.SetBool("IsStrifing", false);
    }
    private void Strafing()
    {
        float targetSpeed = (walkSpeed - 1) * inputDir.magnitude;
        currentSpeed = Mathf.SmoothDamp(currentSpeed, targetSpeed, ref speedSmoothVelocity, speedSmoothTime);

        Vector3 moveDirection = new Vector3(inputDir.x, 0f, inputDir.y) * currentSpeed + Vector3.up * velocityY;
        characterController.Move(moveDirection * Time.deltaTime);
        Aiming(foxholeAimSystem);

        animator.SetBool("IsStrifing", true);
        Animating();

    }
    private void Animating()
    {
        moveDirection = new Vector3(inputDir.x, 0, inputDir.y);

        if (moveDirection.magnitude > 1.0f)
        {
            moveDirection = moveDirection.normalized;
        }

        moveDirection = transform.InverseTransformDirection(moveDirection);


        animator.SetFloat("speedPercent", moveDirection.x, 0.05f, Time.deltaTime);
        animator.SetFloat("YAxis", moveDirection.z, 0.05f, Time.deltaTime);
    }
    private void MovementCalculationUpdate()
    {


        inputDir.x = Input.GetAxis("Horizontal");
        inputDir.y = Input.GetAxis("Vertical");

        if (inputDir.magnitude > 1f) { 
            inputDir = inputDir.normalized;
        }

        float targetSpeed = ((Input.GetKey(KeyCode.LeftShift)) ? runSpeed : walkSpeed) * inputDir.magnitude;

        if (isAim)
        {
            targetSpeed = walkSpeed * inputDir.magnitude;
        }
        currentSpeed = Mathf.SmoothDamp(currentSpeed, targetSpeed, ref speedSmoothVelocity, speedSmoothTime);

        velocityY += Time.deltaTime * gravity;

        if (characterController.isGrounded)
        {
            velocityY = 0f;
        }

    }
    public void Aiming(FoxholeAimSystem foxholeAimSystem)
    {
        if (foxholeAimSystem == null || !foxholeAimSystem.IsAimActive())
            return;

        // Get the crosshair position
        Vector3 crosshairPos = foxholeAimSystem.GetCrosshairPosition();
        Vector3 playerPos = transform.position;

        // Calculate direction from player to crosshair (ignore Y axis)
        Vector3 direction = new Vector3(
            crosshairPos.x - playerPos.x,
            0,
            crosshairPos.z - playerPos.z
        );

        // Only rotate if we have a valid direction
        if (direction.magnitude > 0.01f)
        {
            // Calculate target angle
            float targetRotation = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

            // Smoothly rotate
            float currentAngle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetRotation,
                ref turnSmoothVelocity,
                turnSmoothTime
            );

            transform.eulerAngles = Vector3.up * currentAngle;
        }

    }

}
