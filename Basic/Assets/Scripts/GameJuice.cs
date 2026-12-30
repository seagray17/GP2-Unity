using System.Collections;
using UnityEngine;

public class GameJuice : MonoBehaviour
{
    public static GameJuice Instance { get; private set; }

    private Camera targetCam;
    private Vector3 camBasePos;
    private bool hasCamBasePos;
    private float shakeIntensity;
    private float shakeRemaining;
    private float hitstopUntil;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        CacheCamera();
    }

    private void LateUpdate()
    {
        CacheCamera();
        if (targetCam == null) return;

        if (shakeRemaining > 0f)
        {
            shakeRemaining -= Time.unscaledDeltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeIntensity;
            targetCam.transform.position = camBasePos + new Vector3(offset.x, 0f, offset.y);
            if (shakeRemaining <= 0f)
            {
                targetCam.transform.position = camBasePos;
            }
        }
        else if (hasCamBasePos)
        {
            camBasePos = targetCam.transform.position;
        }
    }

    public static GameJuice Ensure()
    {
        if (Instance != null) return Instance;
        GameObject obj = new GameObject("GameJuice");
        return obj.AddComponent<GameJuice>();
    }

    public void Shake(float intensity, float duration)
    {
        CacheCamera();
        shakeIntensity = Mathf.Max(shakeIntensity, intensity);
        shakeRemaining = Mathf.Max(shakeRemaining, duration);
    }

    public void Hitstop(float duration)
    {
        float targetEnd = Time.unscaledTime + duration;
        if (targetEnd > hitstopUntil)
        {
            bool startRoutine = Time.unscaledTime >= hitstopUntil;
            hitstopUntil = targetEnd;
            if (startRoutine)
            {
                StartCoroutine(HitstopRoutine());
            }
        }
    }

    public void FlashRenderer(GameObject target, Color flashColor, float duration = 0.09f)
    {
        if (target == null) return;
        Renderer r = target.GetComponentInChildren<Renderer>();
        if (r != null)
        {
            StartCoroutine(FlashRoutine(r, flashColor, duration));
        }
    }

    public void PunchScale(Transform target, Vector3 punch, float duration = 0.14f)
    {
        if (target == null) return;
        StartCoroutine(PunchRoutine(target, punch, duration));
    }

    public void SpawnBurst(Vector3 pos, Color color, int count = 10, float speed = 5.5f)
    {
        GameObject burstObj = new GameObject("JuiceBurst");
        burstObj.transform.position = pos;

        ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.startLifetime = 0.28f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = color;
        main.gravityModifier = 0.35f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ParticleSystemRenderer psr = burstObj.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s == null) s = Shader.Find("Particles/Standard Unlit");
        if (s != null)
        {
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            psr.sharedMaterial = m;
        }

        ps.Play();
        Destroy(burstObj, 0.6f);
    }

    private void CacheCamera()
    {
        if (targetCam == null)
        {
            targetCam = Camera.main;
            if (targetCam != null)
            {
                camBasePos = targetCam.transform.position;
                hasCamBasePos = true;
            }
        }
    }

    private IEnumerator HitstopRoutine()
    {
        Time.timeScale = 0.05f;
        while (Time.unscaledTime < hitstopUntil)
        {
            yield return null;
        }
        Time.timeScale = 1f;
    }

    private IEnumerator FlashRoutine(Renderer r, Color flashColor, float duration)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", flashColor);
        block.SetColor("_Color", flashColor);
        block.SetColor("_EmissionColor", flashColor * 2.5f);
        r.SetPropertyBlock(block);

        yield return new WaitForSecondsRealtime(duration);

        if (r != null)
        {
            r.SetPropertyBlock(null);
        }
    }

    private IEnumerator PunchRoutine(Transform target, Vector3 punch, float duration)
    {
        Vector3 baseScale = target.localScale;
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float wave = Mathf.Sin(t * Mathf.PI);
            target.localScale = baseScale + Vector3.Scale(baseScale, punch) * wave;
            yield return null;
        }
        if (target != null)
        {
            target.localScale = baseScale;
        }
    }
}
