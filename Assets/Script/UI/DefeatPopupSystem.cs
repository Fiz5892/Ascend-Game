using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Platformer.Mechanics;
using System.Collections;

namespace Platformer.UI
{
    /// <summary>
    /// Sistem popup defeat yang lengkap dan mudah digunakan
    /// Menggantikan kebutuhan PopupController yang kompleks
    /// </summary>
    public class DefeatPopupSystem : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject defeatPopupPanel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button mainMenuButton; // Optional
        
        [Header("Visual Elements")]
        [SerializeField] private Image backgroundOverlay;
        [SerializeField] private GameObject skullIcon;
        [SerializeField] private Text defeatText; // Atau TextMeshProUGUI
        
        [Header("Animation Settings")]
        [SerializeField] private bool useAnimation = true;
        [SerializeField] private float fadeInDuration = 0.5f;
        [SerializeField] private float popupDelay = 1f;
        [SerializeField] private AnimationCurve popupCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("Audio Settings")]
        [SerializeField] private AudioClip defeatSound;
        [SerializeField] private AudioSource audioSource;
        
        [Header("Scene Settings")]
        [SerializeField] private string mainMenuSceneName = "Main Menu";
        
        // Private variables
        private Health playerHealth;
        private bool isPopupActive = false;
        private CanvasGroup popupCanvasGroup;
        private RectTransform popupRectTransform;
        
        #region Unity Lifecycle
        
        void Start()
        {
            InitializeSystem();
            SetupPlayerHealthMonitoring();
            SetupUI();
            SetupButtons();
        }
        
        void OnDestroy()
        {
            CleanupHealthEvents();
        }
        
        #endregion
        
        #region Initialization
        
        /// <summary>
        /// Inisialisasi sistem popup
        /// </summary>
        private void InitializeSystem()
        {
            // Setup canvas group untuk animasi
            if (defeatPopupPanel != null)
            {
                popupCanvasGroup = defeatPopupPanel.GetComponent<CanvasGroup>();
                if (popupCanvasGroup == null)
                {
                    popupCanvasGroup = defeatPopupPanel.AddComponent<CanvasGroup>();
                }
                
                popupRectTransform = defeatPopupPanel.GetComponent<RectTransform>();
            }
            
            // Setup audio source
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null && defeatSound != null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            
            Debug.Log("DefeatPopupSystem: Initialization complete");
        }
        
        /// <summary>
        /// Setup monitoring health player
        /// </summary>
        private void SetupPlayerHealthMonitoring()
        {
            // Cari player dengan berbagai cara
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            
            if (player == null)
            {
                // Backup: cari berdasarkan nama
                player = GameObject.Find("Player");
            }
            
            if (player == null)
            {
                // Backup: cari component Health di scene
                Health[] allHealths = FindObjectsOfType<Health>();
                foreach (var health in allHealths)
                {
                    if (health.gameObject.name.ToLower().Contains("player"))
                    {
                        player = health.gameObject;
                        break;
                    }
                }
            }
            
            if (player != null)
            {
                playerHealth = player.GetComponent<Health>();
                if (playerHealth != null)
                {
                    playerHealth.OnHealthChanged += OnPlayerHealthChanged;
                    Debug.Log("DefeatPopupSystem: Health monitoring setup for " + player.name);
                }
                else
                {
                    Debug.LogError("DefeatPopupSystem: Health component tidak ditemukan pada " + player.name);
                }
            }
            else
            {
                Debug.LogError("DefeatPopupSystem: Player GameObject tidak ditemukan!");
            }
        }
        
        /// <summary>
        /// Setup UI elements
        /// </summary>
        private void SetupUI()
        {
            // Pastikan popup tidak aktif di awal
            if (defeatPopupPanel != null)
            {
                defeatPopupPanel.SetActive(false);
            }
            
            // Setup canvas group
            if (popupCanvasGroup != null)
            {
                popupCanvasGroup.alpha = 0f;
                popupCanvasGroup.interactable = false;
                popupCanvasGroup.blocksRaycasts = false;
            }
            
            // Setup background overlay
            if (backgroundOverlay != null)
            {
                Color overlayColor = backgroundOverlay.color;
                overlayColor.a = 0f;
                backgroundOverlay.color = overlayColor;
            }
        }
        
        /// <summary>
        /// Setup button events
        /// </summary>
        private void SetupButtons()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(OnRestartClicked);
            }
            else
            {
                Debug.LogWarning("DefeatPopupSystem: Restart button belum di-assign!");
            }
            
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(OnQuitClicked);
            }
            else
            {
                Debug.LogWarning("DefeatPopupSystem: Quit button belum di-assign!");
            }
            
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }
        
        #endregion
        
        #region Health Events
        
        /// <summary>
        /// Dipanggil ketika health player berubah
        /// </summary>
        private void OnPlayerHealthChanged(int currentHealth, int maxHealth)
        {
            if (currentHealth <= 0 && !isPopupActive)
            {
                StartCoroutine(ShowDefeatPopupDelayed());
            }
        }
        
        /// <summary>
        /// Cleanup health events
        /// </summary>
        private void CleanupHealthEvents()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= OnPlayerHealthChanged;
            }
        }
        
        #endregion
        
        #region Popup Display
        
        /// <summary>
        /// Menampilkan popup defeat dengan delay
        /// </summary>
        private IEnumerator ShowDefeatPopupDelayed()
        {
            yield return new WaitForSeconds(popupDelay);
            ShowDefeatPopup();
        }
        
        /// <summary>
        /// Menampilkan popup defeat
        /// </summary>
        private void ShowDefeatPopup()
        {
            if (isPopupActive) return;
            
            isPopupActive = true;
            
            // Play sound effect
            if (audioSource != null && defeatSound != null)
            {
                audioSource.PlayOneShot(defeatSound);
            }
            
            // Aktivasi popup panel
            if (defeatPopupPanel != null)
            {
                defeatPopupPanel.SetActive(true);
            }
            
            // Pause game
            Time.timeScale = 0f;
            
            // Animasi popup
            if (useAnimation)
            {
                StartCoroutine(AnimatePopupIn());
            }
            else
            {
                // Langsung tampilkan tanpa animasi
                if (popupCanvasGroup != null)
                {
                    popupCanvasGroup.alpha = 1f;
                    popupCanvasGroup.interactable = true;
                    popupCanvasGroup.blocksRaycasts = true;
                }
            }
            
            Debug.Log("DefeatPopupSystem: Defeat popup displayed");
        }
        
        /// <summary>
        /// Animasi popup masuk
        /// </summary>
        private IEnumerator AnimatePopupIn()
        {
            float elapsedTime = 0f;
            
            while (elapsedTime < fadeInDuration)
            {
                float progress = elapsedTime / fadeInDuration;
                float curveValue = popupCurve.Evaluate(progress);
                
                // Fade in canvas group
                if (popupCanvasGroup != null)
                {
                    popupCanvasGroup.alpha = curveValue;
                }
                
                // Fade in background overlay
                if (backgroundOverlay != null)
                {
                    Color overlayColor = backgroundOverlay.color;
                    overlayColor.a = curveValue * 0.8f; // 80% opacity
                    backgroundOverlay.color = overlayColor;
                }
                
                // Scale animation untuk popup
                if (popupRectTransform != null)
                {
                    float scale = Mathf.Lerp(0.5f, 1f, curveValue);
                    popupRectTransform.localScale = Vector3.one * scale;
                }
                
                elapsedTime += Time.unscaledDeltaTime;
                yield return null;
            }
            
            // Pastikan nilai final benar
            if (popupCanvasGroup != null)
            {
                popupCanvasGroup.alpha = 1f;
                popupCanvasGroup.interactable = true;
                popupCanvasGroup.blocksRaycasts = true;
            }
            
            if (popupRectTransform != null)
            {
                popupRectTransform.localScale = Vector3.one;
            }
        }
        
        /// <summary>
        /// Menyembunyikan popup defeat
        /// </summary>
        private void HideDefeatPopup()
        {
            if (defeatPopupPanel != null)
            {
                defeatPopupPanel.SetActive(false);
            }
            
            isPopupActive = false;
            Time.timeScale = 1f;
        }
        
        #endregion
        
        #region Button Events
        
        /// <summary>
        /// Restart game
        /// </summary>
        /// <summary>
        /// Restart game
        /// </summary>
        private void OnRestartClicked()
        {
            Debug.Log("DefeatPopupSystem: Restarting game...");
            
            // Resume time sebelum reload
            Time.timeScale = 1f;
            
            // TAMBAHAN: Restart background music sebelum reload scene
            if (BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.PlayMusic();
                Debug.Log("Background music restarted before scene reload");
            }
            
            // Reload scene
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Kembali ke main menu
        /// </summary>
        private void OnMainMenuClicked()
        {
            Debug.Log("DefeatPopupSystem: Loading main menu...");
            
            // Resume time sebelum load scene
            Time.timeScale = 1f;
            
            // TAMBAHAN: Restart background music sebelum pindah scene
            if (BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.PlayMusic();
                Debug.Log("Background music restarted before loading main menu");
            }
            
            // Cek apakah scene Main Menu ada dalam Build Settings
            try
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"DefeatPopupSystem: Gagal load scene '{mainMenuSceneName}'. " +
                            $"Pastikan scene sudah ditambahkan ke Build Settings. Error: {e.Message}");
                
                // Fallback: restart current scene jika main menu tidak ditemukan
                Debug.Log("DefeatPopupSystem: Fallback - Restarting current scene...");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        private void OnQuitClicked()
        {
            Debug.Log("DefeatPopupSystem: Quitting game...");
            
            // Resume time
            Time.timeScale = 1f;
            
            // Quit application
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
        
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Method untuk trigger popup secara manual (untuk testing)
        /// </summary>
        [ContextMenu("Test Defeat Popup")]
        public void TestDefeatPopup()
        {
            if (!isPopupActive)
            {
                ShowDefeatPopup();
            }
        }
        
        /// <summary>
        /// Method untuk force hide popup
        /// </summary>
        public void ForceHidePopup()
        {
            HideDefeatPopup();
        }
        
        /// <summary>
        /// Method untuk mengecek apakah popup aktif
        /// </summary>
        public bool IsPopupActive()
        {
            return isPopupActive;
        }
        
        /// <summary>
        /// Method untuk mengubah nama scene main menu
        /// </summary>
        public void SetMainMenuSceneName(string sceneName)
        {
            mainMenuSceneName = sceneName;
        }
        
        #endregion
    }
}