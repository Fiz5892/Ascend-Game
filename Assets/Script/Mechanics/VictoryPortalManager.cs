using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class VictoryPortalManager : MonoBehaviour
{
    [Header("Portal Settings")]
    [SerializeField] private GameObject portalPrefab;
    [SerializeField] private Transform spawnPosition;
    
    [Header("Scene Management")]
    [SerializeField] private string nextSceneName = "NextLevel";
    [SerializeField] private int nextSceneIndex = -1; // Use -1 to use scene name instead
    [SerializeField] private float sceneTransitionDelay = 0.5f;
    
    [Header("Audio")]
    [SerializeField] private AudioClip portalSpawnSound;
    [SerializeField] private AudioClip portalEnterSound;
    
    private GameObject spawnedPortal;
    private AudioSource audioSource;
    private bool portalActive = false;
    private bool playerInPortal = false;
    
    private void Start()
    {
        // Get or create audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Validate spawn position
        if (spawnPosition == null)
        {
            Debug.LogWarning("No spawn position set! Using this transform as spawn position.");
            spawnPosition = transform;
        }
        
        // Subscribe to enemy kill counter events
        if (EnemyKillCounter.Instance != null)
        {
            StartCoroutine(CheckForAllEnemiesDefeated());
        }
        else
        {
            Debug.LogError("EnemyKillCounter instance not found!");
        }
    }
    
    private IEnumerator CheckForAllEnemiesDefeated()
    {
        while (true)
        {
            // Check if all enemies are defeated
            if (EnemyKillCounter.Instance != null && 
                EnemyKillCounter.Instance.GetTotalEnemies() > 0 && 
                EnemyKillCounter.Instance.GetKillProgress() >= 1f && 
                !portalActive)
            {
                SpawnPortal();
                break;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }
    
    private void SpawnPortal()
    {
        if (portalPrefab == null)
        {
            Debug.LogError("Portal prefab not assigned!");
            return;
        }
        
        Debug.Log("All enemies defeated! Spawning victory portal...");
        
        // Spawn portal at designated position - simple instantiation
        spawnedPortal = Instantiate(portalPrefab, spawnPosition.position, spawnPosition.rotation);
        
        // Add portal interaction component if not present
        VictoryPortal portalComponent = spawnedPortal.GetComponent<VictoryPortal>();
        if (portalComponent == null)
        {
            portalComponent = spawnedPortal.AddComponent<VictoryPortal>();
        }
        
        // Set portal manager reference
        portalComponent.SetPortalManager(this);
        
        // Play spawn sound
        if (portalSpawnSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(portalSpawnSound);
        }
        
        portalActive = true;
    }
    
    public void OnPortalEntered()
    {
        if (playerInPortal) return;
        
        playerInPortal = true;
        Debug.Log("Player entered victory portal! Loading next scene...");
        
        // Play enter sound
        if (portalEnterSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(portalEnterSound);
        }
        
        // Load next scene
        StartCoroutine(LoadNextScene());
    }
    
    private IEnumerator LoadNextScene()
    {
        yield return new WaitForSeconds(sceneTransitionDelay);
        
        // Load scene by index or name
        if (nextSceneIndex >= 0)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogError("No next scene specified! Set either nextSceneIndex or nextSceneName.");
        }
    }
    
    // Public method to manually trigger portal spawn (for testing)
    public void ForceSpawnPortal()
    {
        if (!portalActive)
        {
            SpawnPortal();
        }
    }
    
    // Public method to set next scene
    public void SetNextScene(string sceneName)
    {
        nextSceneName = sceneName;
        nextSceneIndex = -1;
    }
    
    public void SetNextScene(int sceneIndex)
    {
        nextSceneIndex = sceneIndex;
        nextSceneIndex = sceneIndex;
        nextSceneName = "";
    }
    
    private void OnDestroy()
    {
        // Clean up if needed
        if (spawnedPortal != null)
        {
            Destroy(spawnedPortal);
        }
    }
}