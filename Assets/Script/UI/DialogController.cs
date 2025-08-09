using UnityEngine;
using TMPro;

public class DialogController : MonoBehaviour
{
    public GameObject dialogUI;
    public TextMeshProUGUI dialogText;

    public void ShowDialog(string text)
    {
        dialogUI.SetActive(true);
        dialogText.text = text;
    }

    public void HideDialog()
    {
        dialogUI.SetActive(false);
    }
}
