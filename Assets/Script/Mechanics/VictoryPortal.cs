using UnityEngine;
using System.Collections;

public class VictoryPortal : MonoBehaviour
{
    [Header("Portal Visuals")]
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseIntensity = 0.3f;
    [SerializeField] private Color portalColor = Color.white;
    
    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requiresInput = false;
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;
    
    private VictoryPortalManager portalManager;
    private SpriteRenderer spriteRenderer;
    private Light portalLight;
    private bool playerNearby = false;
    private bool hasBeenUsed = false;
    
    private void Start()
    {
        // Get components
        spriteRenderer = GetComponent<SpriteRenderer>();
        portalLight = GetComponentInChildren<Light>();
        
        // Setup visuals
        if (spriteRenderer != null)
        {
            spriteRenderer.color = portalColor;
        }
        
        if (portalLight != null)
        {
            portalLight.color = portalColor;
        }
        
        // Hide interaction prompt initially
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
        
        // Setup collider if not present
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            CircleCollider2D circleCol = gameObject.AddComponent<CircleCollider2D>();
            circleCol.isTrigger = true;
            circleCol.radius = 1f;
        }
        else
        {
            col.isTrigger = true;
        }
        
        // Start visual effects
        StartCoroutine(PortalEffects());
    }
    
    private void Update()
    {
        // Handle input-based interaction
        if (requiresInput && playerNearby && !hasBeenUsed)
        {
            if (Input.GetKeyDown(interactionKey))
            {
                UsePortal();
            }
        }
    }
    
    private IEnumerator PortalEffects()
    {
        Vector3 originalScale = transform.localScale;
        
        while (gameObject != null)
        {
            // Rotation effect
            transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
            
            // Pulsing effect
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseIntensity;
            transform.localScale = originalScale + Vector3.one * pulse;
            
            // Light intensity pulsing
            if (portalLight != null)
            {
                portalLight.intensity = 1f + pulse;
            }
            
            yield return null;
        }
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            playerNearby = true;
            
            if (requiresInput)
            {
                // Show interaction prompt
                if (interactionPrompt != null)
                {
                    interactionPrompt.SetActive(true);
                }
                
                Debug.Log($"Press {interactionKey} to enter the portal!");
            }
            else
            {
                // Automatic portal entry
                UsePortal();
            }
        }
    }
    
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            playerNearby = false;
            
            // Hide interaction prompt
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }
    }
    
    private void UsePortal()
    {
        if (hasBeenUsed) return;
        
        hasBeenUsed = true;
        Debug.Log("Victory portal activated!");
        
        // Hide interaction prompt
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
        
        // Notify portal manager
        if (portalManager != null)
        {
            portalManager.OnPortalEntered();
        }
        else
        {
            Debug.LogError("Portal manager not set!");
        }
        
        // Optional: Add portal exit effect
        StartCoroutine(PortalExitEffect());
    }
    
    private IEnumerator PortalExitEffect()
    {
        // Scale up effect
        Vector3 originalScale = transform.localScale;
        float effectDuration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < effectDuration)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(1f, 2f, elapsed / effectDuration);
            transform.localScale = originalScale * scale;
            
            // Fade out
            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = Mathf.Lerp(1f, 0f, elapsed / effectDuration);
                spriteRenderer.color = color;
            }
            
            yield return null;
        }
    }
    
    public void SetPortalManager(VictoryPortalManager manager)
    {
        portalManager = manager;
    }
    
    // Method to change portal settings
    public void SetRequiresInput(bool requireInput, KeyCode key = KeyCode.E)
    {
        requiresInput = requireInput;
        interactionKey = key;
    }
    
    public void SetPortalColor(Color color)
    {
        portalColor = color;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
        if (portalLight != null)
        {
            portalLight.color = color;
        }
    }
}