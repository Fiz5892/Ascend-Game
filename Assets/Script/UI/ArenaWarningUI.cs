using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ArenaWarningUI : MonoBehaviour
{
    [Header("UI Components")]
    [Tooltip("Canvas Group untuk kontrol alpha")]
    public CanvasGroup canvasGroup;
    
    [Tooltip("Text component untuk pesan warning")]
    public TextMeshProUGUI warningText;
    
    [Tooltip("Background image (optional)")]
    public Image backgroundImage;
    
    [Tooltip("Icon warning (optional)")]
    public Image warningIcon;
    
    [Header("Text Settings")]
    [TextArea(3, 5)]
    public string defaultWarningMessage = "Kalahkan semua musuh sebelum memasuki area bos!";
    
    [Header("Animation Settings")]
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 0.3f;
    
    [Tooltip("Bounce effect saat muncul")]
    public bool enableBounceEffect = true;
    public float bounceScale = 1.2f;
    public float bounceDuration = 0.3f;
    
    [Tooltip("Text pulse effect")]
    public bool enableTextPulse = true;
    public float pulseSpeed = 2f;
    public float pulseIntensity = 0.15f;
    
    [Tooltip("Background color pulse")]
    public bool enableBackgroundPulse = false;
    public Color normalBackgroundColor = Color.red;
    public Color pulseBackgroundColor = Color.yellow;
    
    [Header("Icon Animation")]
    public bool enableIconRotation = false;
    public float iconRotationSpeed = 90f;
    
    public bool enableIconBlink = true;
    public float iconBlinkSpeed = 3f;
    
    [Header("Sound Effects")]
    public AudioSource audioSource;
    public AudioClip showSound;
    public AudioClip hideSound;
    
    // Private variables
    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Color originalTextColor;
    private Color originalBackgroundColor;
    private bool isVisible = false;
    
    // Coroutines
    private Coroutine fadeCoroutine;
    private Coroutine pulseCoroutine;
    private Coroutine bounceCoroutine;
    private Coroutine iconAnimCoroutine;
    
    private void Awake()
    {
        // Get components
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        rectTransform = GetComponent<RectTransform>();
        
        // Store original values
        originalScale = transform.localScale;
        
        if (warningText != null)
        {
            originalTextColor = warningText.color;
            warningText.text = defaultWarningMessage;
        }
        
        if (backgroundImage != null)
        {
            originalBackgroundColor = backgroundImage.color;
            if (normalBackgroundColor == Color.clear)
                normalBackgroundColor = originalBackgroundColor;
        }
        
        // Setup audio
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        
        // Initial state
        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
    }
    
    public void ShowWarning(string customMessage = null)
    {
        if (isVisible) return;
        
        isVisible = true;
        gameObject.SetActive(true);
        
        // Set custom message if provided
        if (!string.IsNullOrEmpty(customMessage) && warningText != null)
        {
            warningText.text = customMessage;
        }
        else if (warningText != null)
        {
            warningText.text = defaultWarningMessage;
        }
        
        // Play sound effect
        if (audioSource != null && showSound != null)
        {
            audioSource.PlayOneShot(showSound);
        }
        
        // Stop any running animations
        StopAllAnimations();
        
        // Start show animations
        fadeCoroutine = StartCoroutine(FadeIn());
        
        if (enableBounceEffect)
        {
            bounceCoroutine = StartCoroutine(BounceEffect());
        }
        
        if (enableTextPulse || enableBackgroundPulse)
        {
            pulseCoroutine = StartCoroutine(PulseEffects());
        }
        
        if ((enableIconRotation || enableIconBlink) && warningIcon != null)
        {
            iconAnimCoroutine = StartCoroutine(IconAnimations());
        }
    }
    
    public void HideWarning()
    {
        if (!isVisible) return;
        
        isVisible = false;
        
        // Play sound effect
        if (audioSource != null && hideSound != null)
        {
            audioSource.PlayOneShot(hideSound);
        }
        
        // Stop pulse and icon animations
        StopPulseAndIconAnimations();
        
        // Start fade out
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        
        fadeCoroutine = StartCoroutine(FadeOut());
    }
    
    private IEnumerator FadeIn()
    {
        float elapsedTime = 0f;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsedTime < fadeInDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / fadeInDuration;
            
            // Smooth easing
            float easedTime = 1f - Mathf.Pow(1f - normalizedTime, 3f);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, easedTime);
            
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
        fadeCoroutine = null;
    }
    
    private IEnumerator FadeOut()
    {
        float elapsedTime = 0f;
        float startAlpha = canvasGroup.alpha;
        
        while (elapsedTime < fadeOutDuration)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / fadeOutDuration;
            
            // Smooth easing
            float easedTime = Mathf.Pow(normalizedTime, 2f);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, easedTime);
            
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
        fadeCoroutine = null;
    }
    
    private IEnumerator BounceEffect()
    {
        float elapsedTime = 0f;
        Vector3 targetScale = originalScale * bounceScale;
        
        // Scale up
        while (elapsedTime < bounceDuration * 0.6f)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / (bounceDuration * 0.6f);
            
            float easedTime = 1f - Mathf.Pow(1f - normalizedTime, 3f);
            transform.localScale = Vector3.Lerp(originalScale, targetScale, easedTime);
            
            yield return null;
        }
        
        // Scale back down
        elapsedTime = 0f;
        while (elapsedTime < bounceDuration * 0.4f)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = elapsedTime / (bounceDuration * 0.4f);
            
            float easedTime = Mathf.Pow(normalizedTime, 2f);
            transform.localScale = Vector3.Lerp(targetScale, originalScale, easedTime);
            
            yield return null;
        }
        
        transform.localScale = originalScale;
        bounceCoroutine = null;
    }
    
    private IEnumerator PulseEffects()
    {
        while (isVisible)
        {
            float time = Time.time * pulseSpeed;
            float pulse = Mathf.Sin(time) * pulseIntensity;
            
            // Text pulse
            if (enableTextPulse && warningText != null)
            {
                float textScale = 1f + pulse;
                warningText.transform.localScale = Vector3.one * textScale;
                
                // Optional: Color pulse for text
                Color textColor = originalTextColor;
                textColor.a = 0.8f + (pulse * 0.2f);
                warningText.color = textColor;
            }
            
            // Background pulse
            if (enableBackgroundPulse && backgroundImage != null)
            {
                float colorLerp = (Mathf.Sin(time) + 1f) * 0.5f;
                backgroundImage.color = Color.Lerp(normalBackgroundColor, pulseBackgroundColor, colorLerp);
            }
            
            yield return null;
        }
        
        // Reset to original state
        if (warningText != null)
        {
            warningText.transform.localScale = Vector3.one;
            warningText.color = originalTextColor;
        }
        
        if (backgroundImage != null)
        {
            backgroundImage.color = normalBackgroundColor;
        }
        
        pulseCoroutine = null;
    }
    
    private IEnumerator IconAnimations()
    {
        if (warningIcon == null) yield break;
        
        Vector3 originalIconRotation = warningIcon.transform.eulerAngles;
        Color originalIconColor = warningIcon.color;
        
        while (isVisible)
        {
            float time = Time.time;
            
            // Icon rotation
            if (enableIconRotation)
            {
                float rotationZ = originalIconRotation.z + (time * iconRotationSpeed);
                warningIcon.transform.eulerAngles = new Vector3(originalIconRotation.x, originalIconRotation.y, rotationZ);
            }
            
            // Icon blink
            if (enableIconBlink)
            {
                float alpha = (Mathf.Sin(time * iconBlinkSpeed) + 1f) * 0.5f;
                Color iconColor = originalIconColor;
                iconColor.a = Mathf.Lerp(0.3f, 1f, alpha);
                warningIcon.color = iconColor;
            }
            
            yield return null;
        }
        
        // Reset icon to original state
        warningIcon.transform.eulerAngles = originalIconRotation;
        warningIcon.color = originalIconColor;
        
        iconAnimCoroutine = null;
    }
    
    private void StopAllAnimations()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        
        if (bounceCoroutine != null)
        {
            StopCoroutine(bounceCoroutine);
            bounceCoroutine = null;
        }
        
        StopPulseAndIconAnimations();
    }
    
    private void StopPulseAndIconAnimations()
    {
        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
            pulseCoroutine = null;
        }
        
        if (iconAnimCoroutine != null)
        {
            StopCoroutine(iconAnimCoroutine);
            iconAnimCoroutine = null;
        }
    }
    
    // Public methods untuk kontrol eksternal
    public void SetWarningMessage(string message)
    {
        defaultWarningMessage = message;
        if (warningText != null)
        {
            warningText.text = message;
        }
    }
    
    public void SetColors(Color textColor, Color backgroundColor)
    {
        if (warningText != null)
        {
            originalTextColor = textColor;
            warningText.color = textColor;
        }
        
        if (backgroundImage != null)
        {
            originalBackgroundColor = backgroundColor;
            normalBackgroundColor = backgroundColor;
            backgroundImage.color = backgroundColor;
        }
    }
    
    public bool IsVisible()
    {
        return isVisible;
    }
    
    public void SetAudioClips(AudioClip show, AudioClip hide)
    {
        showSound = show;
        hideSound = hide;
    }
    
    // Quick show dengan durasi terbatas
    public void ShowWarningForDuration(float duration, string customMessage = null)
    {
        ShowWarning(customMessage);
        StartCoroutine(HideAfterDelay(duration));
    }
    
    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideWarning();
    }
    
    private void OnDestroy()
    {
        StopAllAnimations();
    }
    
    private void OnValidate()
    {
        // Ensure reasonable values
        if (fadeInDuration < 0.1f) fadeInDuration = 0.1f;
        if (fadeOutDuration < 0.1f) fadeOutDuration = 0.1f;
        if (bounceDuration < 0.1f) bounceDuration = 0.1f;
        if (pulseSpeed < 0.5f) pulseSpeed = 0.5f;
        if (pulseIntensity < 0f) pulseIntensity = 0f;
        if (pulseIntensity > 1f) pulseIntensity = 1f;
        if (bounceScale < 1f) bounceScale = 1f;
        if (iconRotationSpeed < 0f) iconRotationSpeed = 0f;
        if (iconBlinkSpeed < 0.5f) iconBlinkSpeed = 0.5f;
    }
}