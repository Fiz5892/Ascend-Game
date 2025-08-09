using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ArenaLockSystem : MonoBehaviour
{
    [Header("Arena Lock Settings")]
    [Tooltip("Collider yang berfungsi sebagai penghalang arena")]
    public Collider2D arenaBarrier;
    
    [Tooltip("Minimum jumlah musuh untuk menonaktifkan penghalang")]
    public int minimumEnemiesForLock = 9;
    
    [Header("Visual Barrier Settings")]
    [Tooltip("GameObject visual barrier (SpriteRenderer, Image, atau GameObject lainnya)")]
    public GameObject barrierVisual;
    
    [Tooltip("Fade out visual barrier secara bertahap")]
    public bool enableVisualFade = true;
    
    [Tooltip("Durasi animasi fade out untuk visual barrier")]
    public float visualFadeDuration = 1f;
    
    [Header("Player Detection")]
    [Tooltip("Jarak untuk mendeteksi pemain mendekati penghalang")]
    public float playerDetectionRange = 3f;
    
    [Tooltip("Layer mask untuk player")]
    public LayerMask playerLayerMask = 1;
    
    [Header("UI Warning System")]
    [Tooltip("Canvas Group untuk UI peringatan")]
    public CanvasGroup warningUI;
    
    [Tooltip("Text component untuk pesan peringatan")]
    public TextMeshProUGUI warningText = null;
    
    [Tooltip("Pesan yang ditampilkan saat pemain mendekati")]
    [TextArea(2, 4)]
    public string warningMessage = "Kalahkan semua musuh sebelum memasuki area bos!";
    
    [Header("Animation Settings")]
    [Tooltip("Durasi animasi fade untuk UI")]
    public float fadeDuration = 0.5f;
    
    [Tooltip("Efek pulse pada warning text")]
    public bool enableTextPulse = true;
    
    [Tooltip("Kecepatan pulse text")]
    public float pulseSpeed = 2f;
    
    [Header("Audio")]
    [Tooltip("Audio source untuk efek suara")]
    public AudioSource audioSource;
    
    [Tooltip("Sound effect ketika penghalang dinonaktifkan")]
    public AudioClip barrierDisabledSound;
    
    [Tooltip("Sound effect ketika pemain mendekati penghalang")]
    public AudioClip warningSound;
    
    [Header("Physics")]
    [Tooltip("Kekuatan dorongan saat pemain menyentuh penghalang aktif")]
    public float pushBackForce = 100f;
    
    // Private variables
    private Transform player;
    private bool isBarrierActive = true;
    private bool isPlayerNearBarrier = false;
    private bool isUIVisible = false;
    private Coroutine fadeCoroutine;
    private Coroutine pulseCoroutine;
    private Coroutine visualFadeCoroutine;
    
    // Visual barrier components
    private SpriteRenderer barrierSpriteRenderer;
    private CanvasGroup barrierCanvasGroup;
    private Renderer barrierRenderer;
    
    // Caching untuk optimasi
    private int lastEnemyCount = -1;
    private float lastPlayerDistanceCheck = 0f;
    private const float DISTANCE_CHECK_INTERVAL = 0.1f; // Check setiap 0.1 detik
    
    private void Start()
    {
        InitializeSystem();
    }
    
    private void InitializeSystem()
    {
        // Find player reference
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            Debug.Log("Player found: " + playerObj.name);
        }
        else
        {
            Debug.LogError("ArenaLockSystem: Player not found! Make sure player has 'Player' tag.");
        }
        
        // Validate arena barrier
        if (arenaBarrier == null)
        {
            Debug.LogError("ArenaLockSystem: Arena Barrier not assigned!");
            return;
        }
        
        // Ensure barrier is not a trigger
        if (arenaBarrier.isTrigger)
        {
            Debug.LogWarning("ArenaLockSystem: Arena Barrier is set as trigger! Disabling trigger mode.");
            arenaBarrier.isTrigger = false;
        }
        
        // Initialize visual barrier components
        InitializeVisualBarrier();
        
        // Setup warning UI
        if (warningUI != null)
        {
            warningUI.alpha = 0f;
            warningUI.gameObject.SetActive(false);
            
            if (warningText != null && !string.IsNullOrEmpty(warningMessage))
            {
                warningText.text = warningMessage;
            }
        }
        
        // Setup audio source if not assigned
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        // Initial barrier state check
        ForceUpdateBarrierState();
        
        Debug.Log("ArenaLockSystem initialized successfully!");
    }
    
    private void InitializeVisualBarrier()
    {
        if (barrierVisual == null) return;
        
        // Cari komponen visual yang bisa di-fade
        barrierSpriteRenderer = barrierVisual.GetComponent<SpriteRenderer>();
        barrierCanvasGroup = barrierVisual.GetComponent<CanvasGroup>();
        barrierRenderer = barrierVisual.GetComponent<Renderer>();
        
        // Jika tidak ada komponen yang ditemukan, coba cari di children
        if (barrierSpriteRenderer == null && barrierCanvasGroup == null && barrierRenderer == null)
        {
            barrierSpriteRenderer = barrierVisual.GetComponentInChildren<SpriteRenderer>();
            barrierCanvasGroup = barrierVisual.GetComponentInChildren<CanvasGroup>();
            barrierRenderer = barrierVisual.GetComponentInChildren<Renderer>();
        }
        
        // Pastikan visual barrier terlihat di awal
        SetVisualBarrierVisibility(true);
        
        Debug.Log($"Visual barrier components found - SpriteRenderer: {barrierSpriteRenderer != null}, CanvasGroup: {barrierCanvasGroup != null}, Renderer: {barrierRenderer != null}");
    }
    
    private void Update()
    {
        if (player == null || arenaBarrier == null) return;
        
        // Optimized distance checking - hanya check setiap interval
        if (Time.time - lastPlayerDistanceCheck >= DISTANCE_CHECK_INTERVAL)
        {
            CheckPlayerProximity();
            lastPlayerDistanceCheck = Time.time;
        }
        
        // Update barrier state jika jumlah musuh berubah
        UpdateBarrierState();
    }
    
    private void UpdateBarrierState()
    {
        if (EnemyKillCounter.Instance == null)
        {
            Debug.LogError("EnemyKillCounter.Instance is null!");
            return;
        }

        int totalEnemies = EnemyKillCounter.Instance.GetTotalEnemies();
        int enemiesKilled = EnemyKillCounter.Instance.GetEnemiesKilled();
        int remainingEnemies = totalEnemies - enemiesKilled;

        Debug.Log($"Total Enemies: {totalEnemies}, Enemies Killed: {enemiesKilled}, Remaining: {remainingEnemies}, Barrier Active: {isBarrierActive}");

        if (remainingEnemies != lastEnemyCount)
        {
            lastEnemyCount = remainingEnemies;

            bool shouldBarrierBeActive = enemiesKilled < minimumEnemiesForLock;

            if (isBarrierActive != shouldBarrierBeActive)
            {
                isBarrierActive = shouldBarrierBeActive;
                arenaBarrier.enabled = isBarrierActive;

                Debug.Log($"Arena barrier {(isBarrierActive ? "activated" : "deactivated")}. Enemies Killed: {enemiesKilled}, Required: {minimumEnemiesForLock}");

                // Handle visual barrier
                if (!isBarrierActive)
                {
                    // Barrier dinonaktifkan - sembunyikan visual
                    if (enableVisualFade)
                    {
                        StartVisualBarrierFadeOut();
                    }
                    else
                    {
                        SetVisualBarrierVisibility(false);
                    }
                    
                    if (barrierDisabledSound != null && audioSource != null)
                    {
                        audioSource.PlayOneShot(barrierDisabledSound);
                    }
                }
                else
                {
                    // Barrier diaktifkan - tampilkan visual
                    SetVisualBarrierVisibility(true);
                }

                if (!isBarrierActive && isUIVisible)
                {
                    HideWarningUI();
                }
            }
        }
    }
    
    private void SetVisualBarrierVisibility(bool visible)
    {
        if (barrierVisual == null) return;
        
        // Stop fade coroutine jika sedang berjalan
        if (visualFadeCoroutine != null)
        {
            StopCoroutine(visualFadeCoroutine);
            visualFadeCoroutine = null;
        }
        
        float alpha = visible ? 1f : 0f;
        
        // Set visibility untuk berbagai jenis komponen
        if (barrierCanvasGroup != null)
        {
            barrierCanvasGroup.alpha = alpha;
        }
        
        if (barrierSpriteRenderer != null)
        {
            Color color = barrierSpriteRenderer.color;
            color.a = alpha;
            barrierSpriteRenderer.color = color;
        }
        
        if (barrierRenderer != null && barrierRenderer.material != null)
        {
            Color color = barrierRenderer.material.color;
            color.a = alpha;
            barrierRenderer.material.color = color;
        }
        
        // Set active state sebagai fallback
        barrierVisual.SetActive(visible);
    }
    
    private void StartVisualBarrierFadeOut()
    {
        if (barrierVisual == null) return;
        
        if (visualFadeCoroutine != null)
        {
            StopCoroutine(visualFadeCoroutine);
        }
        
        visualFadeCoroutine = StartCoroutine(FadeOutVisualBarrier());
    }
    
    private IEnumerator FadeOutVisualBarrier()
    {
        float elapsedTime = 0f;
        float startAlpha = 1f;
        
        // Get initial alpha values
        if (barrierCanvasGroup != null)
            startAlpha = barrierCanvasGroup.alpha;
        else if (barrierSpriteRenderer != null)
            startAlpha = barrierSpriteRenderer.color.a;
        else if (barrierRenderer != null && barrierRenderer.material != null)
            startAlpha = barrierRenderer.material.color.a;
        
        while (elapsedTime < visualFadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / visualFadeDuration;
            float easedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
            float currentAlpha = Mathf.Lerp(startAlpha, 0f, easedTime);
            
            // Apply alpha to all components
            if (barrierCanvasGroup != null)
            {
                barrierCanvasGroup.alpha = currentAlpha;
            }
            
            if (barrierSpriteRenderer != null)
            {
                Color color = barrierSpriteRenderer.color;
                color.a = currentAlpha;
                barrierSpriteRenderer.color = color;
            }
            
            if (barrierRenderer != null && barrierRenderer.material != null)
            {
                Color color = barrierRenderer.material.color;
                color.a = currentAlpha;
                barrierRenderer.material.color = color;
            }
            
            yield return null;
        }
        
        // Ensure final alpha is 0 and deactivate
        SetVisualBarrierVisibility(false);
        visualFadeCoroutine = null;
        
        Debug.Log("Visual barrier fade out completed");
    }
    
    private void CheckPlayerProximity()
    {
        if (!isBarrierActive) return;
        
        // Hitung jarak player ke barrier
        float distanceToBarrier = Vector2.Distance(player.position, arenaBarrier.bounds.center);
        bool playerNearBarrier = distanceToBarrier <= playerDetectionRange;
        
        // Update UI berdasarkan kedekatan pemain
        if (playerNearBarrier && !isPlayerNearBarrier)
        {
            isPlayerNearBarrier = true;
            ShowWarningUI();
            
            if (warningSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(warningSound);
            }
        }
        else if (!playerNearBarrier && isPlayerNearBarrier)
        {
            isPlayerNearBarrier = false;
            HideWarningUI();
        }
    }
    
    private void ShowWarningUI()
    {
        if (warningUI == null || isUIVisible) return;
        
        isUIVisible = true;
        warningUI.gameObject.SetActive(true);
        
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        fadeCoroutine = StartCoroutine(FadeUI(0f, 1f, fadeDuration));
        
        if (enableTextPulse && warningText != null)
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
            }
            pulseCoroutine = StartCoroutine(PulseText());
        }
    }
    
    private void HideWarningUI()
    {
        if (warningUI == null || !isUIVisible) return;
        
        isUIVisible = false;
        
        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
            pulseCoroutine = null;
        }
        
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        fadeCoroutine = StartCoroutine(FadeUI(warningUI.alpha, 0f, fadeDuration));
    }
    
    private IEnumerator FadeUI(float startAlpha, float targetAlpha, float duration)
    {
        float elapsedTime = 0f;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / duration;
            
            float easedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
            warningUI.alpha = Mathf.Lerp(startAlpha, targetAlpha, easedTime);
            
            yield return null;
        }
        
        warningUI.alpha = targetAlpha;
        
        if (targetAlpha <= 0f)
        {
            warningUI.gameObject.SetActive(false);
        }
        
        fadeCoroutine = null;
    }
    
    private IEnumerator PulseText()
    {
        if (warningText == null) yield break;
        
        Vector3 originalScale = warningText.transform.localScale;
        
        while (isUIVisible && isBarrierActive)
        {
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.1f + 1f;
            warningText.transform.localScale = originalScale * pulse;
            yield return null;
        }
        
        warningText.transform.localScale = originalScale;
        pulseCoroutine = null;
    }
    
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBarrierActive && collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player attempted to pass active barrier!");
            Rigidbody2D rb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 pushDirection = (collision.transform.position - arenaBarrier.bounds.center).normalized;
                rb.AddForce(pushDirection * pushBackForce);
            }
            else
            {
                Debug.LogWarning("Player does not have Rigidbody2D component!");
            }
        }
    }
    
    [ContextMenu("Force Update Barrier")]
    public void ForceUpdateBarrierState()
    {
        lastEnemyCount = -1;
        UpdateBarrierState();
    }
    
    [ContextMenu("Test Visual Fade")]
    public void TestVisualFade()
    {
        if (barrierVisual != null)
        {
            StartVisualBarrierFadeOut();
        }
    }
    
    public bool IsBarrierActive()
    {
        return isBarrierActive;
    }
    
    public int GetRemainingEnemies()
    {
        if (EnemyKillCounter.Instance == null) return 0;
        
        int totalEnemies = EnemyKillCounter.Instance.GetTotalEnemies();
        int enemiesKilled = EnemyKillCounter.Instance.GetEnemiesKilled();
        return totalEnemies - enemiesKilled;
    }
    
    public void SetWarningMessage(string newMessage)
    {
        warningMessage = newMessage;
        if (warningText != null)
        {
            warningText.text = warningMessage;
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        if (arenaBarrier != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(arenaBarrier.bounds.center, playerDetectionRange);
            
            Gizmos.color = isBarrierActive ? Color.red : Color.green;
            Gizmos.DrawWireCube(arenaBarrier.bounds.center, arenaBarrier.bounds.size);
        }
        
        if (Application.isPlaying)
        {
            Gizmos.color = Color.white;
            Vector3 labelPos = transform.position + Vector3.up * 2f;
            
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(labelPos, 
                $"Barrier: {(isBarrierActive ? "Active" : "Inactive")}\n" +
                $"Remaining Enemies: {GetRemainingEnemies()}\n" +
                $"UI Visible: {isUIVisible}\n" +
                $"Visual: {(barrierVisual != null && barrierVisual.activeInHierarchy ? "Visible" : "Hidden")}");
            #endif
        }
    }
    
    private void OnValidate()
    {
        if (playerDetectionRange < 0.5f)
            playerDetectionRange = 0.5f;
            
        if (fadeDuration < 0.1f)
            fadeDuration = 0.1f;
            
        if (visualFadeDuration < 0.1f)
            visualFadeDuration = 0.1f;
            
        if (pulseSpeed < 0.5f)
            pulseSpeed = 0.5f;
            
        if (pushBackForce < 0f)
            pushBackForce = 100f;
    }
}