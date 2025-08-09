using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Platformer.Mechanics;
using Platformer.Core;

public class TimeStopSkill : MonoBehaviour
{
    [Header("Time Stop Settings")]
    [SerializeField] private float stopDuration = 5f; // Duration enemies are frozen
    [SerializeField] private float cooldownTime = 10f; // Cooldown before skill can be used again
    [SerializeField] private GameObject timeStopEffectPrefab; // Optional visual effect for time stop
    
    [Header("Audio")]
    [SerializeField] private AudioClip timeStopStartSound;
    [SerializeField] private AudioClip timeStopEndSound;
    
    [Header("UI Elements")]
    [SerializeField] private Image cooldownFillImage; // Image untuk cooldown fill
    [SerializeField] private TextMeshProUGUI cooldownText; // Text untuk menampilkan waktu cooldown
    [SerializeField] private GameObject skillReadyIndicator; // Indikator saat skill siap digunakan
    [SerializeField] private Color readyColor = Color.cyan; // Warna cooldownFillImage saat skill siap (terang)
    [SerializeField] private Color cooldownColor = Color.gray; // Warna cooldownFillImage saat cooldown (sama dengan time rewind)
    
    // Components
    private PlayerController playerController;
    private AudioSource audioSource;
    
    // State tracking
    private bool canUseTimeStop = true;
    private bool isTimeStopActive = false;
    private float cooldownTimer = 0f;
    
    // Cached frozen enemies list
    private List<FrozenEnemy> frozenEnemies = new List<FrozenEnemy>();
    
    // Effect tracking
    private GameObject currentTimeStopEffect;
    
    // Simple class to track frozen enemies and their state
    private class FrozenEnemy
    {
        public GameObject Enemy;
        public Rigidbody2D Rigidbody;
        public MonoBehaviour[] Scripts;
        public Vector2 StoredVelocity;
        public Animator Animator;
        public float OriginalAnimatorSpeed;
        
        public FrozenEnemy(GameObject enemy)
        {
            Enemy = enemy;
            Rigidbody = enemy.GetComponent<Rigidbody2D>();
            Scripts = enemy.GetComponents<MonoBehaviour>();
            
            // Store the enemy's current velocity if it has a Rigidbody2D
            if (Rigidbody != null)
            {
                StoredVelocity = Rigidbody.linearVelocity;
            }
            
            // Store animator and speed
            Animator = enemy.GetComponent<Animator>();
            if (Animator != null)
            {
                OriginalAnimatorSpeed = Animator.speed;
            }
        }
    }
    
    private InputAction timeStopAction;
    
    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        audioSource = GetComponent<AudioSource>();
        
        // Create input action for time stop (key 3)
        timeStopAction = new InputAction("TimeStop", binding: "<Keyboard>/3");
        timeStopAction.performed += ctx => TryTimeStop();
        timeStopAction.Enable();
        
        // Initialize UI
        InitializeUI();
    }
    
    private void InitializeUI()
    {
        // Initialize UI elements if assigned
        if (cooldownFillImage != null)
        {
            cooldownFillImage.color = readyColor;
            cooldownFillImage.fillAmount = 1f;
        }
        
        if (cooldownText != null)
        {
            cooldownText.text = "";
        }
        
        if (skillReadyIndicator != null)
        {
            skillReadyIndicator.SetActive(true);
        }
    }
    
    private void Update()
    {
        // Update cooldown timer if needed
        if (!canUseTimeStop)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0)
            {
                canUseTimeStop = true;
                OnCooldownComplete();
            }
            
            // Update UI cooldown
            UpdateCooldownUI();
        }
    }
    
    private void UpdateCooldownUI()
    {
        // Update fill amount untuk cooldown image
        if (cooldownFillImage != null)
        {
            float fillAmount = cooldownTimer / cooldownTime;
            cooldownFillImage.fillAmount = 1 - fillAmount; // Invert agar fill naik seiring cooldown berkurang
            
            // Update warna jika sedang cooldown (sama seperti time rewind)
            if (!canUseTimeStop)
            {
                cooldownFillImage.color = cooldownColor;
            }
        }
        
        // Update text jika ada
        if (cooldownText != null)
        {
            if (!canUseTimeStop)
            {
                cooldownText.text = cooldownTimer.ToString("F1") + "s"; // Format dengan 1 desimal
            }
        }
        
        // Update indicator jika ada
        if (skillReadyIndicator != null)
        {
            skillReadyIndicator.SetActive(canUseTimeStop);
        }
    }
    
    private void OnCooldownComplete()
    {
        // Skill siap digunakan lagi (sama seperti time rewind)
        if (cooldownFillImage != null)
        {
            cooldownFillImage.color = readyColor;
            cooldownFillImage.fillAmount = 1f;
        }
        
        if (cooldownText != null)
        {
            cooldownText.text = "";
        }
        
        if (skillReadyIndicator != null)
        {
            skillReadyIndicator.SetActive(true);
        }
    }
    
    private void TryTimeStop()
    {
        if (!canUseTimeStop || isTimeStopActive)
            return;
        
        StartCoroutine(PerformTimeStop());
    }
    
    private IEnumerator PerformTimeStop()
    {
        // Start time stop
        canUseTimeStop = false;
        isTimeStopActive = true;
        cooldownTimer = cooldownTime;
        
        // Update UI untuk cooldown dimulai (sama seperti time rewind)
        UpdateCooldownUI();
        
        // Play start sound
        if (audioSource != null && timeStopStartSound != null)
        {
            audioSource.PlayOneShot(timeStopStartSound);
        }
        
        // Create visual effect if specified
        if (timeStopEffectPrefab != null)
        {
            currentTimeStopEffect = Instantiate(timeStopEffectPrefab, transform.position, Quaternion.identity);
            currentTimeStopEffect.transform.parent = transform;
        }
        
        // Find all enemies in the scene
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        
        // Freeze all enemies
        frozenEnemies.Clear();
        foreach (GameObject enemy in enemies)
        {
            FrozenEnemy frozenEnemy = new FrozenEnemy(enemy);
            frozenEnemies.Add(frozenEnemy);
            
            // Freeze rigidbody
            if (frozenEnemy.Rigidbody != null)
            {
                frozenEnemy.Rigidbody.linearVelocity = Vector2.zero;
                frozenEnemy.Rigidbody.gravityScale = 0f;
                frozenEnemy.Rigidbody.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            
            // Disable all behavior scripts
            foreach (MonoBehaviour script in frozenEnemy.Scripts)
            {
                // Skip our own time stop script to avoid issues
                if (script != this && !(script is PlayerController))
                {
                    script.enabled = false;
                }
            }
            
            // Pause animation
            if (frozenEnemy.Animator != null)
            {
                frozenEnemy.Animator.speed = 0;
            }
        }
        
        // Wait for the duration
        float remainingDuration = stopDuration;
        while (remainingDuration > 0)
        {
            remainingDuration -= Time.deltaTime;
            
            // Update effect position if needed
            if (currentTimeStopEffect != null)
            {
                currentTimeStopEffect.transform.position = transform.position;
            }
            
            yield return null;
        }
        
        // Unfreeze all enemies
        foreach (FrozenEnemy frozenEnemy in frozenEnemies)
        {
            if (frozenEnemy.Enemy == null)
                continue; // Skip if enemy was destroyed
                
            // Restore rigidbody
            if (frozenEnemy.Rigidbody != null)
            {
                frozenEnemy.Rigidbody.constraints = RigidbodyConstraints2D.None | RigidbodyConstraints2D.FreezeRotation; // Default constraint
                frozenEnemy.Rigidbody.gravityScale = 1f; // Default gravity scale
                frozenEnemy.Rigidbody.linearVelocity = frozenEnemy.StoredVelocity;
            }
            
            // Re-enable all behavior scripts
            foreach (MonoBehaviour script in frozenEnemy.Scripts)
            {
                if (script != this && !(script is PlayerController))
                {
                    script.enabled = true;
                }
            }
            
            // Resume animation
            if (frozenEnemy.Animator != null)
            {
                frozenEnemy.Animator.speed = frozenEnemy.OriginalAnimatorSpeed;
            }
        }
        
        // Play end sound
        if (audioSource != null && timeStopEndSound != null)
        {
            audioSource.PlayOneShot(timeStopEndSound);
        }
        
        // Destroy visual effect if it exists
        if (currentTimeStopEffect != null)
        {
            Destroy(currentTimeStopEffect);
            currentTimeStopEffect = null;
        }
        
        // Reset state
        isTimeStopActive = false;
        
        yield return null;
    }
    
    private void OnDestroy()
    {
        // Clean up action
        if (timeStopAction != null)
        {
            timeStopAction.Disable();
        }
        
        // Ensure effects are cleaned up
        if (currentTimeStopEffect != null)
        {
            Destroy(currentTimeStopEffect);
        }
        
        // Make sure to unfreeze any enemies if this script is destroyed while time stop is active
        if (isTimeStopActive)
        {
            foreach (FrozenEnemy frozenEnemy in frozenEnemies)
            {
                if (frozenEnemy.Enemy == null)
                    continue;
                    
                // Restore rigidbody
                if (frozenEnemy.Rigidbody != null)
                {
                    frozenEnemy.Rigidbody.constraints = RigidbodyConstraints2D.None | RigidbodyConstraints2D.FreezeRotation;
                    frozenEnemy.Rigidbody.gravityScale = 1f;
                }
                
                // Re-enable all behavior scripts
                foreach (MonoBehaviour script in frozenEnemy.Scripts)
                {
                    if (script != this && !(script is PlayerController))
                    {
                        script.enabled = true;
                    }
                }
                
                // Resume animation
                if (frozenEnemy.Animator != null)
                {
                    frozenEnemy.Animator.speed = frozenEnemy.OriginalAnimatorSpeed;
                }
            }
        }
    }
    
    // Public method to check if time stop can be used (for UI)
    public bool CanUseTimeStop()
    {
        return canUseTimeStop;
    }
    
    // Public method to get cooldown progress (for UI)
    public float GetCooldownProgress()
    {
        if (canUseTimeStop)
            return 1f;
        
        return cooldownTimer / cooldownTime;
    }
    
    // Public method to check if time stop is active
    public bool IsTimeStopActive()
    {
        return isTimeStopActive;
    }
}