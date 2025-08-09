using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeRewindEffect : MonoBehaviour
{
    [SerializeField] private float duration = 0.5f;
    [SerializeField] private Color effectColor = new Color(0, 0.8f, 1f, 0.5f);
    [SerializeField] private AnimationCurve intensityCurve;
    
    private SpriteRenderer spriteRenderer;
    private Material originalMaterial;
    private Material effectMaterial;
    
    void Start()
    {
        // Mendapatkan sprite renderer dari parent (player)
        spriteRenderer = GetComponentInParent<SpriteRenderer>();
        
        if (spriteRenderer != null)
        {
            // Simpan material asli
            originalMaterial = spriteRenderer.material;
            
            // Buat material efek
            effectMaterial = new Material(Shader.Find("Sprites/Default"));
            effectMaterial.color = effectColor;
            
            // Mulai efek
            StartCoroutine(PlayEffect());
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private IEnumerator PlayEffect()
    {
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Terapkan efek berdasarkan kurva intensitas
            float intensity = intensityCurve.Evaluate(t);
            
            // Efek afterimage
            if (Random.value < 0.2f)
            {
                CreateAfterImage();
            }
            
            yield return null;
        }
        
        // Setelah selesai, hancurkan objek ini
        Destroy(gameObject);
    }
    
    private void CreateAfterImage()
    {
        // Buat salinan sprite player dengan alpha rendah
        GameObject afterImage = new GameObject("AfterImage");
        afterImage.transform.position = transform.position;
        
        SpriteRenderer imageSpriteRenderer = afterImage.AddComponent<SpriteRenderer>();
        imageSpriteRenderer.sprite = spriteRenderer.sprite;
        imageSpriteRenderer.flipX = spriteRenderer.flipX;
        
        // Buat material dengan warna efek tapi lebih transparan
        Material afterImageMaterial = new Material(effectMaterial);
        Color imageColor = effectColor;
        imageColor.a = 0.3f;
        afterImageMaterial.color = imageColor;
        
        imageSpriteRenderer.material = afterImageMaterial;
        
        // Hancurkan setelah beberapa waktu
        Destroy(afterImage, 0.2f);
    }
    
    private void OnDestroy()
    {
        // Pastikan material dikembalikan ke aslinya
        if (spriteRenderer != null && originalMaterial != null)
        {
            spriteRenderer.material = originalMaterial;
        }
    }
}