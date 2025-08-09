using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Platformer.Mechanics;


public class VictoryUIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject victoryPanel; // Panel UI Victory yang akan ditampilkan
    public Button nextStageButton;
    public Button restartButton;
    public Button menuButton;
   
    [Header("Scene Settings")]
    public string nextSceneName = "Level2";
    public string mainMenuSceneName = "MainMenu";
   
    [Header("Audio (Optional)")]
    public AudioSource buttonAudioSource;
    public AudioClip buttonClickSound;
    public AudioClip victorySound; // Sound effect ketika menang
   
    private static VictoryUIManager instance;
    private bool victoryUIActive = false;
   
    void Awake()
    {
        // Singleton pattern untuk memudahkan akses dari script lain
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
   
    void Start()
    {
        // Pastikan victory panel tidak aktif di awal
        if (victoryPanel != null)
            victoryPanel.SetActive(false);
           
        // Setup button listeners
        if (nextStageButton != null)
            nextStageButton.onClick.AddListener(NextStage);
           
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartLevel);
           
        if (menuButton != null)
            menuButton.onClick.AddListener(BackToMenu);
            
        victoryUIActive = false;
    }
   
    // Method ini dipanggil dari FinishPoint ketika level selesai
    public static void ShowVictoryUI()
    {
        if (instance != null)
        {
            instance.DisplayVictoryPanel();
        }
    }
   
    private void DisplayVictoryPanel()
    {
        // Set flag bahwa victory UI aktif
        victoryUIActive = true;
        
        // Disable player movement (double check)
        DisablePlayerMovement();
        
        // Pause game time (optional - jika ingin freeze semua animasi/physics)
        // Time.timeScale = 0f;
       
        // Tampilkan victory panel
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
       
        // Play victory sound
        if (buttonAudioSource != null && victorySound != null)
        {
            buttonAudioSource.PlayOneShot(victorySound);
        }
       
        Debug.Log("Victory! Level completed! Use buttons to continue.");
    }
    
    private void DisablePlayerMovement()
    {
        // Find all players in scene and disable their movement
        PlayerController[] players = FindObjectsOfType<PlayerController>();
        foreach (PlayerController player in players)
        {
            player.controlEnabled = false;
        }
        
        // Alternative method - find by tag
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerController playerController = playerObj.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.controlEnabled = false;
            }
        }
        
        Debug.Log("All player movement disabled for victory screen");
    }
    
    private void EnablePlayerMovement()
    {
        // Re-enable player movement (if needed for restart)
        PlayerController[] players = FindObjectsOfType<PlayerController>();
        foreach (PlayerController player in players)
        {
            player.controlEnabled = true;
        }
        
        // Alternative method - find by tag
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerController playerController = playerObj.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.controlEnabled = true;
            }
        }
    }
   
    public void NextStage()
    {
        PlayButtonSound();
        
        // Resume game time if it was paused
        Time.timeScale = 1f;
        
        // Add small delay for button sound to play
        StartCoroutine(LoadSceneAfterDelay(nextSceneName, 0.1f));
    }
   
    public void RestartLevel()
    {
        PlayButtonSound();
        
        // Resume game time
        Time.timeScale = 1f;
        
        // Add small delay for button sound to play
        StartCoroutine(LoadSceneAfterDelay(SceneManager.GetActiveScene().name, 0.1f));
    }
   
    public void BackToMenu()
    {
        PlayButtonSound();
        
        // Resume game time
        Time.timeScale = 1f;
        
        string sceneToLoad = !string.IsNullOrEmpty(mainMenuSceneName) ? mainMenuSceneName : "MainMenu";
        
        // Add small delay for button sound to play
        StartCoroutine(LoadSceneAfterDelay(sceneToLoad, 0.1f));
    }
    
    private System.Collections.IEnumerator LoadSceneAfterDelay(string sceneName, float delay)
    {
        yield return new WaitForSeconds(delay);
        
        try
        {
            SceneManager.LoadScene(sceneName);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load scene '{sceneName}': {e.Message}");
            
            // Fallback: try loading by build index if scene name fails
            if (sceneName == nextSceneName)
            {
                int currentIndex = SceneManager.GetActiveScene().buildIndex;
                SceneManager.LoadScene(currentIndex + 1);
            }
            else if (sceneName == mainMenuSceneName)
            {
                SceneManager.LoadScene(0); // Usually main menu is at index 0
            }
        }
    }
   
    private void PlayButtonSound()
    {
        if (buttonAudioSource != null && buttonClickSound != null)
        {
            buttonAudioSource.PlayOneShot(buttonClickSound);
        }
    }
    
    // Method untuk set next scene name dari FinishPoint
    public void SetNextSceneName(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            nextSceneName = sceneName;
            Debug.Log($"Next scene set to: {nextSceneName}");
        }
    }
    
    // Method untuk mengecek apakah victory UI sedang aktif
    public bool IsVictoryUIActive()
    {
        return victoryUIActive;
    }
    
    // Method untuk force close victory UI (jika dibutuhkan)
    public void CloseVictoryUI()
    {
        victoryUIActive = false;
        
        if (victoryPanel != null)
            victoryPanel.SetActive(false);
            
        // Re-enable player movement
        EnablePlayerMovement();
        
        // Resume game time
        Time.timeScale = 1f;
    }
   
    void OnDestroy()
    {
        // Pastikan game time kembali normal
        Time.timeScale = 1f;
       
        // Reset instance
        if (instance == this)
        {
            instance = null;
        }
    }
    
    // Update method untuk memastikan player tidak bisa bergerak saat victory UI aktif
    void Update()
    {
        // Double check - jika victory UI aktif, pastikan player tidak bisa bergerak
        if (victoryUIActive)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                PlayerController playerController = playerObj.GetComponent<PlayerController>();
                if (playerController != null && playerController.controlEnabled)
                {
                    // Force disable if somehow it gets re-enabled
                    playerController.controlEnabled = false;
                }
            }
        }
    }
}