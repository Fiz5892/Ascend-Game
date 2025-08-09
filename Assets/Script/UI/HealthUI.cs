using UnityEngine;
using UnityEngine.UI;
using Platformer.Mechanics;

public class HealthUI : MonoBehaviour
{
    [SerializeField] private GameObject[] heartIcons;
    private Health playerHealth;
    
    void Start()
    {
        // Dapatkan referensi ke komponen Health pada Player
        playerHealth = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        
        if (playerHealth == null)
        {
            Debug.LogError("Player Health component tidak ditemukan!");
            return;
        }
        
        // Subscribe ke event health change
        playerHealth.OnHealthChanged += UpdateHealthUI;
        
        // Update UI pertama kali
        UpdateHealthUI(playerHealth.CurrentHP, playerHealth.maxHP);
    }
    
    void OnDestroy()
    {
        // Unsubscribe untuk menghindari memory leak
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateHealthUI;
    }
    
    // Method yang dipanggil ketika health berubah
    private void UpdateHealthUI(int currentHealth, int maxHealth)
    {
        // Pastikan array heartIcons memiliki elemen
        if (heartIcons == null || heartIcons.Length == 0)
        {
            Debug.LogWarning("Heart icons belum diassign di inspector!");
            return;
        }
        
        // Update tampilan hati
        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] != null)
            {
                // Aktifkan hati jika i < currentHealth, nonaktifkan jika tidak
                heartIcons[i].SetActive(i < currentHealth);
            }
        }
    }
}