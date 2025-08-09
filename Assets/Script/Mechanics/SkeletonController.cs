using UnityEngine;
using System.Collections;
using Platformer.Mechanics;

public class SkeletonController : MonoBehaviour
{
    [Header("Components")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Rigidbody2D rb2d;
    
    [Header("Movement")]
    public float moveSpeed = 2f;
    public float patrolDistance = 5f;
    public float detectionRange = 5f;
    public float attackRange = 1.5f;
    public LayerMask playerLayer;
    
    [Header("Boundaries")]
    [Tooltip("Use custom boundaries instead of auto-calculating from patrol distance")]
    public bool useCustomBoundaries = false;
    public float minXBoundary = -10f;
    public float maxXBoundary = 10f;
    
    [Header("Attack")]
    public float attackCooldown = 1.5f;
    public int attackDamage = 1;
    public Transform attackPoint;
    public float attackRadius = 0.5f;
    
    [Header("Health")]
    public int maxHealth = 3;
    private Health skeletonHealth;
    private int currentHealth; // Track health manually
    
    [Header("Hit Area")]
    [Tooltip("Area where the skeleton can be hit by player attacks")]
    public bool enableCustomHitArea = true;
    public float hitBoxWidth = 1.0f;
    public float hitBoxHeight = 1.5f;
    public Vector2 hitBoxOffset = new Vector2(0f, 0.5f);
    
    // References
    private Transform player;
    private PlayerController playerController;
    
    // State tracking
    private bool facingRight = true;
    private bool isAttacking = false;
    private float lastAttackTime = 0f;
    // Track animation states
    private bool isHurtAnimPlaying = false;
    private bool isDeadAnimPlaying = false;
    
    // Attack damage tracking - PREVENT DOUBLE DAMAGE
    private bool hasDealtDamageThisAttack = false;
    
    // Patrol variables
    private Vector2 startPosition;
    private Vector2 leftEdge;
    private Vector2 rightEdge;
    private bool movingRight = true;
    
    // Animation parameters
    private readonly string PARAM_IS_IDLE = "isIdle";
    private readonly string PARAM_IS_CHASING = "isChasing";
    private readonly string PARAM_IS_ATTACKING = "isAttacking";
    // Trigger parameters
    private readonly string TRIGGER_HURT = "hurt";
    private readonly string TRIGGER_DIE = "die";
    
    private void Start()
    {
        // Get component references if not assigned
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (rb2d == null) rb2d = GetComponent<Rigidbody2D>();
        
        // Setup health component
        skeletonHealth = GetComponent<Health>();
        if (skeletonHealth == null)
        {
            // Add health component if missing
            skeletonHealth = gameObject.AddComponent<Health>();
            skeletonHealth.maxHP = maxHealth;
            // Reset health to match maxHealth
            for (int i = 0; i < maxHealth; i++)
            {
                skeletonHealth.Increment();
            }
        }
        else
        {
            // Ensure health component has correct values
            skeletonHealth.maxHP = maxHealth;
            // Reset current HP
            for (int i = 0; i < maxHealth; i++)
            {
                skeletonHealth.Increment();
            }
        }
        
        // Sync internal health tracker
        currentHealth = maxHealth;
        
        Debug.Log($"Skeleton initialized with {currentHealth}/{maxHealth} health");
        
        // Find player
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player != null)
        {
            playerController = player.GetComponent<PlayerController>();
        }
        
        // Store starting position
        startPosition = transform.position;
        
        // Set patrol boundaries
        if (useCustomBoundaries)
        {
            // Use custom boundaries if enabled
            leftEdge = new Vector2(minXBoundary, startPosition.y);
            rightEdge = new Vector2(maxXBoundary, startPosition.y);
        }
        else
        {
            // Use patrol distance to calculate boundaries
            leftEdge = startPosition - new Vector2(patrolDistance, 0);
            rightEdge = startPosition + new Vector2(patrolDistance, 0);
        }
        
        Debug.Log($"Skeleton patrol boundaries: {leftEdge.x} to {rightEdge.x}");
        
        // Make sure we have an attack point
        if (attackPoint == null)
        {
            // Create attack point if not assigned
            GameObject attackPointObj = new GameObject("AttackPoint");
            attackPointObj.transform.parent = transform;
            attackPointObj.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            attackPoint = attackPointObj.transform;
        }
        
        // Configure player layer if not set
        if (playerLayer == 0)
        {
            if (player != null)
            {
                playerLayer = 1 << player.gameObject.layer;
                Debug.Log($"Setting playerLayer to {player.gameObject.layer}");
            }
            else
            {
                // Default to "Player" layer
                playerLayer = LayerMask.GetMask("Player");
                Debug.Log($"Setting playerLayer to Player layer mask");
            }
        }

        // Setup tag for player attack detection
        gameObject.tag = "Enemy";

        // Setup animator parameters
        SetupAnimator();
    }

    private void SetupAnimator()
    {
        if (animator != null)
        {
            // Check required parameters and add if not present
            CheckAndAddParameter(PARAM_IS_IDLE, AnimatorControllerParameterType.Bool);
            CheckAndAddParameter(PARAM_IS_CHASING, AnimatorControllerParameterType.Bool);
            CheckAndAddParameter(PARAM_IS_ATTACKING, AnimatorControllerParameterType.Bool);
            CheckAndAddParameter(TRIGGER_HURT, AnimatorControllerParameterType.Trigger);  
            CheckAndAddParameter(TRIGGER_DIE, AnimatorControllerParameterType.Trigger);
        }
    }

    private void CheckAndAddParameter(string paramName, AnimatorControllerParameterType paramType)
    {
        // For debugging purposes only
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName)
            {
                return; // Parameter already exists
            }
        }
        Debug.LogWarning($"Parameter {paramName} not found in Animator. Add it to the Animator Controller.");
    }
    
    private void Update()
    {
        if (isDeadAnimPlaying) return;
        
        // Find player if not set
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
            if (player == null) return;
            
            playerController = player.GetComponent<PlayerController>();
        }
        
        // Check if health is zero and handle death
        if (currentHealth <= 0 || (skeletonHealth != null && !skeletonHealth.IsAlive))
        {
            Die();
            return;
        }
        
        // Skip AI behavior if currently hurt
        if (isHurtAnimPlaying) return;
        
        // Calculate distance to player
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);
        
        // Handle flipping sprite based on movement direction (now before attack decision)
        if (!isAttacking)
        {
            CheckFlipDirection();
        }
        
        // Attack logic
        if (distanceToPlayer <= attackRange && Time.time >= lastAttackTime + attackCooldown)
        {
            Attack();
        }
        // Chase logic
        else if (distanceToPlayer <= detectionRange)
        {
            ChasePlayer();
        }
        // Patrol logic
        else
        {
            Patrol();
        }
        
        // Enforce boundary constraints regardless of state
        EnforceBoundaries();
    }
    
    private void EnforceBoundaries()
    {
        // Get current position
        Vector2 position = transform.position;
        
        // Check if outside boundaries
        if (position.x < leftEdge.x)
        {
            // Cap position at left boundary
            position.x = leftEdge.x;
            transform.position = position;
            
            // If we hit the boundary while patrolling, turn around
            if (Vector2.Distance(transform.position, player.position) > detectionRange)
            {
                movingRight = true;
            }
        }
        else if (position.x > rightEdge.x)
        {
            // Cap position at right boundary
            position.x = rightEdge.x;
            transform.position = position;
            
            // If we hit the boundary while patrolling, turn around
            if (Vector2.Distance(transform.position, player.position) > detectionRange)
            {
                movingRight = false;
            }
        }
    }
    
    private void Patrol()
    {
        animator.SetBool(PARAM_IS_CHASING, false);
        animator.SetBool(PARAM_IS_IDLE, false);
        
        if (movingRight)
        {
            rb2d.linearVelocity = new Vector2(moveSpeed, rb2d.linearVelocity.y);
            
            if (transform.position.x >= rightEdge.x)
            {
                movingRight = false;
            }
        }
        else
        {
            rb2d.linearVelocity = new Vector2(-moveSpeed, rb2d.linearVelocity.y);
            
            if (transform.position.x <= leftEdge.x)
            {
                movingRight = true;
            }
        }
    }
    
    private void ChasePlayer()
    {
        animator.SetBool(PARAM_IS_CHASING, true);
        animator.SetBool(PARAM_IS_IDLE, false);
        
        // Don't get too close to player when chasing
        float minDistance = attackRange * 0.8f;
        float currentDistance = Vector2.Distance(transform.position, player.position);
        
        if (currentDistance > minDistance)
        {
            // Move towards player
            Vector2 direction = player.position.x > transform.position.x ? Vector2.right : Vector2.left;
            rb2d.linearVelocity = new Vector2(direction.x * moveSpeed * 1.5f, rb2d.linearVelocity.y);
            
            // Check if player is outside boundaries and stop chasing at boundary
            if ((player.position.x < leftEdge.x && transform.position.x <= leftEdge.x) || 
                (player.position.x > rightEdge.x && transform.position.x >= rightEdge.x))
            {
                rb2d.linearVelocity = Vector2.zero;
                animator.SetBool(PARAM_IS_IDLE, true);
            }
        }
        else
        {
            // Stop when close enough to attack
            rb2d.linearVelocity = Vector2.zero;
            animator.SetBool(PARAM_IS_IDLE, true);
        }
    }
    
    private void Attack()
    {
        // Stop movement
        rb2d.linearVelocity = Vector2.zero;
        
        // Start attack
        animator.SetBool(PARAM_IS_ATTACKING, true);
        isAttacking = true;
        lastAttackTime = Time.time;
        
        // IMPORTANT: Reset damage flag for this new attack
        hasDealtDamageThisAttack = false;
        
        // Reset attack state after animation completes
        StartCoroutine(ResetAttackState());
        
        // DON'T call ApplyDamage here - let Animation Event handle it
    }
    
    IEnumerator ResetAttackState()
    {
        // Wait for the animation to complete
        yield return new WaitForSeconds(0.6f); // Adjust based on your attack animation length
        
        animator.SetBool(PARAM_IS_ATTACKING, false);
        isAttacking = false;
        
        // Reset damage flag when attack is completely finished
        hasDealtDamageThisAttack = false;
    }
    
    // REMOVED DelayedDamage coroutine to prevent double damage
    
    // Function to be called by Animation Event ONLY
    public void OnSkeletonAttack()
    {
        // Prevent double damage from multiple animation event calls
        if (hasDealtDamageThisAttack)
        {
            Debug.Log("Damage already dealt this attack - skipping");
            return;
        }
        
        Debug.Log("Animation Event: OnSkeletonAttack called");
        ApplyDamage();
    }
    
    public void ApplyDamage()
    {
        // Double-check to prevent multiple damage applications
        if (hasDealtDamageThisAttack)
        {
            Debug.Log("Damage already dealt this attack - ApplyDamage skipped");
            return;
        }
        
        if (player == null) return;
        
        // Pure distance-based detection without colliders
        float distanceToPlayer = Vector2.Distance(attackPoint.position, player.position);
        
        // Check if player is within attack range and in front of skeleton
        if (distanceToPlayer <= attackRadius * 1.5f && IsPlayerInFront())
        {
            Debug.Log("Skeleton attack hit player!");
            
            // Mark that we've dealt damage this attack
            hasDealtDamageThisAttack = true;
            
            // Get player controller and apply damage
            if (playerController != null)
            {
                // ONLY call TakeDamage - don't call health.Decrement() directly
                // Let PlayerController handle the health decrement internally
                Vector2 knockbackDirection = (player.position - transform.position).normalized;
                playerController.TakeDamage(attackDamage, knockbackDirection);
                
                Debug.Log($"Applied {attackDamage} damage to player via TakeDamage()");
            }
        }
        else
        {
            Debug.Log($"Attack missed - Distance: {distanceToPlayer}, InFront: {IsPlayerInFront()}");
        }
    }
    
    // Check if player is in front of skeleton based on facing direction
    private bool IsPlayerInFront()
    {
        if (player == null) return false;
        
        bool playerOnRight = player.position.x > transform.position.x;
        
        // Player is in front if both conditions match
        return (facingRight && playerOnRight) || (!facingRight && !playerOnRight);
    }
    
    // Check if a point is within the skeleton's hit box
    public bool IsPointInHitBox(Vector2 point)
    {
        if (isDeadAnimPlaying) return false; // Dead skeletons can't be hit
        
        // Get hit box bounds in world space
        Bounds hitBox = GetHitBoxBounds();
        
        // Check if the point is inside the hit box
        return hitBox.Contains(point);
    }
    
    // Get the skeleton's hit box bounds in world space
    public Bounds GetHitBoxBounds()
    {
        // Get the position at center of the skeleton + offset
        Vector2 hitBoxCenter = (Vector2)transform.position + GetHitBoxOffsetForCurrentDirection();
        
        // Create bounds based on hit box size
        return new Bounds(hitBoxCenter, new Vector3(hitBoxWidth, hitBoxHeight, 0.1f));
    }
    
    // Helper method to get adjusted hit box offset based on facing direction
    private Vector2 GetHitBoxOffsetForCurrentDirection()
    {
        // If using custom hit area and skeleton is facing left, flip X offset
        if (enableCustomHitArea && !facingRight)
        {
            return new Vector2(-hitBoxOffset.x, hitBoxOffset.y);
        }
        
        return hitBoxOffset;
    }
    
    public void TakeDamage(int damage)
    {
        if (isDeadAnimPlaying || isHurtAnimPlaying) return; // Don't process damage if already dead or hurt
        
        // Update our manual health tracking
        currentHealth -= damage;
        
        Debug.Log($"Skeleton taking damage: {damage}. Current health: {currentHealth}/{maxHealth}");
        
        // Also update the Health component
        if (skeletonHealth != null && skeletonHealth.IsAlive)
        {
            skeletonHealth.Decrement();
        }
        
        // Check if health is zero and handle death
        if (currentHealth <= 0 || (skeletonHealth != null && !skeletonHealth.IsAlive))
        {
            Debug.Log("Skeleton health is 0 or less. Triggering death.");
            Die();
            return;
        }
        
        // Prevent animation state machine spamming by setting hurt flag
        isHurtAnimPlaying = true;
        
        // Trigger hurt animation
        animator.SetTrigger(TRIGGER_HURT);
        
        // Flash red to indicate damage and reset hurt state after a brief delay
        StartCoroutine(FlashDamage());
    }
    
    IEnumerator FlashDamage()
    {
        // Visual feedback
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = Color.white;
        
        // Short invulnerability/hit stun - waiting for hurt animation to complete
        yield return new WaitForSeconds(0.4f);
        
        // Reset hurt state
        isHurtAnimPlaying = false;
    }
    
    void Die()
    {
        if (isDeadAnimPlaying) return;
        isDeadAnimPlaying = true;
        
        Debug.Log("Skeleton died!");
        currentHealth = 0;
        
        // Ensure Health component is updated
        if (skeletonHealth != null && skeletonHealth.IsAlive)
        {
            skeletonHealth.Die();
        }
        
        // TAMBAHAN: Update kill counter ketika musuh mati
        if (EnemyKillCounter.Instance != null)
        {
            EnemyKillCounter.Instance.AddKill();
        }
        
        // Reset all animation parameters first to prevent conflicts
        animator.SetBool(PARAM_IS_IDLE, false);
        animator.SetBool(PARAM_IS_CHASING, false);
        animator.SetBool(PARAM_IS_ATTACKING, false);
        
        // Trigger death animation
        animator.SetTrigger(TRIGGER_DIE);
        
        // Disable physics
        rb2d.linearVelocity = Vector2.zero;
        rb2d.bodyType = RigidbodyType2D.Kinematic;
 
        // Disable colliders
        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (Collider2D c in colliders)
        {
            c.enabled = false;
        }
        
        // Disable this script
        this.enabled = false;
        
        // Destroy gameObject after animation completes
        Destroy(gameObject, 2f);
    }
    
    private void CheckFlipDirection()
    {
        // Don't flip if attacking
        if (isAttacking) return;
        
        bool shouldFaceRight = movingRight;
        
        // Override with player direction when chasing
        if (Vector2.Distance(transform.position, player.position) <= detectionRange)
        {
            shouldFaceRight = player.position.x > transform.position.x;
        }
        
        // Flip if needed
        if (shouldFaceRight != facingRight)
        {
            Flip();
        }
    }
    
    private void Flip()
    {
        facingRight = !facingRight;
        spriteRenderer.flipX = !facingRight;
        
        // Update attack point position
        if (attackPoint != null)
        {
            Vector3 localPos = attackPoint.localPosition;
            localPos.x = Mathf.Abs(localPos.x) * (facingRight ? 1 : -1);
            attackPoint.localPosition = localPos;
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        // Visualize patrol or custom boundaries
        Gizmos.color = Color.yellow;
        
        if (Application.isPlaying)
        {
            // Draw actual patrol boundaries in play mode
            Gizmos.DrawLine(leftEdge, rightEdge);
        }
        else
        {
            // Preview boundaries in editor mode
            Vector2 startPos = transform.position;
            
            if (useCustomBoundaries)
            {
                // Draw custom boundaries
                Vector2 leftPoint = new Vector2(minXBoundary, startPos.y);
                Vector2 rightPoint = new Vector2(maxXBoundary, startPos.y);
                Gizmos.DrawLine(leftPoint, rightPoint);
                
                // Label boundaries
                Gizmos.color = Color.white;
                Gizmos.DrawSphere(leftPoint, 0.2f);
                Gizmos.DrawSphere(rightPoint, 0.2f);
            }
            else
            {
                // Draw patrol boundaries calculated from patrol distance
                Gizmos.DrawLine(
                    startPos - new Vector2(patrolDistance, 0),
                    startPos + new Vector2(patrolDistance, 0)
                );
            }
        }
        
        // Visualize attack range
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
        
        // Visualize detection range
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Visualize hit box (the area where the skeleton can be hit)
        if (enableCustomHitArea)
        {
            Gizmos.color = Color.green;
            
            // Get current hit box bounds
            Vector2 hitBoxCenter;
            
            if (Application.isPlaying)
            {
                // Use runtime state for facing direction in play mode
                hitBoxCenter = (Vector2)transform.position + GetHitBoxOffsetForCurrentDirection();
            }
            else
            {
                // Use default direction in edit mode
                hitBoxCenter = (Vector2)transform.position + hitBoxOffset;
            }
            
            // Draw hit box outline
            Gizmos.DrawWireCube(hitBoxCenter, new Vector3(hitBoxWidth, hitBoxHeight, 0.1f));
        }
    }
    
    // This method is for compatibility with PlayerAttack's distance-based detection
    // No need to rely on OnTriggerEnter2D for attack detection anymore
    public bool IsDead()
    {
        return isDeadAnimPlaying || currentHealth <= 0;
    }
}