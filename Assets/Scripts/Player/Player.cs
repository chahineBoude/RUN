using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour
{
    // State Machine
    public PlayerState currentState;
    public PlayerUpperWorldIdleState upperIdleState;
    public PlayerUpperWorldMoveState upperMoveState;
    public PlayerWallSlideState wallSlideState;
    public PlayerWallJumpState wallJumpState;
    public PlayerHurtState hurtState;
    public PlayerDeathState deathState;

    [Header("Components")]
    public Rigidbody2D rb;
    public PlayerInput playerInput;
    public Animator animator;
    public Transform groundCheck;
    public Health health;
    public SpriteRenderer spriteRenderer;

    [Header("Upper World Movement")]
    public float speed = 5f;
    public float jumpForce = 10f;
    public float fallMultiplier = .5f;
    public float normalGravity = 6f;
    public float fallGravity = 12f;
    public float jumpGravity = 2f;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;


    [Header("Lower World Movement")]
    public float flySpeed = 8f;
    public float flyAcceleration = 25f;
    public float flyGravity = 0f;

    [Header("World State")]
    public LayerMask upperWorldLayers;
    public LayerMask lowerWorldLayers;
    public LayerMask upperGroundLayer;
    public LayerMask lowerGroundLayer;
    public float switchCooldown = 0.3f;

    [Header("Wall Check")]
    public Transform wallCheck;
    public float wallCheckRadius = 0.2f;
    public LayerMask upperWallLayer;
    public LayerMask lowerWallLayer;
    public bool isTouchingWall;

    [Header("Wall Jump")]
    public Vector2 wallJumpForce = new Vector2(5f, 1f);
    public float wallJumpDuration = 0.2f;

    [HideInInspector] public bool isGrounded;
    [HideInInspector] public Vector2 inputVector;
    [HideInInspector] public bool jumpPressed;
    [HideInInspector] public bool jumpReleased;
    [HideInInspector] public int faceDirection = 1;
    [HideInInspector] public bool hasKey = false;
    [HideInInspector] public SwitchPoint currentSwitchPoint;

    private float lastSwitchTime = -Mathf.Infinity;
    public bool isUpperWorld = true;
    public float GravityDirection => isUpperWorld ? 1f : -1f;
    private CinemachineCamera cinemachineCam;
    private Coroutine invincibilityCoroutine;
    public float iFrameDuration = 1f;
    public float deathFadeDuration = 1.5f;
    public bool IsControlLocked { get; private set; }


    private void Awake()
    {
        upperIdleState = new PlayerUpperWorldIdleState(this);
        upperMoveState = new PlayerUpperWorldMoveState(this);
        wallSlideState = new PlayerWallSlideState(this);
        wallJumpState = new PlayerWallJumpState(this);
        hurtState = new PlayerHurtState(this);
        deathState = new PlayerDeathState(this);
        health = GetComponent<Health>();
    }

    private void Start()
    {
        rb.gravityScale = normalGravity * GravityDirection;
        cinemachineCam = FindAnyObjectByType<CinemachineCamera>();
        ChangeState(upperIdleState);
    }

    private void Update()
    {
        CheckGrounded();
        CheckForWalls();
        Flip();
        currentState?.Update();
        HandleAnimations();
    }

    private void FixedUpdate()
    {
        currentState?.FixedUpdate();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamaged += TakeDamage;
            health.OnDeath += Die;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDamaged -= TakeDamage;
            health.OnDeath -= Die;
        }
    }

    public void ChangeState(PlayerState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState?.Enter();
    }

    private void CheckGrounded()
    {
        LayerMask activeGroundLayer = isUpperWorld ? upperGroundLayer : lowerGroundLayer;
        if (activeGroundLayer.value == 0) activeGroundLayer = groundLayer;

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, activeGroundLayer);
    }

    public void ApplyVariableGravity()
    {
        float relativeVelY = rb.linearVelocity.y * GravityDirection;
        if (relativeVelY < -0.1f) rb.gravityScale = fallGravity * GravityDirection;
        else if (relativeVelY > 0.1f) rb.gravityScale = jumpGravity * GravityDirection;
        else rb.gravityScale = normalGravity * GravityDirection;
    }

    private void SwitchWorld()
    {
        if (currentState == deathState) return;
        if (currentSwitchPoint == null || Time.time - lastSwitchTime < switchCooldown) return;

        isUpperWorld = !isUpperWorld;

        Vector2 targetPos = currentSwitchPoint.teleportLocation.position;

        rb.position = targetPos;
        transform.position = targetPos;

        if (cinemachineCam != null) cinemachineCam.PreviousStateIsValid = false;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        rb.excludeLayers = isUpperWorld ? upperWorldLayers : lowerWorldLayers;
        rb.gravityScale = normalGravity * GravityDirection;

        isGrounded = false;
        jumpPressed = false;
        jumpReleased = false;
        isTouchingWall = false;

        Flip();
        ChangeState(upperIdleState);

        lastSwitchTime = Time.time;
    }

    private void Flip()
    {
        if (inputVector.x > 0.1f) faceDirection = 1;
        else if (inputVector.x < -0.1f) faceDirection = -1;
        transform.localScale = new Vector3(faceDirection, GravityDirection, 1);
    }

    void CheckForWalls()
    {
        LayerMask activeWallLayer = isUpperWorld ? upperWallLayer : lowerWallLayer;
        isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, wallCheckRadius, activeWallLayer);
    }

    void HandleAnimations()
    {
        animator.SetFloat("Move", Mathf.Abs(inputVector.x));
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetBool("IsJumping", !isGrounded);
        animator.SetFloat("yVelocity", rb.linearVelocity.y * GravityDirection);
    }

    public void SetControlLocked(bool locked)
    {
        if (!locked && currentState == deathState) return;
        if (IsControlLocked == locked) return;
        IsControlLocked = locked;
        if (locked)
        {
            inputVector = Vector2.zero;
            jumpPressed = false;
            jumpReleased = false;
        }
        else if (playerInput != null && playerInput.actions != null)
        {
            InputAction move = playerInput.actions.FindAction("Move");
            if (move != null) inputVector = move.ReadValue<Vector2>();
        }

    }

    // Input Handling
    private void OnMove(InputValue value)
    {
        if (IsControlLocked) return;
        inputVector = value.Get<Vector2>();
    }
    public void OnJump(InputValue value)
    {
        if (IsControlLocked) return;
        if (value.isPressed)
        {
            if (isGrounded || isTouchingWall)
            {
                jumpPressed = true;
                jumpReleased = false;
            }
        }
        else if (rb.linearVelocity.y * GravityDirection > 0) { jumpReleased = true; }
    }

    private void OnSwitchWorld(InputValue value)
    {
        if (IsControlLocked) return;
        if (value.isPressed) SwitchWorld();
    }
    private void OnInteract(InputValue value)
    {
        if (IsControlLocked || !value.isPressed) return;
        Collider2D[] colliders = Physics2D.OverlapCircleAll(rb.position, 1f);
        foreach (var collider in colliders)
        {
            if (collider.TryGetComponent(out Door door)) { door.TryOpen(this); break; }
            if (collider.TryGetComponent(out Mechanism mechanism)) { mechanism.Interact(this); break; }
        }
    }

    private void TakeDamage()
    {
        ChangeState(hurtState);
        if (invincibilityCoroutine != null) StopCoroutine(invincibilityCoroutine);
        invincibilityCoroutine = StartCoroutine(InvincibilityRoutine());
    }

    private void Die()
    {
        if (invincibilityCoroutine != null)
        {
            StopCoroutine(invincibilityCoroutine);
            invincibilityCoroutine = null;
        }
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        health.isInvincible = true;
        ChangeState(deathState);
        StartCoroutine(DeathSequence());
    }

    private System.Collections.IEnumerator InvincibilityRoutine()
    {
        float blinkInterval = 0.1f;
        health.isInvincible = true;
        float elapsed = 0f;

        while (elapsed < iFrameDuration)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = !spriteRenderer.enabled;
            }

            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
        health.isInvincible = false;
    }

    private System.Collections.IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(1f); // Temps pour l'animation de mort avant de commencer le fade out
        if (spriteRenderer != null)
        {
            float startAlpha = spriteRenderer.color.a;
            for (float t = 0; t < deathFadeDuration; t += Time.deltaTime)
            {
                float normalizedTime = t / deathFadeDuration;
                Color newColor = spriteRenderer.color;
                newColor.a = Mathf.Lerp(startAlpha, 0, normalizedTime);
                spriteRenderer.color = newColor;
                yield return null;
            }

            Color finalColor = spriteRenderer.color;
            finalColor.a = 0;
            spriteRenderer.color = finalColor;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name); // Recharge la scène actuelle après la mort en attente d'une game over screen
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(wallCheck.position, wallCheckRadius);
    }
}