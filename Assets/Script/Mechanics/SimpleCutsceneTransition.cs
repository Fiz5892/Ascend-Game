using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;

public class SimpleCutsceneTransition : MonoBehaviour
{
    [Header("Scene to Load")]
    public string nextSceneName = "GameplayScene"; // Ganti dengan nama scene Anda
    
    private PlayableDirector playableDirector;
    private bool sceneTransitioned = false;

    void Start()
    {
        // Ambil PlayableDirector dari GameObject yang sama atau cari di scene
        playableDirector = GetComponent<PlayableDirector>();
        
        if (playableDirector == null)
        {
            playableDirector = FindObjectOfType<PlayableDirector>();
        }
        
        if (playableDirector == null)
        {
            Debug.LogError("PlayableDirector tidak ditemukan! Pastikan ada Timeline dalam scene.");
            return;
        }
        
        // Subscribe ke event stopped
        playableDirector.stopped += OnTimelineStopped;
        
        Debug.Log("CutsceneTransition: Menunggu Timeline selesai...");
    }

    void Update()
    {
        // Cek manual jika Timeline sudah selesai
        if (playableDirector != null && !sceneTransitioned)
        {
            // Jika Timeline sudah mencapai akhir
            if (playableDirector.time >= playableDirector.duration && 
                playableDirector.state != PlayState.Playing)
            {
                TransitionToNextScene();
            }
        }
        
        // Tombol skip (opsional)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SkipCutscene();
        }
    }

    // Callback ketika Timeline berhenti
    void OnTimelineStopped(PlayableDirector director)
    {
        if (director == playableDirector && !sceneTransitioned)
        {
            Debug.Log("Timeline selesai! Pindah ke scene berikutnya...");
            TransitionToNextScene();
        }
    }

    // Fungsi untuk pindah ke scene berikutnya
    void TransitionToNextScene()
    {
        if (sceneTransitioned) return;
        
        sceneTransitioned = true;
        
        // Tambahan delay kecil jika diperlukan
        Invoke(nameof(LoadNextScene), 0.5f);
    }

    void LoadNextScene()
    {
        Debug.Log($"Loading scene: {nextSceneName}");
        SceneManager.LoadScene(nextSceneName);
    }

    // Fungsi skip cutscene
    public void SkipCutscene()
    {
        if (sceneTransitioned) return;
        
        Debug.Log("Cutscene di-skip!");
        
        if (playableDirector != null)
        {
            playableDirector.Stop();
        }
        
        TransitionToNextScene();
    }

    void OnDestroy()
    {
        // Unsubscribe dari event untuk mencegah memory leak
        if (playableDirector != null)
        {
            playableDirector.stopped -= OnTimelineStopped;
        }
    }
}