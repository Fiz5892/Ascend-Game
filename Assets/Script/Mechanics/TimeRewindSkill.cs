using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Platformer.Mechanics;
using Platformer.Core;
using System;

public class TimeRewindSkill : MonoBehaviour
{
    [Header("Time Rewind Settings")]
    [SerializeField] private float rewindDuration = 5f; // Durasi kembali ke masa lalu dalam detik
    [SerializeField] private float cooldownTime = 3f; // Waktu tunggu sebelum bisa menggunakan skill lagi
    [SerializeField] private GameObject rewindEffectPrefab; // Efek visual opsional
    
    [Header("Immunity Settings")]
    [SerializeField] private bool enableRewindImmunity = true; // Toggle immunity feature
    [SerializeField] private float immunityDuration = 2f; // Durasi immunity setelah rewind
    [SerializeField] private Color immunityColor = new Color(0.5f, 0.5f, 1f, 0.7f); // Warna saat immune (biru transparan)
    [SerializeField] private float immunityFlashSpeed = 0.1f; // Kecepatan kelap-kelip saat immune
    
    [Header("Audio")]
    [SerializeField] private AudioClip rewindStartSound;
    [SerializeField] private AudioClip rewindEndSound;
    [SerializeField] private AudioClip immunityStartSound; // Suara saat immunity dimulai
    [SerializeField] private AudioClip immunityEndSound; // Suara saat immunity berakhir
    
    [Header("UI Elements")]
    [SerializeField] private Image cooldownFillImage; // Image yang akan digunakan untuk cooldown fill
    [SerializeField] private TextMeshProUGUI cooldownText; // Text untuk menampilkan waktu cooldown (opsional)
    [SerializeField] private GameObject skillReadyIndicator; // Indikator opsional saat skill siap digunakan
    [SerializeField] private Color readyColor = Color.green; // Warna cooldownFillImage saat skill siap
    [SerializeField] private Color cooldownColor = Color.gray; // Warna cooldownFillImage saat cooldown
    
    // Components
    private PlayerController playerController;
    private Rigidbody2D playerRigidbody;
    private AudioSource audioSource;
    private SpriteRenderer spriteRenderer;
    
    // State tracking
    private bool canUseRewind = true;
    private float cooldownTimer = 0f;
    private bool isRewindActive = false; // Status apakah sedang dalam proses rewind
    private bool isImmune = false; // Status immunity setelah rewind
    private float immunityTimer = 0f;
    private Color originalColor; // Warna original sprite
    private Coroutine immunityFlashCoroutine;
    
    // Time history
    private class TimePoint
    {
        public Vector3 Position;
        public Vector2 Velocity;
        public bool Grounded;
        public PlayerController.JumpState JumpState;
        public float RecordTime;
        
        public TimePoint(Vector3 pos, Vector2 vel, bool grounded, PlayerController.JumpState jumpState, float time)
        {
            Position = pos;
            Velocity = vel;
            Grounded = grounded;
            JumpState = jumpState;
            RecordTime = time;
        }
    }
    
    private List<TimePoint> timeHistory = new List<TimePoint>();
    private InputAction rewindAction;
    
    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerRigidbody = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // Simpan warna original sprite
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
        
        // Buat input action untuk tombol rewind (tombol 1)
        rewindAction = new InputAction("Rewind", binding: "<Keyboard>/1");
        rewindAction.performed += ctx => TryRewind();
        rewindAction.Enable();
        
        // Initialize UI
        InitializeUI();
    }
    
    private void InitializeUI()
    {
        // Periksa apakah UI elements sudah di-assign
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
        // Record time point setiap frame (kecuali saat rewind aktif)
        if (!isRewindActive)
        {
            RecordTimePoint();
        }
        
        // Update cooldown timer jika perlu
        if (!canUseRewind)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0)
            {
                canUseRewind = true;
                OnCooldownComplete();
            }
            
            // Update UI cooldown
            UpdateCooldownUI();
        }
        
        // Update immunity timer
        if (isImmune)
        {
            immunityTimer -= Time.deltaTime;
            if (immunityTimer <= 0)
            {
                EndImmunity();
            }
        }
        
        // Bersihkan time history yang terlalu lama
        CleanupTimeHistory();
    }
    
    private void UpdateCooldownUI()
    {
        // Update fill amount untuk cooldown image
        if (cooldownFillImage != null)
        {
            float fillAmount = cooldownTimer / cooldownTime;
            cooldownFillImage.fillAmount = 1 - fillAmount; // Invert agar fill naik seiring cooldown berkurang
            
            // Update warna jika sedang cooldown
            if (!canUseRewind)
            {
                cooldownFillImage.color = cooldownColor;
            }
        }
        
        // Update text jika ada
        if (cooldownText != null)
        {
            if (!canUseRewind)
            {
                cooldownText.text = cooldownTimer.ToString("F1") + "s"; // Format dengan 1 desimal
            }
        }
        
        // Update indicator jika ada
        if (skillReadyIndicator != null)
        {
            skillReadyIndicator.SetActive(canUseRewind);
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
    
    private void RecordTimePoint()
    {
        // Simpan posisi dan kecepatan pemain saat ini
        TimePoint currentPoint = new TimePoint(
            transform.position,
            playerController.velocity,
            playerController.IsGrounded,
            playerController.jumpState,
            Time.time
        );
        
        timeHistory.Add(currentPoint);
    }
    
    private void CleanupTimeHistory()
    {
        // Bersihkan time history yang lebih lama dari rewindDuration
        float oldestTimeToKeep = Time.time - rewindDuration;
        
        while (timeHistory.Count > 0 && timeHistory[0].RecordTime < oldestTimeToKeep)
        {
            timeHistory.RemoveAt(0);
        }
    }
    
    private void TryRewind()
    {
        if (!canUseRewind || timeHistory.Count == 0 || isRewindActive)
            return;
        
        // Cari time point yang sekitar 5 detik yang lalu
        float targetTime = Time.time - rewindDuration;
        TimePoint targetPoint = null;
        
        // Cari time point terdekat dengan waktu target
        foreach (TimePoint point in timeHistory)
        {
            if (targetPoint == null || Mathf.Abs(point.RecordTime - targetTime) < Mathf.Abs(targetPoint.RecordTime - targetTime))
            {
                targetPoint = point;
            }
        }
        
        if (targetPoint != null)
        {
            StartCoroutine(PerformRewind(targetPoint));
        }
    }
    
    private IEnumerator PerformRewind(TimePoint targetPoint)
    {
        // Mulai proses rewind
        canUseRewind = false;
        cooldownTimer = cooldownTime;
        isRewindActive = true;
        
        // Jika sedang immune, hentikan immunity dulu
        if (isImmune)
        {
            EndImmunity();
        }
        
        // Update UI untuk cooldown dimulai
        UpdateCooldownUI();
        
        // Disable player control selama rewind
        bool wasControlEnabled = playerController.controlEnabled;
        playerController.controlEnabled = false;
        
        // Play rewind sound
        if (audioSource != null && rewindStartSound != null)
        {
            audioSource.PlayOneShot(rewindStartSound);
        }
        
        // Instantiate rewind effect jika ada
        GameObject rewindEffect = null;
        if (rewindEffectPrefab != null)
        {
            rewindEffect = Instantiate(rewindEffectPrefab, transform.position, Quaternion.identity);
            rewindEffect.transform.parent = transform;
        }
        
        // Efek visual rewind (bisa disesuaikan)
        float rewindVisualDuration = 0.5f; // Durasi visual effect
        float elapsed = 0f;
        
        // Animasi rewind
        Vector3 startPos = transform.position;
        Vector2 startVel = playerController.velocity;
        
        while (elapsed < rewindVisualDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / rewindVisualDuration;
            
            // Interpolasi posisi
            transform.position = Vector3.Lerp(startPos, targetPoint.Position, t);
            
            yield return null;
        }
        
        // Apply rewind state
        transform.position = targetPoint.Position;
        playerController.velocity = targetPoint.Velocity;
        playerController.jumpState = targetPoint.JumpState;
        
        // Cleanup rewind effect
        if (rewindEffect != null)
        {
            Destroy(rewindEffect);
        }
        
        // Play end sound
        if (audioSource != null && rewindEndSound != null)
        {
            audioSource.PlayOneShot(rewindEndSound);
        }
        
        // Restore player control
        playerController.controlEnabled = wasControlEnabled;
        
        // End rewind state
        isRewindActive = false;
        
        // Start immunity if enabled
        if (enableRewindImmunity)
        {
            StartImmunity();
        }
        
        yield return null;
    }
    
    /// <summary>
    /// Mulai status immunity setelah rewind
    /// </summary>
    private void StartImmunity()
    {
        isImmune = true;
        immunityTimer = immunityDuration;
        
        Debug.Log($"Player is now immune for {immunityDuration} seconds after time rewind");
        
        // Play immunity start sound
        if (audioSource != null && immunityStartSound != null)
        {
            audioSource.PlayOneShot(immunityStartSound);
        }
        
        // Start visual effect untuk immunity
        if (immunityFlashCoroutine != null)
        {
            StopCoroutine(immunityFlashCoroutine);
        }
        immunityFlashCoroutine = StartCoroutine(ImmunityVisualEffect());
    }
    
    /// <summary>
    /// Akhiri status immunity
    /// </summary>
    private void EndImmunity()
    {
        isImmune = false;
        immunityTimer = 0f;
        
        Debug.Log("Player immunity ended");
        
        // Play immunity end sound
        if (audioSource != null && immunityEndSound != null)
        {
            audioSource.PlayOneShot(immunityEndSound);
        }
        
        // Stop visual effect
        if (immunityFlashCoroutine != null)
        {
            StopCoroutine(immunityFlashCoroutine);
            immunityFlashCoroutine = null;
        }
        
        // Restore original color
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }
    
    /// <summary>
    /// Efek visual saat immune (kelap-kelip dengan warna biru)
    /// </summary>
    private IEnumerator ImmunityVisualEffect()
    {
        while (isImmune)
        {
            // Change to immunity color
            if (spriteRenderer != null)
            {
                spriteRenderer.color = immunityColor;
            }
            
            yield return new WaitForSeconds(immunityFlashSpeed);
            
            // Change back to original color (with some transparency)
            if (spriteRenderer != null)
            {
                Color flashColor = originalColor;
                flashColor.a = 0.7f; // Sedikit transparan
                spriteRenderer.color = flashColor;
            }
            
            yield return new WaitForSeconds(immunityFlashSpeed);
        }
    }
    
    /// <summary>
    /// Method publik untuk mengecek apakah player sedang immune dari time rewind
    /// </summary>
    public bool IsTimeRewindImmune()
    {
        return isImmune;
    }
    
    /// <summary>
    /// Method publik untuk mengecek apakah sedang dalam proses rewind
    /// </summary>
    public bool IsRewindActive()
    {
        return isRewindActive;
    }
    
    /// <summary>
    /// Method publik untuk mendapatkan waktu immunity yang tersisa
    /// </summary>
    public float GetRemainingImmunityTime()
    {
        return isImmune ? immunityTimer : 0f;
    }
    
    /// <summary>
    /// Method untuk memaksa mengakhiri immunity (bisa dipanggil dari script lain jika diperlukan)
    /// </summary>
    public void ForceEndImmunity()
    {
        if (isImmune)
        {
            EndImmunity();
        }
    }
    
    private void OnDestroy()
    {
        // Clean up action
        if (rewindAction != null)
        {
            rewindAction.Disable();
        }
        
        // Stop coroutine jika masih berjalan
        if (immunityFlashCoroutine != null)
        {
            StopCoroutine(immunityFlashCoroutine);
        }
    }
}