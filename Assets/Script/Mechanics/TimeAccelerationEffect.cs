using System.Collections;
using UnityEngine;

public class TimeAccelerationEffect : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private Color effectColor = new Color(0, 0.8f, 1f, 0.5f);
    [SerializeField] private float trailLength = 0.5f;
    [SerializeField] private float fadeSpeed = 2.0f;

    [Header("Particle Settings")]
    [SerializeField] private int particleCount = 15;
    [SerializeField] private float particleSpeed = 2.0f;

    private TrailRenderer trail;
    private ParticleSystem particles;

    private void Awake()
    {
        SetupTrailRenderer();
        SetupParticleSystem();
    }

    private void SetupTrailRenderer()
    {
        trail = gameObject.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            trail = gameObject.AddComponent<TrailRenderer>();
        }

        trail.colorGradient = CreateGradient(effectColor);
        trail.time = trailLength;
        trail.minVertexDistance = 0.1f;
        trail.widthCurve = new AnimationCurve(
            new Keyframe(0, 0.5f),
            new Keyframe(1, 0)
        );
        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = effectColor;
        trail.endColor = new Color(effectColor.r, effectColor.g, effectColor.b, 0);
    }

    private void SetupParticleSystem()
    {
        particles = gameObject.GetComponent<ParticleSystem>();
        if (particles == null)
        {
            particles = gameObject.AddComponent<ParticleSystem>();
        }

        var main = particles.main;
        main.startLifetime = 0.5f;
        main.startSpeed = particleSpeed;
        main.startSize = 0.3f;
        main.startColor = effectColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = particleCount;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        particles.Play();
    }

    private Gradient CreateGradient(Color mainColor)
    {
        Gradient gradient = new Gradient();

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(mainColor.a, 0f);
        alphaKeys[1] = new GradientAlphaKey(0f, 1f);

        GradientColorKey[] colorKeys = new GradientColorKey[2];
        colorKeys[0] = new GradientColorKey(mainColor, 0f);
        colorKeys[1] = new GradientColorKey(mainColor, 1f);

        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    public void SetEffectColor(Color newColor)
    {
        effectColor = newColor;
        if (trail != null)
        {
            trail.startColor = newColor;
            trail.colorGradient = CreateGradient(newColor);
        }

        if (particles != null)
        {
            var main = particles.main;
            main.startColor = newColor;
        }
    }

    /// <summary>
    /// Panggil method ini dari luar untuk menghancurkan efek secara halus.
    /// </summary>
    public void BeginDestroy()
    {
        if (trail != null)
        {
            trail.transform.SetParent(null);
            StartCoroutine(FadeAndDestroyTrail(trail.gameObject));
        }

        Destroy(gameObject);
    }

    private IEnumerator FadeAndDestroyTrail(GameObject trailObject)
    {
        yield return new WaitForSeconds(trailLength);

        Destroy(trailObject);
    }
}
