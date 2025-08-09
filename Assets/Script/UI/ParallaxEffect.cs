using UnityEngine;

public class ParallaxEffect : MonoBehaviour
{
    public Vector2 parallaxFactor = new Vector2(0.5f, 0.5f); // Kecepatan gerak background
    public bool useCameraFollow = true;
    public GameObject cam;

    private Vector3 lastCamPos;
    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;

        if (useCameraFollow && cam != null)
        {
            lastCamPos = cam.transform.position;
        }
    }

    void Update()
    {
        if (useCameraFollow && cam != null)
        {
            Vector3 delta = cam.transform.position - lastCamPos;
            transform.position += new Vector3(delta.x * parallaxFactor.x, delta.y * parallaxFactor.y, 0);
            lastCamPos = cam.transform.position;
        }
        else
        {
            // Tanpa kamera, tetap gerak otomatis sedikit-sedikit
            float moveX = Time.deltaTime * parallaxFactor.x;
            float moveY = Time.deltaTime * parallaxFactor.y;
            transform.position += new Vector3(moveX, moveY, 0);
        }
    }
}