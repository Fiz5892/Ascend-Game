using UnityEngine;
using System.Collections;
using Platformer.Mechanics;

/// <summary>
/// Example implementation of a damaging object like traps or hazards
/// which can apply knockback effect to the player
/// </summary>
public class DamageZone : MonoBehaviour
{
    [Header("Damage Settings")]
    public int damageAmount = 1;
    public bool continuousDamage = false;
    public float damageInterval = 1.0f;
    
    [Header("Knockback Settings")]
    public float knockbackForce = 10f;
    public Vector2 knockbackDirection = new Vector2(0f, 1f); // Default: upward
    public bool useContactPoint = true; // If true, calculate direction from contact point
    
    private float lastDamageTime = 0f;
    private bool playerInside = false;
    private Transform player;
    private PlayerController playerController;
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"Trigger enter detected with: {other.gameObject.name}");
        
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player tag detected!");
            playerInside = true;
            player = other.transform;
            playerController = other.GetComponent<PlayerController>();
            
            if (playerController != null)
            {
                Debug.Log("PlayerController found, applying damage");
                ApplyDamage();
            }
            else
            {
                Debug.LogError("PlayerController component not found on object with Player tag!");
            }
        }
    }
    
    private void OnTriggerStay2D(Collider2D other)
    {
        if (continuousDamage && playerInside && Time.time >= lastDamageTime + damageInterval)
        {
            if (playerController != null)
            {
                // Apply damage and knockback at regular intervals
                ApplyDamage();
            }
        }
    }
    
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            player = null;
            playerController = null;
        }
    }
    
    private void ApplyDamage()
    {
        // Skip if player is invulnerable
        if (playerController.IsInvulnerable())
        {
            return;
        }
        
        lastDamageTime = Time.time;
        
        // Calculate knockback direction based on settings
        Vector2 actualKnockbackDir;
        
        if (useContactPoint && player != null)
        {
            // Calculate direction from this object to player
            actualKnockbackDir = (player.position - transform.position).normalized;
        }
        else
        {
            // Use predefined knockback direction
            actualKnockbackDir = knockbackDirection.normalized;
        }
        
        // Apply damage with knockback direction
        playerController.TakeDamage(damageAmount, actualKnockbackDir);
    }
}