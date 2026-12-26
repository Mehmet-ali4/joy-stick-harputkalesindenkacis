using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] Transform viewPivot;
    [SerializeField] Transform body;
    [SerializeField] float walkSpeed = 3.5f;
    [SerializeField] float runSpeed = 6f;
    [SerializeField] float crouchSpeed = 1.8f;
    [SerializeField] float crouchHeight = 1.15f;
    [SerializeField] float sensitivity = 0.12f;
    [SerializeField] float jumpHeight = 1.22f;
    [SerializeField] float lowStaminaJumpHeight = 0.82f;
    [SerializeField] float jumpGravity = -19.5f;
    [SerializeField] float coyoteTime = 0.10f;
    [SerializeField] float jumpBufferTime = 0.08f;
    [SerializeField] float jumpStaminaCost = 8f;
    [SerializeField] float jumpCooldown = 0.30f;

    CharacterController motor;
    HarputEscape gameRef;
    float standingHeight;
    float pitch;
    float verticalSpeed;
    bool mouseReady;
    float coyoteTimer;
    float jumpBufferTimer;
    float nextJumpAt;
    float airTime;
    bool wasGrounded = true;

    public float Stamina { get; private set; } = 100f;
    public CharacterController Motor => motor;
    public bool Sprinting { get; private set; }
    public bool Crouching { get; private set; }
    public bool MovingOnGround { get; private set; }
    public bool IsAirborne => !motor.isGrounded;
    public float VerticalSpeed => verticalSpeed;
    float recoverAt;
    float exhaustedUntil;

    public bool Spend(float cost, float delay)
    {
        if (Stamina < cost) return false;
        Stamina = Mathf.Max(0, Stamina - cost);
        recoverAt = Mathf.Max(recoverAt, Time.time + delay);
        if (Stamina <= 0) exhaustedUntil = Time.time + 1.2f;
        return true;
    }

    void LateUpdate()
    {
        if (!Sprinting && Time.time >= recoverAt)
            Stamina = Mathf.MoveTowards(Stamina, 100, 18 * Time.deltaTime);
    }

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        standingHeight = motor.height;
    }

    void Start()
    {
        gameRef = FindAnyObjectByType<HarputEscape>();
    }

    void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        mouseReady = false;
    }

    void OnApplicationFocus(bool focused) => mouseReady = false;

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        MovingOnGround = false;
        Sprinting = false;
        AudioManager.Instance?.SetFootsteps(false, false);
    }

    public void PlaceSafely(Vector3 point)
    {
        motor.enabled = false;
        transform.position = point;
        verticalSpeed = jumpBufferTimer = airTime = 0;
        motor.enabled = true;
    }

    public bool TriggerJumpForTest()
    {
        if (Time.timeScale <= 0f) return false;
        if (gameRef != null && (!gameRef.Playing || gameRef.Paused || gameRef.Speaking)) return false;
        if (Crouching || coyoteTimer <= 0f || Time.time < nextJumpAt) return false;
        ExecuteJump();
        return true;
    }

    void ExecuteJump()
    {
        float h;
        if (Stamina >= jumpStaminaCost)
        {
            Spend(jumpStaminaCost, 0.45f);
            h = jumpHeight;
        }
        else
        {
            Spend(Stamina, 0.45f);
            h = lowStaminaJumpHeight;
        }
        verticalSpeed = Mathf.Sqrt(-2f * jumpGravity * h);
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        nextJumpAt = Time.time + jumpCooldown;
        MovingOnGround = false;
        AudioManager.Instance?.SetFootsteps(false, false);
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        float dt = Time.deltaTime;
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked && mouseReady)
            {
                Vector2 delta = mouse.delta.ReadValue() * sensitivity;
                transform.Rotate(0f, delta.x, 0f);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                viewPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            mouseReady = locked;
        }

        coyoteTimer = motor.isGrounded ? coyoteTime : Mathf.Max(0f, coyoteTimer - dt);

        Sprinting = false;
        Crouching = false;
        Keyboard keys = Keyboard.current;
        Vector3 velocity = Vector3.zero;
        if (keys != null)
        {
            bool crouch = keys.ctrlKey.isPressed || (motor.height < standingHeight && !CanStand());
            Crouching = crouch;
            SetHeight(crouch ? crouchHeight : standingHeight);
            float x = keys.dKey.ReadValue() - keys.aKey.ReadValue();
            float z = keys.wKey.ReadValue() - keys.sKey.ReadValue();
            Sprinting = !crouch && keys.shiftKey.isPressed && (x != 0 || z != 0)
                && Time.time >= exhaustedUntil && Stamina > 0;
            if (Sprinting) Spend(Mathf.Min(Stamina, 22f * dt), 0);
            float speed = crouch ? crouchSpeed : Sprinting ? runSpeed : walkSpeed;
            velocity = Vector3.ClampMagnitude(transform.right * x + transform.forward * z, 1f) * speed;

            bool canJumpInput = gameRef == null || (gameRef.Playing && !gameRef.Paused && !gameRef.Speaking);
            if (canJumpInput && keys.spaceKey.wasPressedThisFrame)
                jumpBufferTimer = jumpBufferTime;
        }

        if (jumpBufferTimer > 0f)
        {
            if (jumpBufferTimer > 0f && coyoteTimer > 0f && !Crouching && Time.time >= nextJumpAt)
                ExecuteJump();
            else
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
        }

        if (motor.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;
        else
            verticalSpeed += jumpGravity * dt;

        velocity.y = verticalSpeed;
        Vector3 before = transform.position;
        CollisionFlags flags = motor.Move(velocity * dt);
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            verticalSpeed = 0f;

        if (!motor.isGrounded)
        {
            airTime += dt;
        }
        else
        {
            if (!wasGrounded && airTime > 0.14f)
                AudioManager.Instance?.PlayLand();
            airTime = 0f;
        }
        wasGrounded = motor.isGrounded;

        float inputPlanar = new Vector2(velocity.x, velocity.z).magnitude;
        float movedPlanar = dt > 0.0001f ? Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude / dt : 0f;
        MovingOnGround = motor.isGrounded && inputPlanar > 0.2f && movedPlanar > 0.2f;
        AudioManager.Instance?.SetFootsteps(MovingOnGround, Sprinting, Crouching);
    }

    bool CanStand()
    {
        // Player uses Ignore Raycast so the capsule query skips its own controller.
        Vector3 bottom = transform.position + Vector3.up * (motor.height - motor.radius);
        Vector3 top = transform.position + Vector3.up * (standingHeight - motor.radius);
        return !Physics.CheckCapsule(bottom, top, motor.radius - 0.01f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void SetHeight(float height)
    {
        if (!Mathf.Approximately(motor.height, height))
        {
            motor.height = height;
            motor.center = Vector3.up * (height * 0.5f);
            body.localPosition = motor.center;
            body.localScale = new Vector3(2f * motor.radius, height * 0.5f, 2f * motor.radius);
        }
        Vector3 target = Vector3.up * (height - 0.2f);
        viewPivot.localPosition = Vector3.MoveTowards(viewPivot.localPosition, target, 5f * Time.deltaTime);
    }
}
