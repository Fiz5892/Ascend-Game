using UnityEngine;
using UnityEngine.SceneManagement; // Diperlukan untuk loading scene

public class SceneLoader : MonoBehaviour
{
    // Scene yang akan dimuat ketika tombol Start ditekan
    // Gunakan nama scene atau indeks scene (int)
    public string gameplaySceneName = "Level 1"; // Ganti dengan nama scene gameplay Anda
    
    // Alternatif menggunakan indeks scene
    // public int gameplaySceneIndex = 1;
    
    // Fungsi untuk tombol Start
    public void StartGame()
    {
        Debug.Log("Starting game - Loading scene: " + gameplaySceneName);
        
        // Load scene berdasarkan nama
        SceneManager.LoadScene(gameplaySceneName);
        
        // Atau, jika menggunakan indeks:
        // SceneManager.LoadScene(gameplaySceneIndex);
    }
    
    // Fungsi opsional untuk menambahkan transisi fade
    public void StartGameWithTransition()
    {
        Debug.Log("Starting game with transition...");
        
        // Memulai proses loading secara asinkron (bisa ditambahkan loading bar)
        StartCoroutine(LoadGameplayAsync());
    }
    
    // Coroutine untuk loading asinkron dengan kemungkinan menampilkan progress
    private System.Collections.IEnumerator LoadGameplayAsync()
    {
        // Mulai loading scene secara asinkron
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(gameplaySceneName);
        
        // Tunggu hingga scene selesai loading
        while (!asyncLoad.isDone)
        {
            // Anda bisa menggunakan asyncLoad.progress (0.0 to 0.9) untuk loading bar
            float progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            Debug.Log("Loading progress: " + (progress * 100) + "%");
            
            // Tunggu frame berikutnya
            yield return null;
        }
    }
}