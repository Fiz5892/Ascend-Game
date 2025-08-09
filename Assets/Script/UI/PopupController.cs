using UnityEngine;
using UnityEngine.UI;

public class PopupController : MonoBehaviour
{
    public GameObject popupControlContainer;
    public GameObject popupAboutContainer;  // Tambahan untuk About popup
    public GameObject mainMenuContainer;
   
    // Tambahkan untuk debugging
    private void Start()
    {
        // Validasi referensi pada start
        if (popupControlContainer == null)
        {
            Debug.LogError("Popup Control Container reference is missing! Please assign in Inspector.");
        }
        
        if (popupAboutContainer == null)
        {
            Debug.LogError("Popup About Container reference is missing! Please assign in Inspector.");
        }
       
        // Pastikan popup tidak aktif di awal
        if (popupControlContainer != null)
        {
            popupControlContainer.SetActive(false);
        }
        
        if (popupAboutContainer != null)
        {
            popupAboutContainer.SetActive(false);
        }
    }
   
    public void ToggleControlPopup()
    {
        if (popupControlContainer != null)
        {
            // Menampilkan popup dan mencetak status sebelumnya
            bool currentStatus = popupControlContainer.activeSelf;
            Debug.Log("Current popup status: " + currentStatus + ", changing to: " + !currentStatus);
           
            // Buat popup terlihat dan aktif
            popupControlContainer.SetActive(true);
           
            // Memastikan child objects juga aktif
            ActivateAllChildren(popupControlContainer.transform);
           
            // Pastikan posisi popup benar
            RectTransform rect = popupControlContainer.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Posisikan di tengah canvas
                rect.anchoredPosition = Vector2.zero;
                Debug.Log("Popup positioned at center: " + rect.anchoredPosition);
            }
           
            // Memastikan popup berada di depan
            Canvas popupCanvas = popupControlContainer.GetComponent<Canvas>();
            if (popupCanvas != null)
            {
                popupCanvas.sortingOrder = 10; // Angka tinggi untuk memastikan di depan
                Debug.Log("Set popup canvas sorting order to: 10");
            }
           
            // Periksa jika memiliki CanvasGroup
            CanvasGroup canvasGroup = popupControlContainer.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                Debug.Log("Set CanvasGroup properties to visible and interactive");
            }
        }
        else
        {
            Debug.LogError("popupControlContainer is NULL! Please assign in Inspector");
        }
    }
    
    // Fungsi untuk menampilkan About popup
    public void ToggleAboutPopup()
    {
        if (popupAboutContainer != null)
        {
            // Menampilkan popup dan mencetak status sebelumnya
            bool currentStatus = popupAboutContainer.activeSelf;
            Debug.Log("Current about popup status: " + currentStatus + ", changing to: " + !currentStatus);
           
            // Buat popup terlihat dan aktif
            popupAboutContainer.SetActive(true);
           
            // Memastikan child objects juga aktif
            ActivateAllChildren(popupAboutContainer.transform);
           
            // Pastikan posisi popup benar
            RectTransform rect = popupAboutContainer.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Posisikan di tengah canvas
                rect.anchoredPosition = Vector2.zero;
                Debug.Log("About popup positioned at center: " + rect.anchoredPosition);
            }
           
            // Memastikan popup berada di depan
            Canvas popupCanvas = popupAboutContainer.GetComponent<Canvas>();
            if (popupCanvas != null)
            {
                popupCanvas.sortingOrder = 10; // Angka tinggi untuk memastikan di depan
                Debug.Log("Set about popup canvas sorting order to: 10");
            }
           
            // Periksa jika memiliki CanvasGroup
            CanvasGroup canvasGroup = popupAboutContainer.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                Debug.Log("Set About CanvasGroup properties to visible and interactive");
            }
        }
        else
        {
            Debug.LogError("popupAboutContainer is NULL! Please assign in Inspector");
        }
    }
    
    // Fungsi untuk back button dari Control popup
    public void CloseControlPopupAndShowMainMenu()
    {
        // Tutup popup
        if (popupControlContainer != null)
        {
            popupControlContainer.SetActive(false);
            Debug.Log("Control popup closed");
        }
       
        // Pastikan main menu ditampilkan
        if (mainMenuContainer != null)
        {
            mainMenuContainer.SetActive(true);
            Debug.Log("Main menu activated");
        }
        else
        {
            Debug.LogError("Main Menu Container reference is missing!");
        }
    }
    
    // Fungsi untuk back button dari About popup
    public void CloseAboutPopupAndShowMainMenu()
    {
        // Tutup about popup
        if (popupAboutContainer != null)
        {
            popupAboutContainer.SetActive(false);
            Debug.Log("About popup closed");
        }
       
        // Pastikan main menu ditampilkan
        if (mainMenuContainer != null)
        {
            mainMenuContainer.SetActive(true);
            Debug.Log("Main menu activated");
        }
        else
        {
            Debug.LogError("Main Menu Container reference is missing!");
        }
    }
    
    // Fungsi generic untuk menutup semua popup dan kembali ke main menu
    public void CloseAllPopupsAndShowMainMenu()
    {
        // Tutup semua popup
        if (popupControlContainer != null)
        {
            popupControlContainer.SetActive(false);
            Debug.Log("Control popup closed");
        }
        
        if (popupAboutContainer != null)
        {
            popupAboutContainer.SetActive(false);
            Debug.Log("About popup closed");
        }
       
        // Pastikan main menu ditampilkan
        if (mainMenuContainer != null)
        {
            mainMenuContainer.SetActive(true);
            Debug.Log("Main menu activated");
        }
        else
        {
            Debug.LogError("Main Menu Container reference is missing!");
        }
    }
   
    // Fungsi untuk memastikan semua child objects aktif
    private void ActivateAllChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(true);
            Debug.Log("Activated child: " + child.name);
        }
    }
}