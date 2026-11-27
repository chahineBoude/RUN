using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(LineRenderer))]
public class Enemy : MonoBehaviour
{
    private enum EnemyState { Roaming, Chasing }

    [Header("Target")]
    [SerializeField] private Player player;            // optional: found automatically if empty

    [Header("Chain settings")]
    public Transform tetherPoint;
    public float chainLength = 5f;

    [Header("Vision")]
    public float visionRange = 7f;
    public Vector2 eyeOffset = Vector2.zero;
    public bool requireLineOfSight = false;
    public LayerMask obstacleLayers;                   // only used if requireLineOfSight is on (pick Ground layers only)
    public float loseSightTime = 3f;                   // seconds out of sight before giving up the chase
    public bool ignorePlayerInLowerWorld = true;

    [Header("Movement settings")]
    public float speed = 4f;
    public float chaseSpeedMultiplier = 1.3f;
    public float escapeSpeed = 10f;
    public Vector2 runAwayDirection = Vector2.right;
    public bool spriteFacesRight = true;

    [Header("Combat")]
    public int contactDamage = 1;

    [Header("Debug")]
    public bool debugLogs = true;

    private EnemyState state = EnemyState.Roaming;
    private bool isChained = true;
    private LineRenderer lineRenderer;
    private Rigidbody2D rb;

    private float roamTimer;
    private float roamDir;
    private Vector2 lastSeenPos;
    private float lastSeenTime;
    private bool warnedNoPlayer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        lineRenderer = GetComponent<LineRenderer>();

        if (tetherPoint == null)
        {
            Debug.LogWarning($"{name}: tetherPoint is not assigned. Using the spawn position as the tether.", this);
            GameObject tether = new GameObject(name + "_Tether");
            tether.transform.position = transform.position;
            tetherPoint = tether.transform;
        }

        // A reference to the prefab ASSET (not the scene object) would point at a player that never moves
        if (player != null && !player.gameObject.scene.IsValid())
        {
            Debug.LogWarning($"{name}: the Player field points at a prefab asset, not the scene object. Ignoring it and searching the scene instead.", this);
            player = null;
        }

        if (rb.bodyType == RigidbodyType2D.Static)
            Debug.LogError($"{name}: Rigidbody2D is Static, so the enemy can never move.", this);
        if (chainLength <= 0.5f)
            Debug.LogWarning($"{name}: chainLength is {chainLength}. The enemy is pinned to its tether.", this);
        if (visionRange <= 0f)
            Debug.LogWarning($"{name}: visionRange is {visionRange}. The enemy will never see the player.", this);
        if (((Vector2)transform.position - (Vector2)tetherPoint.position).magnitude > chainLength)
            Debug.LogWarning($"{name}: starts farther from its tether than chainLength, so it will be snapped back.", this);

        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;

        if (debugLogs)
            Debug.Log($"{name}: Enemy ready (tether '{tetherPoint.name}', chain {chainLength}, vision {visionRange}, body {rb.bodyType})", this);
    }

    private void FixedUpdate()
    {
        if (!isChained) return;

        if (player == null)
        {
            player = FindAnyObjectByType<Player>();
            if (player == null && !warnedNoPlayer)
            {
                warnedNoPlayer = true;
                Debug.LogWarning($"{name}: no Player found in the scene.", this);
            }
        }

        bool sees = player != null && CanSeePlayer();
        if (sees)
        {
            lastSeenPos = player.transform.position;
            lastSeenTime = Time.time;
        }

        switch (state)
        {
            case EnemyState.Roaming:
                if (sees) SetState(EnemyState.Chasing);
                else Roam();
                break;

            case EnemyState.Chasing:
                if (!sees && Time.time - lastSeenTime > loseSightTime) SetState(EnemyState.Roaming);
                else Chase();
                break;
        }

        ClampToChain();
    }

    private void LateUpdate()
    {
        if (isChained) UpdateChainVisual();
    }

    private void SetState(EnemyState newState)
    {
        if (state == newState) return;
        state = newState;

        if (newState == EnemyState.Roaming)
        {
            roamTimer = 0f; // pick a fresh roam action immediately
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (debugLogs) Debug.Log($"{name}: {newState}", this);
    }

    // ---------- Vision ----------

    private bool CanSeePlayer()
    {
        if (ignorePlayerInLowerWorld && !player.isUpperWorld) return false;

        Vector2 eye = rb.position + eyeOffset;
        Vector2 target = player.transform.position;

        if ((target - eye).sqrMagnitude > visionRange * visionRange) return false;

        if (requireLineOfSight && Physics2D.Linecast(eye, target, obstacleLayers).collider != null)
            return false;

        return true;
    }

    // ---------- Roaming ----------

    private void Roam()
    {
        roamTimer -= Time.fixedDeltaTime;
        if (roamTimer <= 0f)
        {
            roamTimer = Random.Range(1f, 2.5f);
            int choice = Random.Range(0, 3);
            roamDir = choice == 0 ? 0f : (choice == 1 ? -1f : 1f); // idle, left, or right
        }

        // Turn around at the end of the chain
        if (AtChainEnd(roamDir)) roamDir = -roamDir;

        rb.linearVelocity = new Vector2(roamDir * speed, rb.linearVelocity.y);
        Face(roamDir);
    }

    // ---------- Chasing ----------

    private void Chase()
    {
        float dx = lastSeenPos.x - rb.position.x;
        float dir = Mathf.Abs(dx) < 0.1f ? 0f : Mathf.Sign(dx);

        // Pull against the chain, don't push into it
        if (AtChainEnd(dir)) dir = 0f;

        rb.linearVelocity = new Vector2(dir * speed * chaseSpeedMultiplier, rb.linearVelocity.y);
        Face(dir);
    }

    // ---------- Chain ----------

    // How far left/right of the tether the enemy can be at its current height
    private float HorizontalReach()
    {
        float dy = rb.position.y - tetherPoint.position.y;
        return Mathf.Sqrt(Mathf.Max(0f, chainLength * chainLength - dy * dy));
    }

    private bool AtChainEnd(float dir)
    {
        if (dir == 0f) return false;
        float offsetX = rb.position.x - tetherPoint.position.x;
        return Mathf.Sign(offsetX) == dir && Mathf.Abs(offsetX) >= HorizontalReach() - 0.15f;
    }

    private void ClampToChain()
    {
        Vector2 tetherPos = tetherPoint.position;
        Vector2 offset = rb.position - tetherPos;

        if (offset.sqrMagnitude > chainLength * chainLength)
        {
            Vector2 outward = offset.normalized;
            rb.position = tetherPos + outward * chainLength;

            float outwardSpeed = Vector2.Dot(rb.linearVelocity, outward);
            if (outwardSpeed > 0f)
                rb.linearVelocity -= outward * outwardSpeed;
        }
    }

    private void UpdateChainVisual()
    {
        lineRenderer.SetPosition(0, tetherPoint.position);
        lineRenderer.SetPosition(1, transform.position);
    }

    private void Face(float dir)
    {
        if (Mathf.Abs(dir) < 0.01f) return;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * Mathf.Sign(dir) * (spriteFacesRight ? 1f : -1f);
        transform.localScale = s;
    }

    public void BreakChain()
    {
        if (!isChained) return;

        isChained = false;
        lineRenderer.enabled = false;
        StartCoroutine(RunawaySequence());
    }

    private IEnumerator RunawaySequence()
    {
        rb.linearVelocity = new Vector2(0, 5f);
        yield return new WaitForSeconds(0.5f);

        gameObject.layer = LayerMask.NameToLayer("Default");
        rb.linearVelocity = new Vector2(runAwayDirection.x * escapeSpeed, rb.linearVelocity.y);

        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }

    // ---------- Damage ----------

    private void OnCollisionEnter2D(Collision2D collision) => TryDamage(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryDamage(collision);

    private void TryDamage(Collision2D collision)
    {
        if (!isChained) return;

        if (collision.gameObject.TryGetComponent(out Player p) && p.health != null)
            p.health.ChangeHealth(-contactDamage); // Health ignores the hit while invincible
    }

    // ---------- Editor helpers ----------

    private void OnDrawGizmosSelected()
    {
        Vector3 tetherPos = tetherPoint != null ? tetherPoint.position : transform.position;

        Gizmos.color = Color.yellow;                 // chain reach
        Gizmos.DrawWireSphere(tetherPos, chainLength);

        Gizmos.color = Color.red;                    // vision
        Gizmos.DrawWireSphere(transform.position + (Vector3)eyeOffset, visionRange);
    }
}