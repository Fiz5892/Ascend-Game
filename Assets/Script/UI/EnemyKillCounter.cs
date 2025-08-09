using UnityEngine;
using TMPro;
using UnityEngine.Events;

public class EnemyKillCounter : MonoBehaviour
{
    [Header("UI Reference")]
    public TextMeshProUGUI killCountText;
    
    [Header("Kill Counter Settings")]
    public string enemyTag = "Enemy";
    
    [Header("Victory Events")]
    [SerializeField] private UnityEvent onAllEnemiesDefeated;
    [SerializeField] private VictoryPortalManager portalManager;
    
    private int totalEnemies = 0;
    private int enemiesKilled = 0;
    private bool allEnemiesDefeated = false;
    
    private static EnemyKillCounter instance;
    public static EnemyKillCounter Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<EnemyKillCounter>();
            return instance;
        }
    }
    
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        // Hitung musuh hanya sekali saat game mulai
        totalEnemies = GameObject.FindGameObjectsWithTag(enemyTag).Length;
        UpdateUI();
        
        // Find portal manager if not assigned
        if (portalManager == null)
        {
            portalManager = FindObjectOfType<VictoryPortalManager>();
        }
        
        Debug.Log($"Level started with {totalEnemies} enemies to defeat.");
    }
    
    public void AddKill()
    {
        enemiesKilled++;
        UpdateUI();
        Debug.Log($"Enemy killed! Progress: {enemiesKilled}/{totalEnemies}");
        
        if (enemiesKilled >= totalEnemies && totalEnemies > 0 && !allEnemiesDefeated)
        {
            OnAllEnemiesDefeated();
        }
    }
    
    private void UpdateUI()
    {
        if (killCountText != null)
        {
            killCountText.text = $"{enemiesKilled}/{totalEnemies}";
            
            // Change color when all enemies defeated
            if (enemiesKilled >= totalEnemies && totalEnemies > 0)
            {
                killCountText.color = Color.green;
            }
        }
    }
    
    private void OnAllEnemiesDefeated()
    {
        if (allEnemiesDefeated) return; // Prevent multiple calls
        
        allEnemiesDefeated = true;
        Debug.Log("All enemies defeated!");
        
        // Trigger unity events
        onAllEnemiesDefeated?.Invoke();
        
        // Notify portal manager if available
        if (portalManager != null)
        {
            Debug.Log("Notifying portal manager to spawn victory portal.");
        }
        else
        {
            Debug.LogWarning("No VictoryPortalManager found! Portal won't spawn automatically.");
        }
    }
    
    public void ResetCounter()
    {
        enemiesKilled = 0;
        allEnemiesDefeated = false;
        // Reset tidak menyentuh totalEnemies, karena tetap
        UpdateUI();
        
        if (killCountText != null)
        {
            killCountText.color = Color.white; // Reset color
        }
    }
    
    // Untuk level baru - reset semua data
    public void ResetForNewLevel()
    {
        enemiesKilled = 0;
        allEnemiesDefeated = false;
        totalEnemies = GameObject.FindGameObjectsWithTag(enemyTag).Length;
        UpdateUI();
        
        if (killCountText != null)
        {
            killCountText.color = Color.white;
        }
        
        Debug.Log($"Reset for new level. Total enemies: {totalEnemies}");
    }
    
    // Untuk menambah total musuh jika ada spawn baru saat runtime
    public void RegisterEnemy()
    {
        totalEnemies++;
        UpdateUI();
        Debug.Log($"New enemy registered. Total enemies: {totalEnemies}");
    }
    
    public void UnregisterEnemy()
    {
        if (totalEnemies > 0)
        {
            totalEnemies--;
            UpdateUI();
            Debug.Log($"Enemy unregistered. Total enemies: {totalEnemies}");
        }
    }
    
    // Getters
    public int GetEnemiesKilled() => enemiesKilled;
    public int GetTotalEnemies() => totalEnemies;
    public float GetKillProgress() => totalEnemies > 0 ? (float)enemiesKilled / totalEnemies : 0f;
    public bool AreAllEnemiesDefeated() => allEnemiesDefeated;
    
    // Setter untuk portal manager
    public void SetPortalManager(VictoryPortalManager manager)
    {
        portalManager = manager;
    }
}