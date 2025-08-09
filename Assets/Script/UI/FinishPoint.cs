using UnityEngine;
using TMPro;
using Platformer.Mechanics;

public class FinishPoint : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI statusText;
    public GameObject finishPointUI;
    
    [Header("Visual Feedback")]
    public SpriteRenderer finishPointSprite;
    public Color lockedColor = Color.red;
    public Color unlockedColor = Color.green;
    public ParticleSystem unlockEffect;
    
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip lockedSound;
    public AudioClip unlockedSound;
    public AudioClip levelCompleteSound;
    
    [Header("Animation")]
    public Animator animator;
    
    [Header("Settings")]
    public string nextSceneName = "Level 2";
    public float levelCompleteDelay = 1f;
    
    [Header("Debug & Safety")]
    public bool debugMode = true;
    public bool requireAllEnemiesKilled = true; // Toggle untuk testing
    [SerializeField] private bool forceShowEnemyCount = true; // Selalu tampilkan enemy count
    
    private bool isUnlocked = false;
    private bool playerInRange = false;
    private bool levelCompleting = false;
    private bool hasTriggeredVictory = false; // Prevent multiple victory triggers
    
    // Cache untuk performa
    private EnemyKillCounter killCounter;
    private int lastKnownKilledCount = -1;
    private int lastKnownTotalCount = -1;

    private void Start()
    {
        InitializeComponents();
        InitializeState();
        CacheEnemyCounter();
        
        if (debugMode)
        {
            Debug.Log($"🔍 FinishPoint Start - Enemies Required: {requireAllEnemiesKilled}");
            LogEnemyStatus();
        }
    }

    private void InitializeComponents()
    {
        if (finishPointSprite == null)
            finishPointSprite = GetComponent<SpriteRenderer>();
        
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
            
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void InitializeState()
    {
        UpdateFinishPointState();
        
        if (finishPointUI != null)
            finishPointUI.SetActive(false);
            
        // CRITICAL: Pastikan Victory Panel TIDAK aktif di start
        GameObject victoryPanel = GameObject.Find("PanelVictory");
        if (victoryPanel != null && victoryPanel.activeInHierarchy)
        {
            Debug.LogError("🚨 CRITICAL: Victory Panel is active at start! Force hiding...");
            victoryPanel.SetActive(false);
        }
    }

    private void CacheEnemyCounter()
    {
        killCounter = EnemyKillCounter.Instance;
        if (killCounter != null)
        {
            lastKnownTotalCount = killCounter.GetTotalEnemies();
            lastKnownKilledCount = killCounter.GetEnemiesKilled();
        }
    }

    private void Update()
    {
        // Check for Victory Panel yang tidak seharusnya aktif
        CheckForUnauthorizedVictory();
        
        // Update enemy status jika ada perubahan
        if (UpdateEnemyStatus())
        {
            CheckUnlockCondition();
        }
        
        // Update UI jika player dalam range
        if (playerInRange && finishPointUI != null && finishPointUI.activeInHierarchy)
        {
            UpdateStatusUI();
        }
    }

    private void CheckForUnauthorizedVictory()
    {
        // Cek apakah Victory Panel aktif tanpa izin
        GameObject victoryPanel = GameObject.Find("PanelVictory");
        if (victoryPanel != null && victoryPanel.activeInHierarchy && !hasTriggeredVictory)
        {
            Debug.LogError("🚨 UNAUTHORIZED VICTORY PANEL DETECTED! Force hiding...");
            victoryPanel.SetActive(false);
            
            // Reset player movement jika terkena bug
            EnablePlayerMovement();
        }
    }

    private bool UpdateEnemyStatus()
    {
        if (killCounter == null)
        {
            killCounter = EnemyKillCounter.Instance;
            return false;
        }
        
        int currentKilled = killCounter.GetEnemiesKilled();
        int currentTotal = killCounter.GetTotalEnemies();
        
        bool hasChanged = (currentKilled != lastKnownKilledCount || currentTotal != lastKnownTotalCount);
        
        if (hasChanged)
        {
            if (debugMode)
            {
                Debug.Log($"📊 Enemy status changed: {lastKnownKilledCount} → {currentKilled} killed, {lastKnownTotalCount} → {currentTotal} total");
            }
            
            lastKnownKilledCount = currentKilled;
            lastKnownTotalCount = currentTotal;
        }
        
        return hasChanged;
    }

    private void CheckUnlockCondition()
    {
        if (isUnlocked || killCounter == null) return;
        
        int killed = killCounter.GetEnemiesKilled();
        int total = killCounter.GetTotalEnemies();
        
        // STRICT CONDITION: Harus ada musuh DAN semua harus mati
        bool shouldUnlock = false;
        
        if (requireAllEnemiesKilled)
        {
            // Mode normal: butuh semua musuh mati
            shouldUnlock = (total > 0 && killed >= total);
            
            if (debugMode && total > 0)
            {
                Debug.Log($"🎯 Unlock Check: {killed}/{total} killed. Should unlock: {shouldUnlock}");
            }
        }
        else
        {
            // Mode testing: bisa unlock tanpa musuh
            shouldUnlock = true;
            if (debugMode)
                Debug.Log("🧪 Testing mode: Auto-unlock enabled");
        }
        
        if (shouldUnlock)
        {
            UnlockFinishPoint();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        
        playerInRange = true;
        
        if (debugMode)
        {
            Debug.Log($"👤 Player entered finish point");
            LogEnemyStatus();
            Debug.Log($"🔓 Unlock status: {isUnlocked}, Level completing: {levelCompleting}");
        }
        
        // Show status UI
        if (finishPointUI != null)
            finishPointUI.SetActive(true);
        
        UpdateStatusUI();
        PlayStatusSound();
        
        // CRITICAL CHECK: Hanya complete jika benar-benar unlocked
        if (CanCompleteLevel())
        {
            StartLevelComplete();
        }
        else
        {
            if (debugMode)
                Debug.Log("❌ Cannot complete level - conditions not met");
        }
    }

    private bool CanCompleteLevel()
    {
        // Semua kondisi harus terpenuhi
        bool playerReady = playerInRange;
        bool finishUnlocked = isUnlocked;
        bool notCompleting = !levelCompleting;
        bool notTriggered = !hasTriggeredVictory;
        bool enemiesDefeated = true;
        
        if (requireAllEnemiesKilled && killCounter != null)
        {
            int killed = killCounter.GetEnemiesKilled();
            int total = killCounter.GetTotalEnemies();
            enemiesDefeated = (total > 0 && killed >= total);
        }
        
        bool canComplete = playerReady && finishUnlocked && notCompleting && notTriggered && enemiesDefeated;
        
        if (debugMode && !canComplete)
        {
            Debug.Log($"🚫 Cannot complete level:");
            Debug.Log($"   Player in range: {playerReady}");
            Debug.Log($"   Finish unlocked: {finishUnlocked}");
            Debug.Log($"   Not completing: {notCompleting}");
            Debug.Log($"   Not triggered: {notTriggered}");
            Debug.Log($"   Enemies defeated: {enemiesDefeated}");
        }
        
        return canComplete;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            
            if (debugMode)
                Debug.Log("👤 Player exited finish point");
            
            if (finishPointUI != null)
                finishPointUI.SetActive(false);
        }
    }

    private void UnlockFinishPoint()
    {
        if (isUnlocked) return;
        
        isUnlocked = true;
        
        Debug.Log("🎉 Finish Point Unlocked! All enemies defeated.");
        LogEnemyStatus();
        
        UpdateFinishPointState();
        
        if (unlockEffect != null)
            unlockEffect.Play();
        
        if (audioSource != null && unlockedSound != null)
            audioSource.PlayOneShot(unlockedSound);
        
        if (animator != null)
            animator.SetTrigger("Unlock");
        
        // Jika player sudah di dalam area, cek apakah bisa complete
        if (playerInRange && CanCompleteLevel())
        {
            StartLevelComplete();
        }
    }

    private void UpdateFinishPointState()
    {
        if (finishPointSprite != null)
        {
            finishPointSprite.color = isUnlocked ? unlockedColor : lockedColor;
        }
        
        if (animator != null)
        {
            animator.SetBool("IsUnlocked", isUnlocked);
        }
    }

    private void UpdateStatusUI()
    {
        if (statusText == null) return;
        
        if (killCounter == null)
        {
            statusText.text = "<color=red>ERROR:</color>\nKill Counter not found!";
            return;
        }
        
        int killed = killCounter.GetEnemiesKilled();
        int total = killCounter.GetTotalEnemies();
        
        if (isUnlocked)
        {
            statusText.text = $"<color=green>✅ LEVEL COMPLETE!</color>\nAll enemies defeated ({killed}/{total})";
        }
        else
        {
            int remaining = total - killed;
            string statusColor = remaining > 0 ? "red" : "green";
            statusText.text = $"<color={statusColor}>🎯 DEFEAT ALL ENEMIES</color>\nRemaining: <color=yellow>{remaining}</color>\nProgress: {killed}/{total}";
        }
        
        // Force show enemy count jika enabled
        if (forceShowEnemyCount)
        {
            statusText.text += $"\n<size=10><color=gray>Debug: {killed}/{total}</color></size>";
        }
    }

    private void PlayStatusSound()
    {
        if (audioSource == null) return;
        
        if (isUnlocked && unlockedSound != null)
        {
            audioSource.PlayOneShot(unlockedSound);
        }
        else if (!isUnlocked && lockedSound != null)
        {
            audioSource.PlayOneShot(lockedSound);
        }
    }

    private void StartLevelComplete()
    {
        if (levelCompleting || hasTriggeredVictory)
        {
            Debug.LogWarning("⚠️ Level completion already in progress!");
            return;
        }
        
        // FINAL SAFETY CHECK
        if (requireAllEnemiesKilled && killCounter != null)
        {
            int killed = killCounter.GetEnemiesKilled();
            int total = killCounter.GetTotalEnemies();
            
            if (killed < total)
            {
                Debug.LogError($"🚨 CRITICAL ERROR: Attempting to complete with {killed}/{total} enemies killed!");
                
                // Reset unlock status
                isUnlocked = false;
                UpdateFinishPointState();
                return;
            }
        }
        
        levelCompleting = true;
        hasTriggeredVictory = true;
        
        Debug.Log("🏆 Level Complete! Starting victory sequence...");
        LogEnemyStatus();
        
        if (audioSource != null && levelCompleteSound != null)
            audioSource.PlayOneShot(levelCompleteSound);
        
        if (animator != null)
            animator.SetTrigger("LevelComplete");
        
        DisablePlayerMovement();
        
        Invoke(nameof(ShowVictoryUI), levelCompleteDelay);
    }

    private void DisablePlayerMovement()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var playerController = player.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.controlEnabled = false;
                if (debugMode)
                    Debug.Log("🔒 Player movement disabled");
            }
        }
    }

    private void EnablePlayerMovement()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var playerController = player.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.controlEnabled = true;
                if (debugMode)
                    Debug.Log("🔓 Player movement enabled");
            }
        }
    }

    private void ShowVictoryUI()
    {
        Debug.Log("🎊 Showing Victory UI...");
        
        VictoryUIManager victoryManager = FindObjectOfType<VictoryUIManager>();
        if (victoryManager != null)
        {
            victoryManager.SetNextSceneName(nextSceneName);
        }
        
        VictoryUIManager.ShowVictoryUI();
    }

    private void LogEnemyStatus()
    {
        if (killCounter != null)
        {
            int killed = killCounter.GetEnemiesKilled();
            int total = killCounter.GetTotalEnemies();
            Debug.Log($"📊 Enemy Status: {killed}/{total} killed");
        }
        else
        {
            Debug.LogWarning("📊 Enemy Status: Kill Counter not found!");
        }
    }

    // Context Menu Methods untuk debugging
    [ContextMenu("🔍 Check Enemy Status")]
    public void CheckEnemyStatus()
    {
        LogEnemyStatus();
        Debug.Log($"Finish Point Status - Unlocked: {isUnlocked}, Player in range: {playerInRange}, Level completing: {levelCompleting}");
    }

    [ContextMenu("🔧 Force Unlock (DEBUG)")]
    public void ForceUnlock()
    {
        Debug.Log("🔧 Force unlocking finish point (DEBUG MODE)");
        requireAllEnemiesKilled = false;
        UnlockFinishPoint();
    }

    [ContextMenu("🚨 Emergency Reset")]
    public void EmergencyReset()
    {
        Debug.Log("🚨 Emergency reset triggered!");
        
        isUnlocked = false;
        levelCompleting = false;
        hasTriggeredVictory = false;
        
        UpdateFinishPointState();
        
        if (finishPointUI != null)
            finishPointUI.SetActive(false);
        
        // Force hide victory panel
        GameObject victoryPanel = GameObject.Find("PanelVictory");
        if (victoryPanel != null)
            victoryPanel.SetActive(false);
        
        EnablePlayerMovement();
        Time.timeScale = 1f;
        
        requireAllEnemiesKilled = true; // Reset to normal mode
    }

    // Getter methods
    public bool IsUnlocked() => isUnlocked;
    public bool IsPlayerInRange() => playerInRange;
    public bool IsLevelCompleting() => levelCompleting;
    public bool HasTriggeredVictory() => hasTriggeredVictory;
}