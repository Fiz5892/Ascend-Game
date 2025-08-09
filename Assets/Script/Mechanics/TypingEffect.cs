using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class TypingEffect : MonoBehaviour
{
    public string[] storyParts = {
        "Di sebuah desa hijau yang damai bernama Soara...",
        "Warga hidup tenteram dalam keharmonisan.",
        "Namun kebahagiaan itu hancur ketika Kaelgor dan pasukan skeleton menyerang.",
        "Desa yang indah berubah menjadi reruntuhan, banyak nyawa melayang.",
        "Vlad, satu-satunya yang selamat, menemukan artefak kuno di desanya.",
        "Artefak itu memberikan kekuatan waktu yang dahsyat.",
        "Kini saatnya balas dendam..."
    };
    
    public float typingSpeed = 0.05f;
    public TextMeshProUGUI textComponent;
    public GameObject continueButton;
    public GameObject skipButton;
    
    // Tambahan untuk menampilkan nama scene pada button skip
    public string nextSceneName = "Level 1"; // Nama scene yang akan dituju
    
    private int currentStoryIndex = 0;
    private bool isTyping = false;
    private Coroutine typingCoroutine;

    private void Start()
    {
        textComponent.text = "";
        continueButton.SetActive(false);
        skipButton.SetActive(true);
        
        ShowNextStory();
    }

    void ShowNextStory()
    {
        if (currentStoryIndex < storyParts.Length)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
            }
            typingCoroutine = StartCoroutine(TypeCurrentStory());
        }
        else
        {
            LoadLevel1();
        }
    }

    IEnumerator TypeCurrentStory()
    {
        isTyping = true;
        textComponent.text = "";
        continueButton.SetActive(false);
        
        foreach (char c in storyParts[currentStoryIndex])
        {
            textComponent.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }
        
        isTyping = false;
        continueButton.SetActive(true);
    }

    public void ContinueStory()
    {
        currentStoryIndex++;
        ShowNextStory();
    }

    public void SkipStory()
    {
        LoadLevel1();
    }

    public void LoadLevel1()
    {
        try
        {
            SceneManager.LoadScene(nextSceneName);
        }
        catch (System.Exception)
        {
            SceneManager.LoadScene(1);
        }
    }

    public void LoadLevel1Alternative()
    {
        StartCoroutine(LoadSceneCoroutine());
    }

    IEnumerator LoadSceneCoroutine()
    {
        yield return new WaitForSeconds(0.1f);
        SceneManager.LoadScene(nextSceneName);
    }

    // Method tambahan untuk mengubah target scene secara dinamis
    public void SetNextScene(string sceneName)
    {
        nextSceneName = sceneName;
    }
}