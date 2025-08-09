using UnityEngine;
namespace Platformer.Mechanics
{
    /// <summary>
    /// PlayerAttack handles the attacking behavior of the player character.
    /// This script uses distance-based detection instead of colliders.
    /// </summary>
    public class PlayerAttack : MonoBehaviour
    {
        public int attackDamage = 1;
        public float attackDuration = 0.2f;
        public float attackRange = 1.2f;
        public LayerMask enemyLayers;
        
        private PlayerController playerController;
        private float attackTimer;
        private bool isAttackActive = false;
        
        void Awake()
    {
        // Get reference to parent player controller
        playerController = GetComponentInParent<PlayerController>();
        
        // Set appropriate tag for identification
        gameObject.tag = "PlayerAttack";
        
        // Pastikan enemy layers mencakup layer boss
        if (enemyLayers.value == 0) {
            // Jika layer mask belum diatur, set default ke Enemy layer
            enemyLayers = LayerMask.GetMask("Enemy");
            Debug.Log("Setting default enemy layers to: " + LayerMaskToString(enemyLayers));
        }
        
        // Disable gameobject by default (mainly for visualization)
        gameObject.SetActive(false);
        
        // Log layer mask info for debugging
        Debug.Log($"Enemy layers mask: {LayerMaskToString(enemyLayers)}");
    }
        
        void Update()
        {
            if (isAttackActive)
            {
                // Count down attack duration
                attackTimer -= Time.deltaTime;
                
                if (attackTimer > 0)
                {
                    // During active attack time, detect enemies
                    DetectEnemies();
                }
                else
                {
                    // Deactivate attack when duration ends
                    DeactivateAttack();
                }
            }
            // TAMBAHAN: Safety check untuk memastikan attack tidak stuck
            else if (gameObject.activeInHierarchy && !isAttackActive)
            {
                // Jika gameObject active tapi attack tidak active, deactivate gameObject
                gameObject.SetActive(false);
            }
        }

        
        /// <summary>
        /// Activate the attack for the specified duration
        /// </summary>
        public void ActivateAttack()
        {
            gameObject.SetActive(true);
            isAttackActive = true;
            attackTimer = attackDuration;
            
            // Perform initial detection of enemies
            DetectEnemies();
            
            // Debug message to verify activation
            Debug.Log("Player attack activated at " + transform.position);
        }
        
        /// <summary>
        /// Deactivate the attack
        /// </summary>
        public void DeactivateAttack()
        {
            isAttackActive = false;
            attackTimer = 0f; // Reset timer
            gameObject.SetActive(false);
            
            Debug.Log("Attack deactivated and hitbox disabled");
        }

        /// <summary>
        /// Detect enemies within attack range using distance-based detection
        /// </summary>
        private void DetectEnemies()
        {
            // IMPROVEMENT 1: Use Physics2D.OverlapCircleAll to find all colliders within range
            // This is more efficient than FindGameObjectsWithTag
            Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position, attackRange, enemyLayers);
            
            Debug.Log($"Found {hitColliders.Length} potential targets in range");
            
            foreach (Collider2D hitCollider in hitColliders)
            {
                GameObject enemy = hitCollider.gameObject;
                
                // Calculate exact distance for fine control
                float distance = Vector2.Distance(transform.position, enemy.transform.position);
                
                // Check if enemy is within attack range
                if (distance <= attackRange)
                {
                    // Additional check to verify the enemy is in front of player (based on player facing direction)
                    bool isEnemyInFront = IsEnemyInFront(enemy.transform);
                    
                    if (isEnemyInFront)
                    {
                        Debug.Log($"Enemy {enemy.name} is in front of player and within attack range");
                        
                        // Try skeleton next
                        SkeletonController skeleton = enemy.GetComponent<SkeletonController>();
                        if (skeleton != null && !skeleton.IsDead())
                        {
                            Debug.Log($"Player attack hit skeleton at distance {distance}! Applying {attackDamage} damage.");
                            
                            // Apply damage to the skeleton
                            skeleton.TakeDamage(attackDamage);
                            
                            // Apply knockback effect
                            Vector2 knockbackDirection = (enemy.transform.position - transform.position).normalized;
                            Rigidbody2D skeletonRb = enemy.GetComponent<Rigidbody2D>();
                            if (skeletonRb != null)
                            {
                                skeletonRb.AddForce(knockbackDirection * 5f, ForceMode2D.Impulse);
                            }
                            continue; // Skip further checks for this enemy
                        }
                        
                        // Fallback to any other enemy type with a generic "TakeDamage" method
                        // Use reflection to try to call a TakeDamage method on any MonoBehaviour component
                        MonoBehaviour[] components = enemy.GetComponents<MonoBehaviour>();
                        bool damageApplied = false;
                        
                        foreach (MonoBehaviour component in components)
                        {
                            // Try to find a TakeDamage method
                            var method = component.GetType().GetMethod("TakeDamage", 
                                System.Reflection.BindingFlags.Public | 
                                System.Reflection.BindingFlags.Instance);
                            
                            if (method != null && method.GetParameters().Length == 1 && 
                                method.GetParameters()[0].ParameterType == typeof(int))
                            {
                                Debug.Log($"Found TakeDamage method on {component.GetType().Name}. Applying damage.");
                                method.Invoke(component, new object[] { attackDamage });
                                damageApplied = true;
                                break;
                            }
                        }
                        
                        if (!damageApplied)
                        {
                            Debug.LogWarning($"Enemy {enemy.name} was hit but has no damage handling component!");
                        }
                    }
                    else
                    {
                        Debug.Log($"Enemy {enemy.name} is within range but not in front of player");
                    }
                }
            }
            
            // IMPROVEMENT 2: Fallback to tag-based detection if no enemies found with layer mask
            // This is just a safety measure in case layers aren't set up correctly
            if (hitColliders.Length == 0)
            {
                FallbackTagBasedDetection();
            }
        }
        
        /// <summary>
        /// Fallback method using tags when layer detection fails
        /// </summary>
        private void FallbackTagBasedDetection()
        {
            // Find all enemies in scene that match our layer mask
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
            
            Debug.Log($"Fallback detection: Found {enemies.Length} enemies with 'Enemy' tag");
            
            foreach (GameObject enemy in enemies)
            {
                // Calculate distance between attack point and enemy
                float distance = Vector2.Distance(transform.position, enemy.transform.position);
                
                // Check if enemy is within attack range
                if (distance <= attackRange)
                {
                    // Additional check to verify the enemy is in front of player (based on player facing direction)
                    bool isEnemyInFront = IsEnemyInFront(enemy.transform);
                    
                    if (isEnemyInFront)
                    {
                        Debug.Log($"[Fallback] Enemy {enemy.name} is in front and within range");
                        

                        
                        // Try to get skeleton controller 
                        SkeletonController skeleton = enemy.GetComponent<SkeletonController>();
                        if (skeleton != null && !skeleton.IsDead())
                        {
                            Debug.Log($"[Fallback] Player attack hit skeleton at distance {distance}! Applying {attackDamage} damage.");
                            skeleton.TakeDamage(attackDamage);
                            
                            // Apply knockback effect
                            Vector2 knockbackDirection = (enemy.transform.position - transform.position).normalized;
                            Rigidbody2D skeletonRb = enemy.GetComponent<Rigidbody2D>();
                            if (skeletonRb != null)
                            {
                                skeletonRb.AddForce(knockbackDirection * 5f, ForceMode2D.Impulse);
                            }
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// Check if enemy is in front of the player based on facing direction
        /// </summary>
        private bool IsEnemyInFront(Transform enemy)
        {
            if (playerController == null) return false;
            
            // Get reference to sprite renderer for facing direction
            SpriteRenderer playerSprite = playerController.GetComponent<SpriteRenderer>();
            if (playerSprite == null) return false;
            
            // Determine player facing direction
            bool playerFacingRight = !playerSprite.flipX;
            
            // Calculate if enemy is on the right or left of player
            bool enemyOnRight = enemy.position.x > transform.position.x;
            
            // Enemy is in front if both conditions match
            return (playerFacingRight && enemyOnRight) || (!playerFacingRight && !enemyOnRight);
        }
        
        // Helper string function for debugging layer masks
        private string LayerMaskToString(LayerMask mask)
        {
            var layers = "";
            for (int i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    layers += LayerMask.LayerToName(i) + ", ";
                }
            }
            return layers;
        }
        
        // Helper method to visualize attack range in editor
        private void OnDrawGizmos()
        {
            // Draw attack range
            Gizmos.color = isAttackActive ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            
            // Draw direction indicator
            if (playerController != null)
            {
                SpriteRenderer playerSprite = playerController.GetComponent<SpriteRenderer>();
                if (playerSprite != null)
                {
                    bool facingRight = !playerSprite.flipX;
                    Vector3 direction = facingRight ? Vector3.right : Vector3.left;
                    Gizmos.color = Color.blue;
                    Gizmos.DrawRay(transform.position, direction * attackRange);
                }
            }
        }
    }
}