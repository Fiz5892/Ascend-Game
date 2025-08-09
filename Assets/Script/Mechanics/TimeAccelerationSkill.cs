using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Platformer.Mechanics;
using Platformer.Core;
using System;

public class TimeAccelerationSkill : MonoBehaviour
{
    [Header("Time Acceleration Settings")]
    [SerializeField] private float accelerationFactor = 2.0f; // How much faster the player moves (2.0 = twice as fast)
    [SerializeField] private float accelerationDuration = 5f; // Duration of acceleration effect in seconds
    [SerializeField] private float cooldownTime = 8f; // Cooldown before skill can be used again
    [SerializeField] private GameObject accelerationEffectPrefab; // Optional visual effect

    [Header("Audio")]
    [SerializeField] private AudioClip accelerationStartSound;
    [SerializeField] private AudioClip accelerationEndSound;
    
    [Header("UI Elements")]
    [SerializeField] private Image cooldownFillImage; // Image untuk cooldown fill
    [SerializeField] private TextMeshProUGUI cooldownText; // Text untuk menampilkan waktu cooldown
    [SerializeField] private GameObject skillReadyIndicator; // Indikator saat skill siap digunakan
    [SerializeField] private Color readyColor = Color.green; // Warna cooldownFillImage saat skill siap
    [SerializeField] private Color cooldownColor = Color.gray; // Warna cooldownFillImage saat cooldown

    // Components
    private PlayerController playerController;
    private Rigidbody2D playerRigidbody;
    private Animator playerAnimator;
    private AudioSource audioSource;

    // State tracking
    private bool canUseAcceleration = true;
    private bool isAccelerating = false;
    private float cooldownTimer = 0f;
    private float originalGravityScale;
    private float originalMaxSpeed;
    private float originalAnimationSpeed = 1f;

    // Effect tracking
    private GameObject currentAccelerationEffect;
    
    // Input handling
    private InputAction accelerationAction;

    private void Awake()
    {
        // Get required components
        playerController = GetComponent<PlayerController>();
        playerRigidbody = GetComponent<Rigidbody2D>();
        playerAnimator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        
        // Store original values
        if (playerController != null)
        {
            originalMaxSpeed = playerController.maxSpeed;
        }
        
        if (playerRigidbody != null)
        {
            originalGravityScale = playerRigidbody.gravityScale;
        }
        
        // Create input action for acceleration button (key 2)
        accelerationAction = new InputAction("Accelerate", binding: "<Keyboard>/2");
        accelerationAction.performed += ctx => TryAcceleration();
        accelerationAction.Enable();
        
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
        if (!canUseAcceleration)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0)
            {
                canUseAcceleration = true;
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
            
            // Update warna jika sedang cooldown
            if (!canUseAcceleration)
            {
                cooldownFillImage.color = cooldownColor;
            }
        }
        
        // Update text jika ada
        if (cooldownText != null)
        {
            if (!canUseAcceleration)
            {
                cooldownText.text = cooldownTimer.ToString("F1") + "s"; // Format dengan 1 desimal
            }
        }
        
        // Update indicator jika ada
        if (skillReadyIndicator != null)
        {
            skillReadyIndicator.SetActive(canUseAcceleration);
        }
    }
    
    private void OnCooldownComplete()
    {
        // Skill siap digunakan lagi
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

    private void TryAcceleration()
    {
        if (!canUseAcceleration || isAccelerating)
            return;

        StartCoroutine(PerformAcceleration());
    }

    private IEnumerator PerformAcceleration()
    {
        // Start acceleration process
        canUseAcceleration = false;
        isAccelerating = true;
        cooldownTimer = cooldownTime;
        
        // Update UI untuk cooldown dimulai
        UpdateCooldownUI();

        // Play start sound
        if (audioSource != null && accelerationStartSound != null)
        {
            audioSource.PlayOneShot(accelerationStartSound);
        }

        // Create visual effect if specified
        if (accelerationEffectPrefab != null)
        {
            currentAccelerationEffect = Instantiate(accelerationEffectPrefab, transform.position, Quaternion.identity);
            currentAccelerationEffect.transform.parent = transform;
        }

        // Apply acceleration effects
        ApplyAccelerationEffects();

        // Wait for duration
        float remainingDuration = accelerationDuration;
        while (remainingDuration > 0)
        {
            remainingDuration -= Time.deltaTime;
            
            // Update effect position if needed
            if (currentAccelerationEffect != null)
            {
                currentAccelerationEffect.transform.position = transform.position;
            }
            
            yield return null;
        }

        // End acceleration
        RestoreNormalSpeed();
        isAccelerating = false;

        // Play end sound
        if (audioSource != null && accelerationEndSound != null)
        {
            audioSource.PlayOneShot(accelerationEndSound);
        }

        yield return null;
    }

    private void ApplyAccelerationEffects()
    {
        // Speed up player movement, but NOT jump
        if (playerController != null)
        {
            playerController.maxSpeed *= accelerationFactor;
        }

        // Speed up player gravity for faster falls
        if (playerRigidbody != null)
        {
            playerRigidbody.gravityScale *= accelerationFactor;
        }

        // Speed up animations
        if (playerAnimator != null)
        {
            originalAnimationSpeed = playerAnimator.speed;
            playerAnimator.speed *= accelerationFactor;
        }
    }

    private void RestoreNormalSpeed()
    {
        // Restore original movement values
        if (playerController != null)
        {
            playerController.maxSpeed = originalMaxSpeed;
        }

        // Restore original gravity
        if (playerRigidbody != null)
        {
            playerRigidbody.gravityScale = originalGravityScale;
        }

        // Restore animation speed
        if (playerAnimator != null)
        {
            playerAnimator.speed = originalAnimationSpeed;
        }

        // Destroy visual effect if it exists
        if (currentAccelerationEffect != null)
        {
            Destroy(currentAccelerationEffect);
            currentAccelerationEffect = null;
        }
    }

    // Ensure we clean up if the skill is interrupted
    private void OnDisable()
    {
        if (isAccelerating)
        {
            RestoreNormalSpeed();
            isAccelerating = false;
        }
    }

    private void OnDestroy()
    {
        // Clean up action
        if (accelerationAction != null)
        {
            accelerationAction.Disable();
        }
        
        // Ensure effects are cleaned up
        if (currentAccelerationEffect != null)
        {
            Destroy(currentAccelerationEffect);
        }
    }
}