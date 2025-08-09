using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TimeStopUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TimeStopSkill timeStopSkill; // Reference to TimeStopSkill component
    
    [Header("UI Elements")]
    [SerializeField] private CanvasGroup containerCanvasGroup; // Optional - for fading the entire UI
    [SerializeField] private Image skillIconImage; // Icon of the time stop skill
    [SerializeField] private Image cooldownFillImage; // Circular or radial fill image for cooldown
    [SerializeField] private TextMeshProUGUI cooldownText; // Text showing cooldown time
    [SerializeField] private GameObject readyIndicator; // Visual indicator when skill is ready
    
    [Header("Animation Settings")]
    [SerializeField] private bool pulseWhenReady = true; // Whether to pulse the icon when ready
    [SerializeField] private float pulseDuration = 1.5f; // Duration of one pulse cycle
    [SerializeField] private float pulseMinScale = 0.9f; // Minimum scale during pulse
    [SerializeField] private float pulseMaxScale = 1.1f; // Maximum scale during pulse
    
    [Header("Cooldown State")]
    [SerializeField] private Color normalColor = Color.gray; // Normal icon color
    [SerializeField] private Color cooldownIconColor =Color.white; // Icon color during cooldown
    
    // Internal variables
    private float pulseTimer = 0f;
    private Color originalIconColor;
    
    private void Awake()
    {
        // Find timeStopSkill if not assigned
        if (timeStopSkill == null)
        {
            timeStopSkill = FindObjectOfType<TimeStopSkill>();
        }
        
        // Store original icon color
        if (skillIconImage != null)
        {
            originalIconColor = skillIconImage.color;
        }
        
        // Connect our UI elements to the skill script
        if (timeStopSkill != null)
        {
            // Assign our UI elements to the skill
            SetupCooldownUIReferences();
        }
        else
        {
            Debug.LogError("TimeStopUI: No TimeStopSkill component found!");
        }
    }
    
    private void SetupCooldownUIReferences()
    {
        // Using reflection to get the private fields
        var skillType = typeof(TimeStopSkill);
        
        // Get cooldownFillImage field
        var cooldownFillField = skillType.GetField("cooldownFillImage", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cooldownFillField != null && cooldownFillImage != null)
        {
            cooldownFillField.SetValue(timeStopSkill, cooldownFillImage);
        }
        
        // Get cooldownText field
        var cooldownTextField = skillType.GetField("cooldownText", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cooldownTextField != null && cooldownText != null)
        {
            cooldownTextField.SetValue(timeStopSkill, cooldownText);
        }
        
        // Get readyIndicator field
        var readyIndicatorField = skillType.GetField("skillReadyIndicator", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (readyIndicatorField != null && readyIndicator != null)
        {
            readyIndicatorField.SetValue(timeStopSkill, readyIndicator);
        }
    }
    
    private void Update()
    {
        if (timeStopSkill == null) return;
        
        // Handle different UI states - hanya ready atau cooldown
        if (IsSkillReady())
        {
            // Skill ready - show pulse animation and normal color
            if (pulseWhenReady)
            {
                AnimatePulse();
            }
            else
            {
                ResetIconToNormal();
            }
        }
        else
        {
            // Skill in cooldown - show cooldown state
            ShowCooldownState();
        }
    }
    
    private bool IsSkillReady()
    {
        return timeStopSkill.CanUseTimeStop();
    }
    
    private void AnimatePulse()
    {
        if (skillIconImage == null) return;
        
        // Update pulse timer
        pulseTimer += Time.deltaTime;
        if (pulseTimer > pulseDuration)
        {
            pulseTimer -= pulseDuration;
        }
        
        // Calculate pulse scale using sine wave
        float pulseProgress = pulseTimer / pulseDuration;
        float pulseValue = Mathf.Sin(pulseProgress * Mathf.PI * 2);
        float scaleFactor = Mathf.Lerp(pulseMinScale, pulseMaxScale, (pulseValue + 1) * 0.5f);
        
        // Apply scale to the icon
        skillIconImage.transform.localScale = new Vector3(scaleFactor, scaleFactor, 1f);
        
        // Use normal color when ready
        skillIconImage.color = normalColor;
    }
    
    private void ShowCooldownState()
    {
        if (skillIconImage == null) return;
        
        // Reset scale to normal
        skillIconImage.transform.localScale = Vector3.one;
        
        // Use cooldown color
        skillIconImage.color = cooldownIconColor;
        
        // Reset pulse timer
        pulseTimer = 0f;
    }
    
    private void ResetIconToNormal()
    {
        if (skillIconImage == null) return;
        
        // Reset scale and color to normal
        skillIconImage.transform.localScale = Vector3.one;
        skillIconImage.color = normalColor;
        
        // Reset timer
        pulseTimer = 0f;
    }
    
    // Fungsi untuk menampilkan/menyembunyikan UI
    public void SetUIVisibility(bool visible)
    {
        if (containerCanvasGroup != null)
        {
            containerCanvasGroup.alpha = visible ? 1f : 0f;
            containerCanvasGroup.interactable = visible;
            containerCanvasGroup.blocksRaycasts = visible;
        }
        else
        {
            gameObject.SetActive(visible);
        }
    }
    
    // Fungsi untuk mengubah warna normal secara dinamis
    public void SetNormalColor(Color newNormalColor)
    {
        normalColor = newNormalColor;
        originalIconColor = newNormalColor;
    }
    
    // Fungsi untuk mengubah warna cooldown secara dinamis
    public void SetCooldownColor(Color newCooldownColor)
    {
        cooldownIconColor = newCooldownColor;
    }
    
    // Fungsi untuk enable/disable pulse animation
    public void SetPulseEnabled(bool enabled)
    {
        pulseWhenReady = enabled;
        if (!enabled)
        {
            ResetIconToNormal();
        }
    }
}