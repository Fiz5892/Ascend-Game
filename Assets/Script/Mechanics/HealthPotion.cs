using System.Collections;
using UnityEngine;
using Platformer.Mechanics;

namespace Platformer.Items
{
    /// <summary>
    /// Health potion item that can be collected by the player to restore health.
    /// This script handles the spell item behavior, effects, and integration with the Health system.
    /// </summary>
    public class HealthPotion : MonoBehaviour
    {
        [Header("Healing Properties")]
        [Tooltip("Amount of health to restore when collected")]
        public int healAmount = 1;
        
        [Tooltip("Whether this potion can heal beyond current max health (temporary boost)")]
        public bool canOverheal = false;
        
        [Tooltip("If overheal is enabled, how much extra health can be added")]
        public int maxOverhealAmount = 2;
        
        [Header("Audio Settings")]
        [Tooltip("Sound effect played when potion is collected")]
        public AudioClip collectSound;
        
        [Tooltip("Sound effect played when healing occurs")]
        public AudioClip healSound;
        
        [Header("Visual Effects")]
        [Tooltip("Particle effect prefab spawned when collected")]
        public GameObject collectEffect;
        
        [Tooltip("Particle effect prefab spawned when healing occurs")]
        public GameObject healEffect;
        
        [Tooltip("Color of the healing light/glow effect")]
        public Color healColor = Color.green;
        
        [Header("Animation Settings")]
        [Tooltip("How fast the potion bobs up and down")]
        public float bobSpeed = 2f;
        
        [Tooltip("How far the potion moves during bobbing")]
        public float bobHeight = 0.5f;
        
        [Tooltip("How fast the potion rotates")]
        public float rotationSpeed = 90f;
        
        [Header("Collection Settings")]
        [Tooltip("Tag that can collect this potion (usually 'Player')")]
        public string collectableTag = "Player";
        
        [Tooltip("Delay before destroying the potion after collection")]
        public float destroyDelay = 1f;
        
        [Tooltip("Whether the potion disappears immediately or fades out")]
        public bool fadeOnCollect = true;
        
        [Tooltip("Duration of fade out effect")]
        public float fadeDuration = 0.5f;
        
        [Header("Heal Effect Settings")]
        [Tooltip("Duration of healing glow effect in seconds")]
        public float healEffectDuration = 3f;
        
        // Private variables
        private Vector3 startPosition;
        private bool isCollected = false;
        private SpriteRenderer spriteRenderer;
        private AudioSource audioSource;
        private Collider2D potionCollider;
        private float initialAlpha;
        
        void Start()
        {
            // Store the starting position for bobbing animation
            startPosition = transform.position;
            
            // Get components
            spriteRenderer = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
            potionCollider = GetComponent<Collider2D>();
            
            // Store initial alpha value
            if (spriteRenderer != null)
            {
                initialAlpha = spriteRenderer.color.a;
            }
            
            // Create audio source if it doesn't exist
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
            
            // Ensure we have a collider for collection
            if (potionCollider == null)
            {
                potionCollider = gameObject.AddComponent<CircleCollider2D>();
                potionCollider.isTrigger = true;
                ((CircleCollider2D)potionCollider).radius = 0.5f;
            }
        }
        
        void Update()
        {
            if (!isCollected)
            {
                // Animate the potion with bobbing and rotation
                AnimatePotion();
            }
        }
        
        /// <summary>
        /// Animate the potion with floating and rotation effects
        /// </summary>
        void AnimatePotion()
        {
            // Bobbing motion
            float bobOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPosition + Vector3.up * bobOffset;
            
            // Rotation
            transform.Rotate(Vector3.forward * rotationSpeed * Time.deltaTime);
        }
        
        /// <summary>
        /// Called when something enters the trigger collider
        /// </summary>
        void OnTriggerEnter2D(Collider2D other)
        {
            // Check if the colliding object can collect this potion
            if (!isCollected && other.CompareTag(collectableTag))
            {
                PlayerController player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    CollectPotion(player);
                }
            }
        }
        
        /// <summary>
        /// Handle the potion collection process
        /// </summary>
        void CollectPotion(PlayerController player)
        {
            if (isCollected) return;
            
            isCollected = true;
            
            // Disable further collection
            if (potionCollider != null)
            {
                potionCollider.enabled = false;
            }
            
            // Play collection sound
            if (collectSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(collectSound);
            }
            
            // Spawn collection effect
            if (collectEffect != null)
            {
                Instantiate(collectEffect, transform.position, Quaternion.identity);
            }
            
            // Apply healing to player
            bool healingSuccessful = HealPlayer(player);
            
            if (healingSuccessful)
            {
                // Play healing sound if different from collection sound
                if (healSound != null && healSound != collectSound && audioSource != null)
                {
                    audioSource.PlayOneShot(healSound);
                }
                
                // Spawn heal effect on player
                if (healEffect != null)
                {
                    Instantiate(healEffect, player.transform.position, Quaternion.identity);
                }
                
                // Add visual feedback to player (3-second glow effect)
                StartCoroutine(PlayerHealGlow(player));
            }
            
            // Handle potion disappearance
            if (fadeOnCollect)
            {
                StartCoroutine(FadeAndDestroy());
            }
            else
            {
                // Immediately hide the potion but wait for sounds to finish
                if (spriteRenderer != null)
                    spriteRenderer.enabled = false;
                    
                Destroy(gameObject, destroyDelay);
            }
        }
        
        /// <summary>
        /// Apply healing effect to the player
        /// </summary>
        bool HealPlayer(PlayerController player)
        {
            Health playerHealth = player.health;
            
            if (playerHealth == null)
            {
                Debug.LogWarning("Player does not have a Health component!");
                return false;
            }
            
            // Check if player needs healing
            if (!canOverheal && playerHealth.IsAlive && playerHealth.CurrentHP >= playerHealth.maxHP)
            {
                Debug.Log("Player is already at full health!");
                return false;
            }
            
            // Apply healing
            int healthToRestore = healAmount;
            
            if (canOverheal)
            {
                // Calculate how much overheal we can apply
                int currentOverheal = playerHealth.CurrentHP - playerHealth.maxHP;
                int maxPossibleOverheal = playerHealth.maxHP + maxOverhealAmount;
                int remainingOverhealCapacity = maxPossibleOverheal - playerHealth.CurrentHP;
                
                healthToRestore = Mathf.Min(healAmount, remainingOverhealCapacity);
                
                // For overheal, we need to temporarily increase maxHP, then heal, then restore maxHP
                if (healthToRestore > 0)
                {
                    int originalMaxHP = playerHealth.maxHP;
                    playerHealth.maxHP = maxPossibleOverheal;
                    
                    for (int i = 0; i < healthToRestore; i++)
                    {
                        playerHealth.Increment();
                    }
                    
                    // Optionally keep the increased maxHP for overheal effect
                    // Or restore it and just keep the extra HP temporarily
                    // playerHealth.maxHP = originalMaxHP;
                }
            }
            else
            {
                // Standard healing - restore health up to max
                for (int i = 0; i < healAmount; i++)
                {
                    if (playerHealth.CurrentHP < playerHealth.maxHP)
                    {
                        playerHealth.Increment();
                    }
                    else
                    {
                        break;
                    }
                }
            }
            
            Debug.Log($"Player healed for {healthToRestore} health. Current: {playerHealth.CurrentHP}/{playerHealth.maxHP}");
            return true;
        }
        
        /// <summary>
        /// Create a healing glow effect on the player that lasts for 3 seconds
        /// </summary>
        IEnumerator PlayerHealGlow(PlayerController player)
        {
            SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
            if (playerSprite == null) yield break;
            
            Color originalColor = playerSprite.color;
            Color glowColor = healColor;
            
            // Use configurable heal effect duration (3 seconds by default)
            float elapsed = 0f;
            
            // Pulse the glow effect for the duration
            while (elapsed < healEffectDuration)
            {
                // Create a pulsing effect (sin wave) that completes multiple cycles during the duration
                float pulseFrequency = 4f; // How many complete pulses during the effect
                float intensity = Mathf.Sin((elapsed / healEffectDuration) * Mathf.PI * pulseFrequency) * 0.5f + 0.5f;
                playerSprite.color = Color.Lerp(originalColor, glowColor, intensity * 0.3f);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Restore original color
            playerSprite.color = originalColor;
        }
        
        /// <summary>
        /// Fade out the potion and destroy it
        /// </summary>
        IEnumerator FadeAndDestroy()
        {
            if (spriteRenderer == null)
            {
                Destroy(gameObject, destroyDelay);
                yield break;
            }
            
            Color originalColor = spriteRenderer.color;
            float elapsed = 0f;
            
            while (elapsed < fadeDuration)
            {
                float alpha = Mathf.Lerp(initialAlpha, 0f, elapsed / fadeDuration);
                spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Ensure it's fully transparent
            spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
            
            // Destroy after additional delay for sound effects
            Destroy(gameObject, Mathf.Max(0f, destroyDelay - fadeDuration));
        }
        
        /// <summary>
        /// Method to manually trigger collection (useful for testing or specific gameplay mechanics)
        /// </summary>
        public void ForceCollect()
        {
            GameObject player = GameObject.FindWithTag(collectableTag);
            if (player != null)
            {
                PlayerController playerController = player.GetComponent<PlayerController>();
                if (playerController != null)
                {
                    CollectPotion(playerController);
                }
            }
        }
        
        /// <summary>
        /// Reset the potion to its uncollected state (useful for object pooling)
        /// </summary>
        public void ResetPotion()
        {
            isCollected = false;
            
            if (potionCollider != null)
                potionCollider.enabled = true;
                
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, initialAlpha);
            }
        }
        
        /// <summary>
        /// Draw gizmos in the scene view for debugging
        /// </summary>
        void OnDrawGizmosSelected()
        {
            // Draw collection radius
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            
            // Draw bobbing range
            Gizmos.color = Color.yellow;
            Vector3 bobStart = transform.position + Vector3.down * bobHeight;
            Vector3 bobEnd = transform.position + Vector3.up * bobHeight;
            Gizmos.DrawLine(bobStart, bobEnd);
        }
    }
}