using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using System.IO;

public class OpeningVideoPlayer : MonoBehaviour
{
    public RawImage rawImage;
    public VideoPlayer videoPlayer;

    void Start()
    {
        // Tentukan path video
        string path = Path.Combine(Application.streamingAssetsPath, "logo.mp4");
        videoPlayer.url = path;

        // Ketika video sudah siap
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;

        videoPlayer.Prepare();
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        rawImage.texture = vp.texture;
        vp.Play();
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        SceneManager.LoadScene("MainMenu"); // Ganti dengan scene tujuanmu
    }

    void Update()
    {
        if (Input.anyKeyDown || Input.GetMouseButtonDown(0))
        {
            videoPlayer.Stop();
            SceneManager.LoadScene("MainMenu"); // Ganti dengan scene tujuanmu
        }
    }
}
