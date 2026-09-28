using UnityEngine;
using UnityEngine.InputSystem;

public enum WorldState
{
    UpperWorld,
    LowerWorld
}

public class Player : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private PlayerInput playerInput;

    [Header("Upper World Movement")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private float fallMultiplier = .5f;
    [SerializeField] private float normalGravity = 6f;
    [SerializeField] private float fallGravity = 12f;
    [SerializeField] private float jumpGravity = 2f;

    [Header("Lower World Movement")]
    [SerializeField] private float flySpeed = 8f;
    [SerializeField] private float flyAcceleration = 25f;
    [SerializeField] private float flyGravity = 0f;

    [Header("World State")]
    [SerializeField] private WorldState startingWorld = WorldState.UpperWorld;
    [Tooltip("Layers the player collides with while in each world")]
    [SerializeField] private LayerMask upperWorldLayers;
    [SerializeField] private LayerMask lowerWorldLayers;
    [Tooltip("Where the lower world sits relative to the upper one. (0,0) = worlds overlap, no teleport.")]
    [SerializeField] private Vector2 lowerWorldOffset = new Vector2(0f, -20f);
    [SerializeField] private float switchCooldown = 0.3f;
    [SerializeField] private float switchCheckRadius = 0.3f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;
    private bool isGrounded;

    [Header("Variables")]
    private Vector2 inputVector;
    private bool jumpPressed;
    private bool jumpReleased;
    private int faceDirection = 1;
    private float lastSwitchTime = -Mathf.Infinity;

    public WorldState CurrentWorld { get; private set; }


    private void Start()
    {
        rb.gravityScale = normalGravity;
    }
    private void Update()
    {
        Flip();
    }

    private void FixedUpdate()
    {
        if (CurrentWorld == WorldState.UpperWorld)
        {
            ApplyVariableGravity();
            CheckGrounded();
            HandleMovement();
            HandleJump();
        }
        else
        {
            HandleLowerWorldMovement();
        }
    }

    private void HandleMovement()
    {
        rb.linearVelocity = new Vector2(inputVector.x * speed, rb.linearVelocity.y);
    }

    private void HandleJump()
    {
        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpPressed = false;
            jumpReleased = false;
        }
        else if (jumpReleased && rb.linearVelocity.y > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * fallMultiplier);
            jumpReleased = false;
        }
    }

    private void HandleLowerWorldMovement()
    {
        Vector2 targetVelocity = inputVector * flySpeed;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, targetVelocity, flyAcceleration * Time.fixedDeltaTime);
    }

    private void SetWorld(WorldState newWorld)
    {
        CurrentWorld = newWorld;

        LayerMask other = (newWorld == WorldState.UpperWorld) ? upperWorldLayers : lowerWorldLayers;
        rb.excludeLayers = other;
        if (newWorld == WorldState.UpperWorld)
        {
            rb.gravityScale = normalGravity;
        }
        else
        {
            rb.gravityScale = flyGravity;
            isGrounded = false;
        }

        jumpPressed = false;
        jumpReleased = false;
    }

    private void SwitchWorld()
    {
        if (Time.time - lastSwitchTime < switchCooldown) return;
        WorldState newWorld = CurrentWorld == WorldState.UpperWorld ? WorldState.LowerWorld : WorldState.UpperWorld;
        Vector2 offset = newWorld == WorldState.UpperWorld ? -lowerWorldOffset : lowerWorldOffset;
        Vector2 newPosition = rb.position + offset;
        LayerMask targetLayers = newWorld == WorldState.UpperWorld ? upperWorldLayers : lowerWorldLayers;
        if (Physics2D.OverlapCircle(newPosition, switchCheckRadius, targetLayers))
            return;

        lastSwitchTime = Time.time;
        rb.position = newPosition;
        transform.position = newPosition;

        if (newWorld == WorldState.UpperWorld)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

        SetWorld(newWorld);
    }

    private void OnMove(InputValue value)
    {
        inputVector = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && isGrounded)
        {
            jumpPressed = true;
            jumpReleased = false;
        }
        else
        {
            if (rb.linearVelocity.y > 0)
            {
                jumpReleased = true;
            }
        }
    }

    private void OnSwitchWorld(InputValue value)
    {
        if (value.isPressed) SwitchWorld();
    }


    private void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void ApplyVariableGravity()
    {
        if (rb.linearVelocity.y < -0.1f)
        {
            rb.gravityScale = fallGravity;
        }
        else if (rb.linearVelocity.y > 0.1f)
        {
            rb.gravityScale = jumpGravity;
        }
        else
        {
            rb.gravityScale = normalGravity;
        }
    }

    void Flip()
    {
        if (inputVector.x > 0.1f)
        {
            faceDirection = 1;
        }
        else if (inputVector.x < -0.1f)
        {
            faceDirection = -1;
        }
        transform.localScale = new Vector3(faceDirection, 1, 1);
    }

}
