using UnityEngine;

public class BackgroundMusicManager : MonoBehaviour
{
    [Header("Background Music Settings")]
    public AudioClip[] backgroundTracks; // Array untuk multiple track
    public int currentTrackIndex = 0;
    
    [Range(0f, 1f)]
    public float musicVolume = 0.5f;
    
    [Header("Behavior Settings")]
    public bool playOnStart = true;
    public bool shuffleMode = false;
    public bool fadeInOut = true;
    public float fadeSpeed = 1f;
    
    private AudioSource audioSource;
    private bool isPlaying = false;
    private bool isFading = false;
    
    // Singleton pattern (opsional - agar bisa diakses dari script lain)
    public static BackgroundMusicManager Instance { get; private set; }
    
    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Musik tetap ada saat ganti scene
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Setup AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        ConfigureAudioSource();
    }
    
    private void Start()
    {
        if (playOnStart && backgroundTracks.Length > 0)
        {
            PlayMusic();
        }
    }
    
    private void ConfigureAudioSource()
    {
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = musicVolume;
        audioSource.spatialBlend = 0f; // 2D sound
        audioSource.priority = 64; // Lower priority than SFX
    }
    
    public void PlayMusic()
    {
        if (backgroundTracks.Length == 0) return;
        
        if (backgroundTracks[currentTrackIndex] != null)
        {
            audioSource.clip = backgroundTracks[currentTrackIndex];
            
            if (fadeInOut && !isPlaying)
            {
                StartCoroutine(FadeIn());
            }
            else
            {
                audioSource.volume = musicVolume;
                audioSource.Play();
            }
            
            isPlaying = true;
            Debug.Log($"Playing background music: {backgroundTracks[currentTrackIndex].name}");
        }
    }
    
    public void StopMusic()
    {
        if (fadeInOut && isPlaying)
        {
            StartCoroutine(FadeOut());
        }
        else
        {
            audioSource.Stop();
            isPlaying = false;
        }
    }
    
    public void NextTrack()
    {
        if (backgroundTracks.Length <= 1) return;
        
        if (shuffleMode)
        {
            int newIndex;
            do
            {
                newIndex = Random.Range(0, backgroundTracks.Length);
            } while (newIndex == currentTrackIndex && backgroundTracks.Length > 1);
            currentTrackIndex = newIndex;
        }
        else
        {
            currentTrackIndex = (currentTrackIndex + 1) % backgroundTracks.Length;
        }
        
        if (isPlaying)
        {
            StopMusic();
            PlayMusic();
        }
    }
    
    public void SetVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (!isFading)
        {
            audioSource.volume = musicVolume;
        }
    }
    
    public void ToggleMute()
    {
        if (audioSource.volume > 0)
        {
            audioSource.volume = 0;
        }
        else
        {
            audioSource.volume = musicVolume;
        }
    }
    
    private System.Collections.IEnumerator FadeIn()
    {
        isFading = true;
        audioSource.volume = 0;
        audioSource.Play();
        
        while (audioSource.volume < musicVolume)
        {
            audioSource.volume += fadeSpeed * Time.deltaTime;
            yield return null;
        }
        
        audioSource.volume = musicVolume;
        isFading = false;
    }
    
    private System.Collections.IEnumerator FadeOut()
    {
        isFading = true;
        float startVolume = audioSource.volume;
        
        while (audioSource.volume > 0)
        {
            audioSource.volume -= fadeSpeed * Time.deltaTime;
            yield return null;
        }
        
        audioSource.Stop();
        audioSource.volume = startVolume;
        isPlaying = false;
        isFading = false;
    }
    
    // Method untuk kontrol dari script lain
    public bool IsPlaying()
    {
        return isPlaying && audioSource.isPlaying;
    }
    
    public string GetCurrentTrackName()
    {
        if (backgroundTracks.Length > 0 && backgroundTracks[currentTrackIndex] != null)
        {
            return backgroundTracks[currentTrackIndex].name;
        }
        return "No Track";
    }
}