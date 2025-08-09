using UnityEngine;

public class QuitManager : MonoBehaviour
{
    public void QuitGame()
    {
        Debug.Log("Quitting game from QuitManager...");
        
        #if UNITY_EDITOR
            // Keluar dari mode Play di Unity Editor
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            // Keluar dari aplikasi di build game
            Application.Quit();
        #endif
    }
}