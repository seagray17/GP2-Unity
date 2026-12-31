using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public sealed class TowerDefenseJuice : MonoBehaviour
    {
        [Header("Camera Shake")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float killShakeStrength = 0.08f;
        [SerializeField] private float leakShakeStrength = 0.22f;
        [SerializeField] private float placeShakeStrength = 0.04f;
        [SerializeField] private float shakeDecay = 1.8f;

        [Header("Hitstop")]
        [SerializeField] private float killHitstopDuration = 0.025f;
        [SerializeField] private float leakHitstopDuration = 0.045f;

        [Header("Scale Pop & Burst")]
        [SerializeField] private float placePopDuration = 0.22f;
        [SerializeField] private float recoilDuration = 0.12f;
        [SerializeField] private int burstParticleCount = 7;
        [SerializeField] private float burstLifetime = 0.36f;
        [SerializeField] private float burstSpeed = 3.6f;

        [Header("Colors")]
        [SerializeField] private Color placeBurstColor = new Color(0.32f, 0.85f, 1.0f, 1.0f);
        [SerializeField] private Color hitBurstColor = new Color(1.0f, 0.92f, 0.35f, 1.0f);
        [SerializeField] private Color killBurstColor = new Color(1.0f, 0.42f, 0.22f, 1.0f);
        [SerializeField] private Color leakBurstColor = new Color(0.95f, 0.18f, 0.32f, 1.0f);
        [SerializeField] private Color hitFlashColor = Color.white;

        private sealed class ScalePopItem
        {
            public Transform Target;
            public Vector3 BaseScale;
            public Vector3 StartScale;
            public float Elapsed;
            public float Duration;
        }

        private sealed class ColorFlashItem
        {
            public Renderer Renderer;
            public Color OriginalColor;
            public float Remaining;
            public float Duration;
        }

        private sealed class BurstParticle
        {
            public Transform View;
            public Renderer Renderer;
            public Vector3 Velocity;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
            public float StartScale;
        }

        private readonly List<ScalePopItem> scalePops = new List<ScalePopItem>();
        private readonly List<ColorFlashItem> colorFlashes = new List<ColorFlashItem>();
        private readonly List<BurstParticle> burstParticles = new List<BurstParticle>();

        private Vector3 baseCameraPosition;
        private float shakeAmount;
        private float hitstopRemaining;
        private Material sharedParticleMaterial;

        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                baseCameraPosition = targetCamera.transform.position;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            sharedParticleMaterial = new Material(shader);
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (targetCamera != null)
            {
                targetCamera.transform.position = baseCameraPosition;
            }
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;
            UpdateHitstop(unscaledDt);
            UpdateCameraShake(unscaledDt);
            UpdateScalePops(unscaledDt);
            UpdateColorFlashes(unscaledDt);
            UpdateBurstParticles(unscaledDt);
        }

        public void PlayTowerPlaced(Transform towerTransform, Vector3 worldPos)
        {
            if (towerTransform != null)
            {
                AddScalePop(towerTransform, towerTransform.localScale, towerTransform.localScale * 0.25f, placePopDuration);
            }

            AddShake(placeShakeStrength);
            SpawnBurst(worldPos, placeBurstColor, burstParticleCount, 0.16f);
        }

        public void PlayTowerFired(Transform towerTransform, Vector3 muzzlePos)
        {
            if (towerTransform != null)
            {
                Vector3 baseScale = new Vector3(0.75f, 0.75f, 0.75f);
                AddScalePop(towerTransform, baseScale, new Vector3(0.95f, 0.60f, 0.95f), recoilDuration);
            }

            SpawnBurst(muzzlePos, hitBurstColor, 3, 0.10f);
        }

        public void PlayEnemyHit(Transform enemyTransform, Renderer enemyRenderer, Vector3 hitPos)
        {
            if (enemyTransform != null)
            {
                Vector3 baseScale = new Vector3(0.55f, 0.55f, 0.55f);
                AddScalePop(enemyTransform, baseScale, baseScale * 1.32f, 0.11f);
            }

            if (enemyRenderer != null)
            {
                AddColorFlash(enemyRenderer, 0.08f);
            }

            SpawnBurst(hitPos, hitBurstColor, 4, 0.11f);
        }

        public void PlayEnemyKilled(Vector3 worldPos)
        {
            AddShake(killShakeStrength);
            TriggerHitstop(killHitstopDuration);
            SpawnBurst(worldPos, killBurstColor, burstParticleCount + 3, 0.19f);
        }

        public void PlayGoalLeaked(Vector3 worldPos)
        {
            AddShake(leakShakeStrength);
            TriggerHitstop(leakHitstopDuration);
            SpawnBurst(worldPos, leakBurstColor, burstParticleCount + 5, 0.22f);
        }

        private void AddShake(float amount)
        {
            shakeAmount = Mathf.Clamp01(Mathf.Max(shakeAmount, amount));
        }

        private void TriggerHitstop(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }

            hitstopRemaining = Mathf.Max(hitstopRemaining, duration);
            Time.timeScale = 0.05f;
        }

        private void AddScalePop(Transform target, Vector3 baseScale, Vector3 startScale, float duration)
        {
            for (int i = scalePops.Count - 1; i >= 0; i--)
            {
                if (scalePops[i].Target == target)
                {
                    scalePops.RemoveAt(i);
                }
            }

            target.localScale = startScale;
            scalePops.Add(new ScalePopItem
            {
                Target = target,
                BaseScale = baseScale,
                StartScale = startScale,
                Elapsed = 0f,
                Duration = Mathf.Max(0.01f, duration)
            });
        }

        private void AddColorFlash(Renderer targetRenderer, float duration)
        {
            for (int i = 0; i < colorFlashes.Count; i++)
            {
                if (colorFlashes[i].Renderer == targetRenderer)
                {
                    colorFlashes[i].Remaining = duration;
                    colorFlashes[i].Duration = duration;
                    SetMaterialColor(targetRenderer.material, hitFlashColor);
                    return;
                }
            }

            Color original = GetMaterialColor(targetRenderer.material);
            SetMaterialColor(targetRenderer.material, hitFlashColor);
            colorFlashes.Add(new ColorFlashItem
            {
                Renderer = targetRenderer,
                OriginalColor = original,
                Remaining = duration,
                Duration = duration
            });
        }

        private void SpawnBurst(Vector3 origin, Color color, int count, float particleScale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i / Mathf.Max(1, count)) + Random.Range(-0.25f, 0.25f);
                float speed = burstSpeed * Random.Range(0.55f, 1.25f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);

                GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Quad);
                spark.name = "JuiceSpark";
                spark.transform.position = new Vector3(origin.x, origin.y, -0.15f);
                spark.transform.localScale = new Vector3(particleScale, particleScale, 1f);

                Collider col = spark.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer r = spark.GetComponent<Renderer>();
                if (r != null)
                {
                    Material instanceMat = new Material(sharedParticleMaterial);
                    SetMaterialColor(instanceMat, color);
                    r.material = instanceMat;
                }

                burstParticles.Add(new BurstParticle
                {
                    View = spark.transform,
                    Renderer = r,
                    Velocity = velocity,
                    BaseColor = color,
                    Elapsed = 0f,
                    Duration = burstLifetime * Random.Range(0.8f, 1.2f),
                    StartScale = particleScale
                });
            }
        }

        private void UpdateHitstop(float dt)
        {
            if (hitstopRemaining <= 0f)
            {
                return;
            }

            hitstopRemaining -= dt;
            if (hitstopRemaining <= 0f)
            {
                hitstopRemaining = 0f;
                Time.timeScale = 1f;
            }
        }

        private void UpdateCameraShake(float dt)
        {
            if (targetCamera == null)
            {
                return;
            }

            if (shakeAmount > 0.0001f)
            {
                Vector2 offset = Random.insideUnitCircle * shakeAmount;
                targetCamera.transform.position = baseCameraPosition + new Vector3(offset.x, offset.y, 0f);
                shakeAmount = Mathf.Max(0f, shakeAmount - shakeDecay * dt);
            }
            else
            {
                targetCamera.transform.position = baseCameraPosition;
            }
        }

        private void UpdateScalePops(float dt)
        {
            for (int i = scalePops.Count - 1; i >= 0; i--)
            {
                ScalePopItem item = scalePops[i];
                if (item.Target == null)
                {
                    scalePops.RemoveAt(i);
                    continue;
                }

                item.Elapsed += dt;
                float t = Mathf.Clamp01(item.Elapsed / item.Duration);
                float eased = EaseOutBack(t);
                item.Target.localScale = Vector3.LerpUnclamped(item.StartScale, item.BaseScale, eased);

                if (t >= 1f)
                {
                    item.Target.localScale = item.BaseScale;
                    scalePops.RemoveAt(i);
                }
            }
        }

        private void UpdateColorFlashes(float dt)
        {
            for (int i = colorFlashes.Count - 1; i >= 0; i--)
            {
                ColorFlashItem item = colorFlashes[i];
                if (item.Renderer == null)
                {
                    colorFlashes.RemoveAt(i);
                    continue;
                }

                item.Remaining -= dt;
                if (item.Remaining <= 0f)
                {
                    SetMaterialColor(item.Renderer.material, item.OriginalColor);
                    colorFlashes.RemoveAt(i);
                }
            }
        }

        private void UpdateBurstParticles(float dt)
        {
            for (int i = burstParticles.Count - 1; i >= 0; i--)
            {
                BurstParticle p = burstParticles[i];
                if (p.View == null)
                {
                    burstParticles.RemoveAt(i);
                    continue;
                }

                p.Elapsed += dt;
                float t = Mathf.Clamp01(p.Elapsed / p.Duration);
                p.View.position += p.Velocity * dt;
                p.Velocity *= Mathf.Clamp01(1f - 4.5f * dt);

                float scale = Mathf.Lerp(p.StartScale, 0.01f, t);
                p.View.localScale = new Vector3(scale, scale, 1f);

                if (t >= 1f)
                {
                    Destroy(p.View.gameObject);
                    burstParticles.RemoveAt(i);
                }
            }
        }

        private static void SetMaterialColor(Material mat, Color color)
        {
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
        }

        private static Color GetMaterialColor(Material mat)
        {
            if (mat == null)
            {
                return Color.white;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                return mat.GetColor("_BaseColor");
            }
            if (mat.HasProperty("_Color"))
            {
                return mat.GetColor("_Color");
            }
            return Color.white;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
