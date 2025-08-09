using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    // Referensi containers
    public GameObject pauseMenuCanvas;      // Canvas utama yang berisi menu pause
    public GameObject settingsPopup;        // Panel popup untuk settings
    
    // Panel game yang perlu dinonaktifkan ketika pause
    public GameObject gameplayUI;           // UI yang ditampilkan selama gameplay normal
    
    // Referensi buttons untuk memudahkan debugging
    public Button resumeButton;
    public Button homeButton;
    public Button settingsButton;
    
    // Untuk menyimpan status game sebelum pause
    private bool gameWasPaused = false;
    
    // Scene name untuk main menu/home
    public string mainMenuSceneName = "MainMenu";
    
    private void Awake()
    {
        // Validasi referensi
        ValidateReferences();
    }
    
    private void Start()
    {
        // Pastikan menu pause tersembunyi pada awal permainan
        SetPauseMenuActive(false);
        
        // Pastikan settings popup juga tersembunyi
        if (settingsPopup != null)
        {
            settingsPopup.SetActive(false);
        }
        
        // Set listener untuk tombol-tombol
        SetupButtonListeners();
        
        // Pastikan Time.timeScale adalah 1 di awal permainan
        Time.timeScale = 1f;
    }
    
    private void Update()
    {
        // Toggle pause menu saat tombol Escape ditekan
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }
    
    private void ValidateReferences()
    {
        if (pauseMenuCanvas == null)
        {
            Debug.LogError("Pause Menu Canvas reference is missing! Please assign in Inspector.");
        }
        
        // Cari button secara dinamis jika tidak diassign
        if (resumeButton == null && pauseMenuCanvas != null)
        {
            resumeButton = pauseMenuCanvas.transform.Find("PauseMenu/ButtonPlay")?.GetComponent<Button>();
            if (resumeButton == null)
                Debug.LogWarning("Resume Button not found. Please assign manually in Inspector.");
        }
        
        if (homeButton == null && pauseMenuCanvas != null)
        {
            homeButton = pauseMenuCanvas.transform.Find("PauseMenu/ButtonHome")?.GetComponent<Button>();
            if (homeButton == null)
                Debug.LogWarning("Home Button not found. Please assign manually in Inspector.");
        }
        
        if (settingsButton == null && pauseMenuCanvas != null)
        {
            settingsButton = pauseMenuCanvas.transform.Find("PauseMenu/ButtonSetting")?.GetComponent<Button>();
            if (settingsButton == null)
                Debug.LogWarning("Settings Button not found. Please assign manually in Inspector.");
        }
    }
    
    private void SetupButtonListeners()
    {
        // Setup Resume button
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(ResumeGame);
            Debug.Log("Resume button listener added");
        }
        
        // Setup Home button
        if (homeButton != null)
        {
            homeButton.onClick.RemoveAllListeners();
            homeButton.onClick.AddListener(GoToMainMenu);
            Debug.Log("Home button listener added");
        }
        
        // Setup Settings button
        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveAllListeners();
            settingsButton.onClick.AddListener(ShowSettingsPopup);
            Debug.Log("Settings button listener added");
        }
    }
    
    /// <summary>
    /// Toggle status pause game
    /// </summary>
    public void TogglePause()
    {
        if (Time.timeScale == 0f)
        {
            // Game sedang paused, resume game
            ResumeGame();
        }
        else
        {
            // Game sedang running, pause game
            PauseGame();
        }
    }
    
    /// <summary>
    /// Pause game
    /// </summary>
    public void PauseGame()
    {
        // Set time scale ke 0 untuk "pause" waktu game
        Time.timeScale = 0f;
        
        // Aktifkan menu pause
        SetPauseMenuActive(true);
        
        // PENTING: Pastikan settings popup tetap tertutup saat pause
        if (settingsPopup != null)
        {
            settingsPopup.SetActive(false);
        }
        
        // Sembunyikan UI gameplay jika ada
        if (gameplayUI != null)
        {
            gameplayUI.SetActive(false);
        }
        
        // Tambahkan efek lain jika diperlukan (blur, sound, dll)
        Debug.Log("Game Paused");
    }
    
    /// <summary>
    /// Resume game dari status pause
    /// </summary>
    public void ResumeGame()
    {
        // Set time scale kembali ke normal
        Time.timeScale = 1f;
        
        // Nonaktifkan menu pause
        SetPauseMenuActive(false);
        
        // Tampilkan kembali UI gameplay jika ada
        if (gameplayUI != null)
        {
            gameplayUI.SetActive(true);
        }
        
        // Pastikan settings popup juga ditutup
        if (settingsPopup != null)
        {
            settingsPopup.SetActive(false);
        }
        
        Debug.Log("Game Resumed");
    }
    
    /// <summary>
    /// Kembali ke main menu / home
    /// </summary>
    public void GoToMainMenu()
    {
        // Pastikan time scale kembali normal sebelum pindah scene
        Time.timeScale = 1f;
        
        // Tambahkan konfirmasi dialog jika diperlukan
        // ...
        
        // Load main menu scene
        Debug.Log("Going to Main Menu: " + mainMenuSceneName);
        SceneManager.LoadScene(mainMenuSceneName);
    }
    
    /// <summary>
    /// Menampilkan popup settings
    /// </summary>
    public void ShowSettingsPopup()
    {
        if (settingsPopup != null)
        {
            // Aktifkan settings popup
            settingsPopup.SetActive(true);
            
            // Memastikan semua child objects aktif untuk settings popup saja
            ActivateAllChildren(settingsPopup.transform);
            
            // Pastikan posisi popup benar
            RectTransform rect = settingsPopup.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Posisikan di tengah canvas
                rect.anchoredPosition = Vector2.zero;
            }
            
            // Memastikan popup berada di depan
            Canvas popupCanvas = settingsPopup.GetComponent<Canvas>();
            if (popupCanvas != null)
            {
                popupCanvas.sortingOrder = 15; // Lebih tinggi dari pause menu
            }
            
            Debug.Log("Settings Popup Shown");
        }
        else
        {
            Debug.LogError("Settings Popup reference is missing! Please assign in Inspector.");
        }
    }
    
    /// <summary>
    /// Menutup popup settings dan kembali ke menu pause
    /// </summary>
    public void CloseSettingsPopup()
    {
        if (settingsPopup != null)
        {
            settingsPopup.SetActive(false);
            Debug.Log("Settings Popup Closed");
        }
    }
    
    /// <summary>
    /// Mengatur visibility menu pause
    /// </summary>
    private void SetPauseMenuActive(bool active)
    {
        if (pauseMenuCanvas != null)
        {
            pauseMenuCanvas.SetActive(active);
            
            // Jika menu pause diaktifkan, pastikan komponen interaktif
            if (active)
            {
                // Hanya aktifkan child objects yang bukan settings popup
                ActivateMenuChildrenOnly(pauseMenuCanvas.transform);
                
                // Pastikan CanvasGroup mengizinkan interaksi
                CanvasGroup canvasGroup = pauseMenuCanvas.GetComponent<CanvasGroup>();
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = 1f;
                    canvasGroup.interactable = true;
                    canvasGroup.blocksRaycasts = true;
                }
            }
        }
    }
    
    /// <summary>
    /// Aktifkan child objects kecuali settings popup
    /// </summary>
    private void ActivateMenuChildrenOnly(Transform parent)
    {
        foreach (Transform child in parent)
        {
            // Skip settings popup saat mengaktifkan menu pause
            if (settingsPopup != null && child.gameObject == settingsPopup)
            {
                continue; // Jangan aktifkan settings popup
            }
            
            child.gameObject.SetActive(true);
            
            // Pastikan jika ada CanvasGroup, propertinya mendukung interaksi
            CanvasGroup canvasGroup = child.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
            
            // Aktifkan juga Button jika ada
            Button button = child.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = true;
            }
            
            // Rekursif untuk child objects dalam child ini (kecuali settings popup)
            if (settingsPopup == null || child.gameObject != settingsPopup)
            {
                ActivateMenuChildrenOnly(child);
            }
        }
    }
    
    /// <summary>
    /// Memastikan semua child objects aktif (untuk settings popup)
    /// </summary>
    private void ActivateAllChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(true);
            
            // Pastikan jika ada CanvasGroup, propertinya mendukung interaksi
            CanvasGroup canvasGroup = child.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
            
            // Aktifkan juga Button jika ada
            Button button = child.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = true;
            }
        }
    }
}