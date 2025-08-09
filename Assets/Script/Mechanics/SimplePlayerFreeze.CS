using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;

public class SimplePlayerFreeze : MonoBehaviour
{
    [Header("Settings")]
    public string nextSceneName = "GameplayScene";
    public GameObject[] playersToFreeze; // Drag player objects di sini
    
    private PlayableDirector timeline;
    private MonoBehaviour[] originalPlayerScripts;
    private bool[] scriptsEnabledState;

    void Start()
    {
        // Ambil Timeline Director
        timeline = FindObjectOfType<PlayableDirector>();
        
        // Auto-find players jika tidak diset manual
        if (playersToFreeze == null || playersToFreeze.Length == 0)
        {
            playersToFreeze = GameObject.FindGameObjectsWithTag("Player");
        }
        
        // Simpan dan nonaktifkan semua script player
        DisableAllPlayerScripts();
        
        // Subscribe ke Timeline finished event
        if (timeline != null)
        {
            timeline.stopped += OnCutsceneFinished;
        }
    }

    void DisableAllPlayerScripts()
    {
        foreach (GameObject player in playersToFreeze)
        {
            if (player == null) continue;
            
            // Nonaktifkan semua MonoBehaviour pada player
            MonoBehaviour[] scripts = player.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour script in scripts)
            {
                // Jangan nonaktifkan script ini sendiri
                if (script == this) continue;
                
                // Nonaktifkan script yang kemungkinan mengontrol player
                if (script.GetType().Name.Contains("Player") ||
                    script.GetType().Name.Contains("Movement") ||
                    script.GetType().Name.Contains("Controller") ||
                    script.GetType().Name.Contains("Input"))
                {
                    script.enabled = false;
                    Debug.Log($"Disabled: {script.GetType().Name} on {player.name}");
                }
            }
            
            // Nonaktifkan physics
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
            }
            
            Rigidbody2D rb2d = player.GetComponent<Rigidbody2D>();
            if (rb2d != null)
            {
                rb2d.isKinematic = true;
                rb2d.linearVelocity = Vector2.zero;
            }
            
            // Nonaktifkan CharacterController
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }
        }
    }

    void Update()
    {
        // Cek jika cutscene selesai
        if (timeline != null && timeline.time >= timeline.duration && 
            timeline.state != PlayState.Playing)
        {
            LoadNextScene();
        }
        
        // Skip dengan Space key
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SkipCutscene();
        }
    }

    void OnCutsceneFinished(PlayableDirector director)
    {
        LoadNextScene();
    }

    public void SkipCutscene()
    {
        if (timeline != null)
        {
            timeline.Stop();
        }
        LoadNextScene();
    }

    void LoadNextScene()
    {
        // Pastikan tidak ada suara yang berlanjut
        AudioSource[] audioSources = FindObjectsOfType<AudioSource>();
        foreach (AudioSource audio in audioSources)
        {
            audio.Stop();
        }
        
        Debug.Log("Loading next scene: " + nextSceneName);
        SceneManager.LoadScene(nextSceneName);
    }

    void OnDestroy()
    {
        if (timeline != null)
        {
            timeline.stopped -= OnCutsceneFinished;
        }
    }
}