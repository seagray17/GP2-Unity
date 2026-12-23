using UnityEngine;

public static class MusouVfx2D
{
    private static Sprite cachedCircleSprite;
    private static Material cachedLineMaterial;
    private static FeedbackRunner feedbackRunner;

    public static void SpawnSlashRing(Vector3 center, float maxRadius, Color color, float duration = 0.16f)
    {
        SpawnExpandingRing("VFX_SlashRing", center, maxRadius * 0.35f, maxRadius, 0.22f, color, duration, 36);
    }

    public static void SpawnMusouShockwave(Vector3 center, float maxRadius, Color color, float duration = 0.36f)
    {
        SpawnExpandingRing("VFX_MusouOuter", center, 0.4f, maxRadius, 0.42f, color, duration, 56);
        SpawnExpandingRing("VFX_MusouInner", center, 0.2f, maxRadius * 0.72f, 0.24f, Color.white, duration * 0.75f, 44);
        SpawnRadialBurst(center, 16, maxRadius * 0.9f, color, duration * 0.9f, 0.22f);
    }

    public static void SpawnHitSpark(Vector3 position, Vector2 hitDirection, Color color)
    {
        Vector2 baseDir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : Vector2.right;
        for (int i = 0; i < 5; i++)
        {
            float angleOffset = Random.Range(-42f, 42f);
            Vector2 dir = Rotate(baseDir, angleOffset);
            float speed = Random.Range(3.2f, 6.4f);
            float lifetime = Random.Range(0.11f, 0.19f);
            float scale = Random.Range(0.11f, 0.19f);
            SpawnParticle(position, dir * speed, color, scale, lifetime);
        }
    }

    public static void SpawnDeathBurst(Vector3 position, Color color)
    {
        SpawnExpandingRing("VFX_DeathRing", position, 0.15f, 0.95f, 0.12f, color, 0.2f, 20);
        SpawnRadialBurst(position, 10, 4.8f, color, 0.28f, 0.2f);
    }

    public static void TriggerCameraShake(float intensity, float duration)
    {
        if (intensity <= 0f || duration <= 0f)
        {
            return;
        }

        EnsureFeedbackRunner().AddShake(intensity, duration);
    }

    public static void TriggerHitstop(float duration, float slowTimeScale = 0.04f)
    {
        if (duration <= 0f)
        {
            return;
        }

        EnsureFeedbackRunner().TriggerHitstop(duration, slowTimeScale);
    }

    private static FeedbackRunner EnsureFeedbackRunner()
    {
        if (feedbackRunner != null)
        {
            return feedbackRunner;
        }

        GameObject go = new GameObject("VFX_FeedbackRunner");
        Object.DontDestroyOnLoad(go);
        feedbackRunner = go.AddComponent<FeedbackRunner>();
        return feedbackRunner;
    }

    private static void SpawnExpandingRing(
        string objectName,
        Vector3 center,
        float startRadius,
        float endRadius,
        float startWidth,
        Color color,
        float duration,
        int segments
    )
    {
        GameObject go = new GameObject(objectName);
        go.transform.position = new Vector3(center.x, center.y, 0f);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = segments;
        lr.sortingOrder = 25;
        lr.material = GetLineMaterial();
        lr.startColor = color;
        lr.endColor = color;
        lr.startWidth = startWidth;
        lr.endWidth = startWidth;

        RingRunner runner = go.AddComponent<RingRunner>();
        runner.Init(lr, startRadius, endRadius, startWidth, color, duration, segments);
    }

    private static void SpawnRadialBurst(
        Vector3 center,
        int count,
        float maxSpeed,
        Color color,
        float duration,
        float maxScale
    )
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (360f / count) * i + Random.Range(-10f, 10f);
            Vector2 dir = Rotate(Vector2.right, angle);
            float speed = Random.Range(maxSpeed * 0.45f, maxSpeed);
            float scale = Random.Range(maxScale * 0.55f, maxScale);
            SpawnParticle(center, dir * speed, color, scale, duration);
        }
    }

    private static void SpawnParticle(Vector3 position, Vector2 velocity, Color color, float startScale, float duration)
    {
        GameObject go = new GameObject("VFX_Particle");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.transform.localScale = Vector3.one * startScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetCircleSprite();
        sr.color = color;
        sr.sortingOrder = 26;

        ParticleRunner runner = go.AddComponent<ParticleRunner>();
        runner.Init(sr, velocity, startScale, color, duration);
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private static Material GetLineMaterial()
    {
        if (cachedLineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            cachedLineMaterial = new Material(shader);
        }

        return cachedLineMaterial;
    }

    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null)
        {
            return cachedCircleSprite;
        }

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxDist = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(1f - (dist / maxDist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }

    private sealed class FeedbackRunner : MonoBehaviour
    {
        private Camera trackedCamera;
        private Vector3 appliedOffset;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeIntensity;

        private float hitstopRemaining;
        private bool hitstopActive;
        private float savedTimeScale = 1f;
        private float savedFixedDeltaTime = 0.02f;

        public void AddShake(float intensity, float duration)
        {
            if (shakeRemaining > 0f)
            {
                shakeIntensity = Mathf.Max(shakeIntensity, intensity);
                shakeDuration = Mathf.Max(shakeDuration, duration);
                shakeRemaining = Mathf.Max(shakeRemaining, duration);
            }
            else
            {
                shakeIntensity = intensity;
                shakeDuration = duration;
                shakeRemaining = duration;
            }
        }

        public void TriggerHitstop(float duration, float slowScale)
        {
            if (!hitstopActive)
            {
                savedTimeScale = Time.timeScale;
                savedFixedDeltaTime = Time.fixedDeltaTime;
                hitstopActive = true;
            }

            hitstopRemaining = Mathf.Max(hitstopRemaining, duration);
            float clampedScale = Mathf.Clamp(slowScale, 0f, 1f);
            Time.timeScale = clampedScale;
            Time.fixedDeltaTime = savedFixedDeltaTime * clampedScale;
        }

        private void LateUpdate()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            if (hitstopActive)
            {
                hitstopRemaining -= unscaledDt;
                if (hitstopRemaining <= 0f)
                {
                    RestoreTimeScale();
                }
            }

            Camera mainCam = Camera.main;
            if (trackedCamera != mainCam)
            {
                ClearCameraOffset();
                trackedCamera = mainCam;
            }

            if (trackedCamera == null)
            {
                return;
            }

            trackedCamera.transform.localPosition -= appliedOffset;
            appliedOffset = Vector3.zero;

            if (shakeRemaining > 0f)
            {
                shakeRemaining -= unscaledDt;
                float ratio = shakeDuration > 0.0001f ? Mathf.Clamp01(shakeRemaining / shakeDuration) : 0f;
                Vector2 randomCircle = Random.insideUnitCircle * (shakeIntensity * ratio);
                appliedOffset = new Vector3(randomCircle.x, randomCircle.y, 0f);
                trackedCamera.transform.localPosition += appliedOffset;
            }
        }

        private void ClearCameraOffset()
        {
            if (trackedCamera != null && appliedOffset != Vector3.zero)
            {
                trackedCamera.transform.localPosition -= appliedOffset;
            }

            appliedOffset = Vector3.zero;
        }

        private void RestoreTimeScale()
        {
            if (!hitstopActive)
            {
                return;
            }

            Time.timeScale = savedTimeScale;
            Time.fixedDeltaTime = savedFixedDeltaTime;
            hitstopActive = false;
            hitstopRemaining = 0f;
        }

        private void OnDisable()
        {
            ClearCameraOffset();
            RestoreTimeScale();
        }

        private void OnDestroy()
        {
            ClearCameraOffset();
            RestoreTimeScale();
            if (feedbackRunner == this)
            {
                feedbackRunner = null;
            }
        }
    }

    private sealed class RingRunner : MonoBehaviour
    {
        private LineRenderer lr;
        private float startRadius;
        private float endRadius;
        private float startWidth;
        private Color baseColor;
        private float duration;
        private int segments;
        private float elapsed;

        public void Init(
            LineRenderer lineRenderer,
            float fromRadius,
            float toRadius,
            float width,
            Color color,
            float life,
            int count
        )
        {
            lr = lineRenderer;
            startRadius = fromRadius;
            endRadius = toRadius;
            startWidth = width;
            baseColor = color;
            duration = Mathf.Max(0.01f, life);
            segments = count;
            Apply(0f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Apply(t);

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void Apply(float t)
        {
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float radius = Mathf.Lerp(startRadius, endRadius, eased);
            float alpha = 1f - t;

            Color c = baseColor;
            c.a *= alpha;
            lr.startColor = c;
            lr.endColor = c;

            float width = Mathf.Lerp(startWidth, 0.01f, t);
            lr.startWidth = width;
            lr.endWidth = width;

            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }
    }

    private sealed class ParticleRunner : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Vector2 velocity;
        private float startScale;
        private Color baseColor;
        private float duration;
        private float elapsed;

        public void Init(SpriteRenderer renderer, Vector2 vel, float scale, Color color, float life)
        {
            sr = renderer;
            velocity = vel;
            startScale = scale;
            baseColor = color;
            duration = Mathf.Max(0.01f, life);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= Mathf.Clamp01(1f - 6f * Time.deltaTime);

            float scale = Mathf.Lerp(startScale, 0.01f, t);
            transform.localScale = Vector3.one * scale;

            Color c = baseColor;
            c.a *= (1f - t);
            sr.color = c;

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
