using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BarrierPopupUI : MonoBehaviour
{
    [Header("Popup Components")]
    [Tooltip("Panel utama popup")]
    public GameObject popupPanel;
    
    [Tooltip("Text untuk menampilkan pesan")]
    public TextMeshProUGUI messageText;
    
    [Tooltip("Text untuk menampilkan progress musuh")]
    public TextMeshProUGUI progressText;
    
    [Tooltip("Icon atau gambar barrier (opsional)")]
    public Image barrierIcon;
    
    [Tooltip("Background panel")]
    public Image backgroundPanel;
    
    [Header("Animation Settings")]
    [Tooltip("Durasi popup muncul")]
    public float fadeInDuration = 0.3f;
    
    [Tooltip("Durasi popup tetap terlihat")]
    public float displayDuration = 2.5f;
    
    [Tooltip("Durasi popup menghilang")]
    public float fadeOutDuration = 0.3f;
    
    [Tooltip("Scale animasi saat muncul")]
    public float popScale = 1.1f;
    
    [Header("Visual Settings")]
    [Tooltip("Warna background panel")]
    public Color backgroundColor = new Color(0, 0, 0, 0.7f);
    
    [Tooltip("Warna text utama")]
    public Color messageColor = Color.white;
    
    [Tooltip("Warna text progress")]
    public Color progressColor = Color.yellow;
    
    [Header("Sound Effects")]
    [Tooltip("Audio saat popup muncul")]
    public AudioSource popupSound;
    
    [Tooltip("Audio clip untuk barrier hit")]
    public AudioClip barrierHitClip;
    
    // Private variables
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector3 originalScale;
    private bool isShowing = false;
    private Coroutine currentPopupCoroutine;
    
    // Static instance untuk singleton
    public static BarrierPopupUI Instance { get; private set; }
    
    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Optional: persist across scenes
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        // Setup components immediately
        SetupComponents();
        HideImmediate();
    }
    
    private void Start()
    {
        // Double check setup in Start (case components not ready in Awake)
        if (canvasGroup == null || rectTransform == null)
        {
            SetupComponents();
        }
        
        // Ensure popup starts hidden
        HideImmediate();
        
        Debug.Log("BarrierPopupUI initialized and ready!");
    }
    
    private void SetupComponents()
    {
        try
        {
            // Get atau buat CanvasGroup
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            
            // Get RectTransform
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
                originalScale = rectTransform.localScale;
            
            // Setup popup panel jika tidak diassign
            if (popupPanel == null)
                popupPanel = gameObject;
            
            // Setup colors
            if (backgroundPanel != null)
                backgroundPanel.color = backgroundColor;
            
            if (messageText != null)
                messageText.color = messageColor;
            
            if (progressText != null)
                progressText.color = progressColor;
            
            // Setup audio
            if (popupSound == null)
                popupSound = GetComponent<AudioSource>();
            
            Debug.Log("BarrierPopupUI components setup completed!");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error setting up BarrierPopupUI: {e.Message}");
        }
    }
    
    public void ShowPopup(string message, int enemiesKilled, int totalEnemies)
    {
        Debug.Log($"ShowPopup called: {message}, {enemiesKilled}/{totalEnemies}");
        
        // Ensure components are ready
        if (canvasGroup == null || rectTransform == null)
        {
            SetupComponents();
        }
        
        // Stop previous popup if running
        if (currentPopupCoroutine != null)
        {
            StopCoroutine(currentPopupCoroutine);
        }
        
        // Start new popup
        currentPopupCoroutine = StartCoroutine(ShowPopupCoroutine(message, enemiesKilled, totalEnemies));
    }
    
    public void ShowPopup(string message)
    {
        ShowPopup(message, 0, 0);
    }
    
    private IEnumerator ShowPopupCoroutine(string message, int enemiesKilled, int totalEnemies)
    {
        Debug.Log("Starting popup coroutine...");
        isShowing = true;
        
        // Update text content
        UpdateContent(message, enemiesKilled, totalEnemies);
        
        // Show panel
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
            Debug.Log("Popup panel activated");
        }
        
        // Play sound
        PlayPopupSound();
        
        // Fade in animation
        yield return StartCoroutine(FadeIn());
        
        // Wait for display duration
        yield return new WaitForSeconds(displayDuration);
        
        // Fade out animation
        yield return StartCoroutine(FadeOut());
        
        // Hide panel
        if (popupPanel != null)
            popupPanel.SetActive(false);
        
        isShowing = false;
        currentPopupCoroutine = null;
        Debug.Log("Popup completed");
    }
    
    private void UpdateContent(string message, int enemiesKilled, int totalEnemies)
    {
        // Update main message
        if (messageText != null)
        {
            messageText.text = message;
            Debug.Log($"Updated message text: {message}");
        }
        
        // Update progress text
        if (progressText != null && totalEnemies > 0)
        {
            progressText.text = $"Progress: {enemiesKilled}/{totalEnemies} musuh dikalahkan";
            progressText.gameObject.SetActive(true);
            Debug.Log($"Updated progress text: {enemiesKilled}/{totalEnemies}");
        }
        else if (progressText != null)
        {
            progressText.gameObject.SetActive(false);
        }
    }
    
    private IEnumerator FadeIn()
    {
        if (canvasGroup == null || rectTransform == null)
        {
            Debug.LogError("CanvasGroup or RectTransform is null in FadeIn!");
            yield break;
        }
        
        float elapsedTime = 0f;
        Vector3 startScale = originalScale * 0.8f;
        Vector3 targetScale = originalScale * popScale;
        
        // Set initial values
        canvasGroup.alpha = 0f;
        rectTransform.localScale = startScale;
        
        while (elapsedTime < fadeInDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / fadeInDuration;
            
            // Ease out curve untuk smooth animation
            float easedTime = 1f - Mathf.Pow(1f - normalizedTime, 3f);
            
            // Update alpha
            canvasGroup.alpha = easedTime;
            
            // Update scale dengan bounce effect
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, easedTime);
            
            yield return null;
        }
        
        // Ensure final values
        canvasGroup.alpha = 1f;
        
        // Scale back to normal dengan bounce
        yield return StartCoroutine(ScaleBounce());
    }
    
    private IEnumerator ScaleBounce()
    {
        if (rectTransform == null) yield break;
        
        float bounceDuration = 0.2f;
        float elapsedTime = 0f;
        Vector3 startScale = originalScale * popScale;
        Vector3 targetScale = originalScale;
        
        while (elapsedTime < bounceDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / bounceDuration;
            
            // Bounce curve
            float bounceTime = Mathf.Sin(normalizedTime * Mathf.PI * 0.5f);
            
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, bounceTime);
            
            yield return null;
        }
        
        rectTransform.localScale = originalScale;
    }
    
    private IEnumerator FadeOut()
    {
        if (canvasGroup == null || rectTransform == null) yield break;
        
        float elapsedTime = 0f;
        float startAlpha = canvasGroup.alpha;
        Vector3 startScale = rectTransform.localScale;
        Vector3 targetScale = originalScale * 0.8f;
        
        while (elapsedTime < fadeOutDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / fadeOutDuration;
            
            // Ease in curve
            float easedTime = Mathf.Pow(normalizedTime, 2f);
            
            // Update alpha
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, easedTime);
            
            // Update scale
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, easedTime);
            
            yield return null;
        }
        
        // Ensure final values
        canvasGroup.alpha = 0f;
        rectTransform.localScale = originalScale;
    }
    
    private void HideImmediate()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
        
        if (popupPanel != null)
            popupPanel.SetActive(false);
        
        if (rectTransform != null)
            rectTransform.localScale = originalScale;
        
        isShowing = false;
    }
    
    private void PlayPopupSound()
    {
        if (popupSound != null)
        {
            if (barrierHitClip != null)
                popupSound.PlayOneShot(barrierHitClip);
            else
                popupSound.Play();
        }
    }
    
    // Public methods untuk kontrol manual
    public void HidePopup()
    {
        if (currentPopupCoroutine != null)
        {
            StopCoroutine(currentPopupCoroutine);
            currentPopupCoroutine = null;
        }
        
        StartCoroutine(FadeOut());
    }
    
    public void ForceHide()
    {
        if (currentPopupCoroutine != null)
        {
            StopCoroutine(currentPopupCoroutine);
            currentPopupCoroutine = null;
        }
        
        HideImmediate();
    }
    
    // Properties
    public bool IsShowing => isShowing;
    
    // Test method untuk debugging
    [ContextMenu("Test Popup")]
    public void TestPopup()
    {
        ShowPopup("Test Message", 2, 5);
    }
}