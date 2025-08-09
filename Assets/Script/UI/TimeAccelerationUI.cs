using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TimeAccelerationUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TimeAccelerationSkill timeAccelerationSkill; // Reference to TimeAccelerationSkill component
    
    [Header("UI Elements")]
    [SerializeField] private CanvasGroup containerCanvasGroup; // Optional - for fading the entire UI
    [SerializeField] private Image skillIconImage; // Icon of the time acceleration skill
    [SerializeField] private Image cooldownFillImage; // Circular or radial fill image for cooldown
    [SerializeField] private TextMeshProUGUI cooldownText; // Text showing cooldown time
    [SerializeField] private GameObject readyIndicator; // Visual indicator when skill is ready
    
    [Header("Animation Settings")]
    [SerializeField] private bool pulseWhenReady = true; // Whether to pulse the icon when ready
    [SerializeField] private float pulseDuration = 1.5f; // Duration of one pulse cycle
    [SerializeField] private float pulseMinScale = 0.9f; // Minimum scale during pulse
    [SerializeField] private float pulseMaxScale = 1.1f; // Maximum scale during pulse
    
    // Internal variables
    private float pulseTimer = 0f;
    
    private void Awake()
    {
        // Find timeAccelerationSkill if not assigned
        if (timeAccelerationSkill == null)
        {
            timeAccelerationSkill = FindObjectOfType<TimeAccelerationSkill>();
        }
        
        // Connect our UI elements to the skill script
        if (timeAccelerationSkill != null)
        {
            // Assign our UI elements to the skill
            SetupCooldownUIReferences();
        }
        else
        {
            Debug.LogError("TimeAccelerationUI: No TimeAccelerationSkill component found!");
        }
    }
    
    private void SetupCooldownUIReferences()
    {
        // Using reflection to get the private fields
        var skillType = typeof(TimeAccelerationSkill);
        
        // Get cooldownFillImage field
        var cooldownFillField = skillType.GetField("cooldownFillImage", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cooldownFillField != null && cooldownFillImage != null)
        {
            cooldownFillField.SetValue(timeAccelerationSkill, cooldownFillImage);
        }
        
        // Get cooldownText field
        var cooldownTextField = skillType.GetField("cooldownText", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cooldownTextField != null && cooldownText != null)
        {
            cooldownTextField.SetValue(timeAccelerationSkill, cooldownText);
        }
        
        // Get readyIndicator field
        var readyIndicatorField = skillType.GetField("skillReadyIndicator", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (readyIndicatorField != null && readyIndicator != null)
        {
            readyIndicatorField.SetValue(timeAccelerationSkill, readyIndicator);
        }
    }
    
    private void Update()
    {
        if (pulseWhenReady && IsSkillReady())
        {
            AnimatePulse();
        }
    }
    
    private bool IsSkillReady()
    {
        // Memeriksa status skill berdasarkan cooldownFillImage
        return cooldownFillImage != null && 
               cooldownFillImage.fillAmount >= 0.99f; // Skill dianggap siap jika fill sudah penuh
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
}