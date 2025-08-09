using UnityEngine;
using TMPro;

public enum EnemyCountMode
{
    AllInScene,     // Hitung semua musuh di scene
    AreaSpecific,   // Hitung musuh dalam area tertentu
    ManualCount     // Set jumlah musuh secara manual
}

public class EnemyBarrier : MonoBehaviour
{
    [Header("Barrier Settings")]
    [Tooltip("Apakah barrier aktif saat game dimulai")]
    public bool startActive = true;
    
    [Tooltip("Tag musuh yang harus dikalahkan")]
    public string enemyTag = "Enemy";
    
    [Tooltip("Mode penghitungan musuh")]
    public EnemyCountMode countMode = EnemyCountMode.AllInScene;
    
    [Tooltip("Jumlah musuh manual (hanya untuk Manual Count mode)")]
    public int manualEnemyCount = 0;
    
    [Header("Area-Specific Enemy Counting")]
    [Tooltip("Jika tidak menghitung semua musuh, tentukan area untuk menghitung musuh")]
    public Transform areaCenter;
    public float areaRadius = 10f;
    
    [Header("Visual Components")]
    [Tooltip("GameObject barrier yang akan diaktifkan/nonaktifkan")]
    public GameObject barrierVisual;
    
    [Tooltip("Collider yang memblokir player")]
    public Collider2D barrierCollider;
    
    [Header("UI Feedback")]
    [Tooltip("Text untuk menampilkan progress musuh")]
    public TextMeshProUGUI progressText;
    
    [Tooltip("Text untuk menampilkan pesan saat barrier aktif")]
    public TextMeshProUGUI messageText;
    
    [Tooltip("Pesan yang ditampilkan saat barrier masih aktif")]
    public string blockedMessage = "Kalahkan semua musuh untuk melanjutkan!";
    
    [Header("Popup UI")]
    [Tooltip("Reference ke BarrierPopupUI")]
    public BarrierPopupUI popupUI;
    
    [Tooltip("Pesan popup saat player menabrak barrier")]
    public string popupMessage = "Jalan terblokir! Kalahkan semua musuh terlebih dahulu.";
    
    [Tooltip("Cooldown popup agar tidak spam")]
    public float popupCooldown = 2f;
    
    [Header("Effects")]
    [Tooltip("Efek partikel saat barrier hilang (opsional)")]
    public ParticleSystem deactivationEffect;
    
    [Tooltip("Audio saat barrier hilang (opsional)")]
    public AudioSource deactivationSound;
    
    [Header("Animation")]
    [Tooltip("Animator untuk animasi barrier (opsional)")]
    public Animator barrierAnimator;
    
    [Header("Debug")]
    [Tooltip("Enable debug logs")]
    public bool enableDebug = true;
    
    // Private variables
    private int totalEnemies = 0;
    private int enemiesKilled = 0;
    private bool isBarrierActive = true;
    private bool hasBeenDeactivated = false;
    private float lastPopupTime = 0f;
    
    private void Start()
    {
        DebugLog("EnemyBarrier Start() called");
        
        // Setup initial state
        isBarrierActive = startActive;
        
        // Get components if not assigned
        if (barrierCollider == null)
        {
            barrierCollider = GetComponent<Collider2D>();
            DebugLog($"Auto-assigned barrierCollider: {barrierCollider != null}");
        }
        
        if (barrierVisual == null)
        {
            barrierVisual = gameObject;
            DebugLog("Auto-assigned barrierVisual to gameObject");
        }
        
        // Get popup UI if not assigned
        if (popupUI == null)
        {
            popupUI = FindObjectOfType<BarrierPopupUI>();
            DebugLog($"Auto-found BarrierPopupUI: {popupUI != null}");
            
            // Try using singleton instance
            if (popupUI == null && BarrierPopupUI.Instance != null)
            {
                popupUI = BarrierPopupUI.Instance;
                DebugLog("Using BarrierPopupUI singleton instance");
            }
        }
        
        // Verify collider setup
        if (barrierCollider != null)
        {
            // Make sure it's set as trigger for OnTriggerEnter2D to work
            if (!barrierCollider.isTrigger)
            {
                DebugLog("Warning: barrierCollider is not set as trigger. OnTriggerEnter2D won't work!");
            }
            DebugLog($"Collider setup: isTrigger={barrierCollider.isTrigger}, enabled={barrierCollider.enabled}");
        }
        
        // Count enemies
        CountEnemies();
        
        // Update initial state
        UpdateBarrierState();
        UpdateUI();
        
        // Subscribe to enemy kill events if using EnemyKillCounter
        if (countMode == EnemyCountMode.AllInScene && EnemyKillCounter.Instance != null)
        {
            // Gunakan EnemyKillCounter untuk tracking global
            InvokeRepeating(nameof(CheckEnemyCount), 0.5f, 0.5f);
            DebugLog("Using EnemyKillCounter for tracking");
        }
        else
        {
            // Manual tracking untuk area tertentu atau manual count
            InvokeRepeating(nameof(CheckEnemyCountManual), 0.5f, 0.5f);
            DebugLog("Using manual enemy tracking");
        }
        
        DebugLog($"EnemyBarrier initialized - Active: {isBarrierActive}, Total Enemies: {totalEnemies}");
    }
    
    private void CountEnemies()
    {
        switch (countMode)
        {
            case EnemyCountMode.AllInScene:
                // Hitung semua musuh di scene
                GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
                totalEnemies = enemies.Length;
                break;
                
            case EnemyCountMode.AreaSpecific:
                // Hitung musuh dalam area tertentu
                totalEnemies = 0;
                GameObject[] allEnemies = GameObject.FindGameObjectsWithTag(enemyTag);
                
                foreach (GameObject enemy in allEnemies)
                {
                    if (IsEnemyInArea(enemy.transform.position))
                    {
                        totalEnemies++;
                    }
                }
                break;
                
            case EnemyCountMode.ManualCount:
                // Gunakan jumlah manual
                totalEnemies = manualEnemyCount;
                break;
        }
        
        DebugLog($"EnemyBarrier: Found {totalEnemies} enemies to defeat (Mode: {countMode})");
    }
    
    private bool IsEnemyInArea(Vector3 enemyPosition)
    {
        if (areaCenter == null) return true;
        
        float distance = Vector3.Distance(areaCenter.position, enemyPosition);
        return distance <= areaRadius;
    }
    
    private void CheckEnemyCount()
    {
        if (!isBarrierActive || hasBeenDeactivated) return;
        
        // Gunakan EnemyKillCounter untuk tracking
        if (EnemyKillCounter.Instance != null)
        {
            enemiesKilled = EnemyKillCounter.Instance.GetEnemiesKilled();
            totalEnemies = EnemyKillCounter.Instance.GetTotalEnemies();
        }
        
        CheckIfShouldDeactivate();
    }
    
    private void CheckEnemyCountManual()
    {
        if (!isBarrierActive || hasBeenDeactivated) return;
        
        if (countMode == EnemyCountMode.ManualCount)
        {
            // Untuk manual count, gunakan EnemyKillCounter jika ada
            if (EnemyKillCounter.Instance != null)
            {
                enemiesKilled = EnemyKillCounter.Instance.GetEnemiesKilled();
            }
        }
        else
        {
            // Manual counting untuk area tertentu
            int currentEnemyCount = 0;
            GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
            
            foreach (GameObject enemy in enemies)
            {
                if (enemy != null && enemy.activeInHierarchy)
                {
                    // Check jika musuh masih hidup
                    SkeletonController skeleton = enemy.GetComponent<SkeletonController>();
                    if (skeleton != null && !skeleton.IsDead())
                    {
                        if (countMode == EnemyCountMode.AreaSpecific)
                        {
                            // Hanya hitung jika dalam area
                            if (IsEnemyInArea(enemy.transform.position))
                            {
                                currentEnemyCount++;
                            }
                        }
                        else
                        {
                            currentEnemyCount++;
                        }
                    }
                }
            }
            
            enemiesKilled = totalEnemies - currentEnemyCount;
        }
        
        CheckIfShouldDeactivate();
    }
    
    private void CheckIfShouldDeactivate()
    {
        UpdateUI();
        
        if (enemiesKilled >= totalEnemies && totalEnemies > 0)
        {
            DeactivateBarrier();
        }
    }
    
    private void DeactivateBarrier()
    {
        if (hasBeenDeactivated) return;
        
        hasBeenDeactivated = true;
        isBarrierActive = false;
        
        DebugLog("EnemyBarrier: All enemies defeated! Deactivating barrier.");
        
        // Play effects
        if (deactivationEffect != null)
            deactivationEffect.Play();
        
        if (deactivationSound != null)
            deactivationSound.Play();
        
        // Trigger animation
        if (barrierAnimator != null)
            barrierAnimator.SetTrigger("Deactivate");
        
        // Update barrier state
        UpdateBarrierState();
        UpdateUI();
        
        // Optional: Add delay before fully removing barrier
        Invoke(nameof(CompleteDeactivation), 2f);
    }
    
    private void CompleteDeactivation()
    {
        // Completely disable barrier
        if (barrierVisual != null)
            barrierVisual.SetActive(false);
        
        if (barrierCollider != null)
            barrierCollider.enabled = false;
        
        DebugLog("Barrier completely deactivated");
    }
    
    private void UpdateBarrierState()
    {
        // Update visual
        if (barrierVisual != null)
            barrierVisual.SetActive(isBarrierActive);
        
        // Update collider
        if (barrierCollider != null)
            barrierCollider.enabled = isBarrierActive;
        
        DebugLog($"Barrier state updated - Active: {isBarrierActive}");
    }
    
    private void UpdateUI()
    {
        // Update progress text
        if (progressText != null)
        {
            if (totalEnemies > 0)
                progressText.text = $"Musuh: {enemiesKilled}/{totalEnemies}";
            else
                progressText.text = "";
        }
        
        // Update message text
        if (messageText != null)
        {
            if (isBarrierActive && totalEnemies > 0)
            {
                messageText.text = blockedMessage;
                messageText.gameObject.SetActive(true);
            }
            else
            {
                messageText.gameObject.SetActive(false);
            }
        }
    }
    
    private void ShowBarrierPopup()
    {
        DebugLog($"ShowBarrierPopup called - Cooldown check: {Time.time - lastPopupTime} >= {popupCooldown}");
        
        // Check cooldown
        if (Time.time - lastPopupTime < popupCooldown)
        {
            DebugLog("Popup on cooldown, skipping");
            return;
        }
        
        if (popupUI != null)
        {
            DebugLog($"Showing popup: {popupMessage}, {enemiesKilled}/{totalEnemies}");
            // Show popup dengan informasi progress
            popupUI.ShowPopup(popupMessage, enemiesKilled, totalEnemies);
            lastPopupTime = Time.time;
        }
        else
        {
            DebugLog("PopupUI is null! Cannot show popup.");
            // Fallback ke debug log
            Debug.Log($"Barrier blocked! Enemies remaining: {totalEnemies - enemiesKilled}");
        }
    }
    
    // Public methods untuk kontrol manual
    public void ForceDeactivate()
    {
        DeactivateBarrier();
    }
    
    public void ResetBarrier()
    {
        hasBeenDeactivated = false;
        isBarrierActive = startActive;
        enemiesKilled = 0;
        lastPopupTime = 0f;
        
        CountEnemies();
        UpdateBarrierState();
        UpdateUI();
        
        DebugLog("Barrier reset");
    }
    
    // Test method untuk debugging
    [ContextMenu("Test Barrier Popup")]
    public void TestBarrierPopup()
    {
        DebugLog("Testing barrier popup manually");
        ShowBarrierPopup();
    }
    
    // Collision detection untuk feedback
    private void OnTriggerEnter2D(Collider2D other)
    {
        DebugLog($"OnTriggerEnter2D: {other.name} (Tag: {other.tag})");
        
        if (isBarrierActive && other.CompareTag("Player"))
        {
            DebugLog("Player hit barrier - showing popup");
            
            // Show popup UI
            ShowBarrierPopup();
            
            // Optional: Add visual feedback saat player menyentuh barrier
            if (barrierAnimator != null)
                barrierAnimator.SetTrigger("Hit");
        }
    }
    
    // Alternative collision detection jika menggunakan regular collider
    private void OnCollisionEnter2D(Collision2D collision)
    {
        DebugLog($"OnCollisionEnter2D: {collision.gameObject.name} (Tag: {collision.gameObject.tag})");
        
        if (isBarrierActive && collision.gameObject.CompareTag("Player"))
        {
            DebugLog("Player collided with barrier - showing popup");
            
            // Show popup UI
            ShowBarrierPopup();
            
            // Optional: Add visual feedback saat player menyentuh barrier
            if (barrierAnimator != null)
                barrierAnimator.SetTrigger("Hit");
        }
    }
    
    // Debug logging method
    private void DebugLog(string message)
    {
        if (enableDebug)
        {
            Debug.Log($"[EnemyBarrier] {message}");
        }
    }
    
    // Gizmos untuk visualisasi area di editor
    private void OnDrawGizmosSelected()
    {
        // Draw barrier position
        Gizmos.color = isBarrierActive ? Color.red : Color.green;
        Gizmos.DrawWireCube(transform.position, transform.localScale);
        
        // Draw area radius jika menggunakan area-specific counting
        if (countMode == EnemyCountMode.AreaSpecific && areaCenter != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(areaCenter.position, areaRadius);
        }
    }
    
    // Properties untuk akses dari script lain
    public bool IsActive => isBarrierActive;
    public int TotalEnemies => totalEnemies;
    public int EnemiesKilled => enemiesKilled;
    public float Progress => totalEnemies > 0 ? (float)enemiesKilled / totalEnemies : 0f;
}