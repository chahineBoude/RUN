using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    // test Discord webhook
    // State Machine
    public PlayerState currentState;
    public PlayerUpperWorldIdleState upperIdleState;
    public PlayerUpperWorldMoveState upperMoveState;
    public PlayerLowerWorldState lowerWorldState;
    public PlayerWallSlideState wallSlideState;
    public PlayerWallJumpState wallJumpState;

    [Header("Components")]
    public Rigidbody2D rb;
    public PlayerInput playerInput;
    public Animator animator;
    public Transform groundCheck;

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
    public float raycastSearchDistance = 20f;
    public float lowerWorldSpawnDepth = 1.5f;
    public float switchCooldown = 0.3f;

    [Header("Wall Check")]
    public Transform wallCheck;
    public float wallCheckRadius = 0.2f;
    public LayerMask wallLayer;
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

    private float lastSwitchTime = -Mathf.Infinity;
    public bool isUpperWorld = true;

    private void Awake()
    {
        upperIdleState = new PlayerUpperWorldIdleState(this);
        upperMoveState = new PlayerUpperWorldMoveState(this);
        lowerWorldState = new PlayerLowerWorldState(this);
        wallSlideState = new PlayerWallSlideState(this);
        wallJumpState = new PlayerWallJumpState(this);
    }

    private void Start()
    {
        rb.gravityScale = normalGravity;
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

    public void ChangeState(PlayerState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState?.Enter();
    }

    private void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    public void ApplyVariableGravity()
    {
        if (rb.linearVelocity.y < -0.1f) rb.gravityScale = fallGravity;
        else if (rb.linearVelocity.y > 0.1f) rb.gravityScale = jumpGravity;
        else rb.gravityScale = normalGravity;
    }

    private void SwitchWorld()
    {
        if (Time.time - lastSwitchTime < switchCooldown) return;

        isUpperWorld = !isUpperWorld;
        Vector2 targetPos = GetDynamicWorldOffset(isUpperWorld);
        rb.position = targetPos;
        transform.position = targetPos;

        if (isUpperWorld)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.excludeLayers = upperWorldLayers;
            ChangeState(upperIdleState);
        }
        else
        {
            rb.excludeLayers = lowerWorldLayers;
            ChangeState(lowerWorldState);
        }

        lastSwitchTime = Time.time;
    }

    private Vector2 GetDynamicWorldOffset(bool isSwitchingToUpperWorld)
    {
        // Existing raycast logic remains exactly the same here
        if (isSwitchingToUpperWorld)
        {
            Vector2 rayStart = new Vector2(rb.position.x, rb.position.y + raycastSearchDistance);
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, raycastSearchDistance * 2f, upperGroundLayer);
            if (hit.collider != null)
            {
                float playerHeightOffset = rb.position.y - groundCheck.position.y;
                return new Vector2(rb.position.x, hit.point.y + playerHeightOffset);
            }
        }
        else
        {
            Vector2 rayStart = new Vector2(rb.position.x, rb.position.y - raycastSearchDistance);
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.up, raycastSearchDistance * 2, upperGroundLayer);
            if (hit.collider != null) return new Vector2(rb.position.x, hit.point.y - lowerWorldSpawnDepth);
        }
        return rb.position;
    }

    private void Flip()
    {
        if (inputVector.x > 0.1f) faceDirection = 1;
        else if (inputVector.x < -0.1f) faceDirection = -1;
        transform.localScale = new Vector3(faceDirection, 1, 1);
    }

    void CheckForWalls()
    {
        isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, wallCheckRadius, wallLayer);
    }
    
    void HandleAnimations()
    {
        animator.SetFloat("Move", Mathf.Abs(inputVector.x));
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetBool("IsJumping", !isGrounded);
        animator.SetFloat("yVelocity", rb.linearVelocity.y);
    }

    // Input Handling
    private void OnMove(InputValue value) { inputVector = value.Get<Vector2>();}
    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            if (isGrounded || isTouchingWall)
            {
                jumpPressed = true;
                jumpReleased = false;
            }
        }
        else if (rb.linearVelocity.y > 0) { jumpReleased = true; }
    }

    private void OnSwitchWorld(InputValue value) { if (value.isPressed) SwitchWorld(); }
    private void OnInteract(InputValue value)
    {
        if (!value.isPressed) return;
        Collider2D[] colliders = Physics2D.OverlapCircleAll(rb.position, 1f);
        foreach (var collider in colliders)
        {
            if (collider.TryGetComponent(out Door door)) { door.TryOpen(this); break; }
        }
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(wallCheck.position, wallCheckRadius);
    }
}