using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public sealed class TowerDefenseAnimationEffects : MonoBehaviour
    {
        [Header("Idle & Walk Animations")]
        [SerializeField] private float towerIdleSpinSpeed = 28.0f;
        [SerializeField] private float towerIdlePulseSpeed = 2.6f;
        [SerializeField] private float towerIdlePulseAmount = 0.04f;
        [SerializeField] private float enemyBobSpeed = 9.0f;
        [SerializeField] private float enemyBobAmplitude = 0.09f;

        [Header("Shockwave Ring & Tracer Effects")]
        [SerializeField] private float placeRingMaxScale = 1.65f;
        [SerializeField] private float killRingMaxScale = 1.85f;
        [SerializeField] private float leakRingMaxScale = 2.35f;
        [SerializeField] private float ringDuration = 0.34f;
        [SerializeField] private float tracerDuration = 0.09f;
        [SerializeField] private float tracerWidth = 0.08f;

        [Header("Per-Ability Attack FX Colors")]
        [SerializeField] private Color frostColor = new Color(0.24f, 0.86f, 1.0f, 0.95f);
        [SerializeField] private Color chainColor = new Color(0.78f, 0.42f, 1.0f, 0.95f);
        [SerializeField] private Color shredColor = new Color(1.0f, 0.56f, 0.16f, 0.95f);

        [Header("Event Ring Colors")]
        [SerializeField] private Color placeRingColor = new Color(0.28f, 0.85f, 1.0f, 0.9f);
        [SerializeField] private Color killRingColor = new Color(1.0f, 0.52f, 0.20f, 0.95f);
        [SerializeField] private Color leakRingColor = new Color(0.96f, 0.20f, 0.35f, 0.95f);

        private sealed class AnimatedTower
        {
            public Transform View;
            public Vector3 BaseScale;
            public float Phase;
        }

        private sealed class AnimatedEnemy
        {
            public Transform View;
            public float Phase;
        }

        private sealed class ExpandingRing
        {
            public Transform View;
            public Material Mat;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
            public float MaxScale;
        }

        private sealed class ShotTracer
        {
            public Transform View;
            public Material Mat;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
            public float Length;
            public float StartWidth;
        }

        private sealed class CrystalShard
        {
            public Transform View;
            public Material Mat;
            public Color BaseColor;
            public Vector3 Velocity;
            public float Elapsed;
            public float Duration;
            public float StartScale;
            public float SpinSpeed;
        }

        private readonly List<AnimatedTower> towers = new List<AnimatedTower>();
        private readonly List<AnimatedEnemy> enemies = new List<AnimatedEnemy>();
        private readonly List<ExpandingRing> rings = new List<ExpandingRing>();
        private readonly List<ShotTracer> tracers = new List<ShotTracer>();
        private readonly List<CrystalShard> shards = new List<CrystalShard>();

        private Material sharedUnlitMaterial;
        private Mesh ringDiscMesh;

        private void Awake()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            sharedUnlitMaterial = new Material(shader);
            ringDiscMesh = CreateRingMesh(24, 0.72f, 1.0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            UpdateTowerAnimations(dt, time);
            UpdateEnemyAnimations(time);
            UpdateRings(dt);
            UpdateTracers(dt);
            UpdateShards(dt);
        }

        public void RegisterTower(Transform towerView)
        {
            if (towerView == null)
            {
                return;
            }

            towers.Add(new AnimatedTower
            {
                View = towerView,
                BaseScale = towerView.localScale,
                Phase = Random.Range(0f, Mathf.PI * 2f)
            });

            SpawnRing(towerView.position, placeRingColor, placeRingMaxScale, ringDuration);
        }

        public void RegisterEnemy(Transform enemyView)
        {
            if (enemyView == null)
            {
                return;
            }

            enemies.Add(new AnimatedEnemy
            {
                View = enemyView,
                Phase = Random.Range(0f, Mathf.PI * 2f)
            });
        }

        public void AttachProjectileTrail(GameObject projectileObj, TowerAbilityKind ability)
        {
            if (projectileObj == null)
            {
                return;
            }

            Color fxColor = GetAbilityColor(ability);
            Renderer projRenderer = projectileObj.GetComponent<Renderer>();
            if (projRenderer != null)
            {
                Material projMat = new Material(sharedUnlitMaterial);
                SetMaterialColor(projMat, fxColor);
                projRenderer.material = projMat;
            }

            TrailRenderer trail = projectileObj.AddComponent<TrailRenderer>();
            trail.time = ability == TowerAbilityKind.ChainBolt ? 0.18f : 0.13f;
            trail.startWidth = ability == TowerAbilityKind.ArmorShred ? 0.18f : 0.12f;
            trail.endWidth = 0.01f;
            trail.minVertexDistance = 0.04f;
            Material trailMat = new Material(sharedUnlitMaterial);
            SetMaterialColor(trailMat, fxColor);
            trail.material = trailMat;
            trail.startColor = fxColor;
            trail.endColor = new Color(fxColor.r, fxColor.g, fxColor.b, 0f);
        }

        public void PlayTowerShotEffect(Transform towerView, Vector3 startPos, Vector3 targetPos, TowerAbilityKind ability)
        {
            Vector3 delta = targetPos - startPos;
            float length = delta.magnitude;
            if (towerView != null && length > 0.001f)
            {
                float aimAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                towerView.rotation = Quaternion.Euler(0f, 0f, aimAngle);
            }

            if (length <= 0.05f)
            {
                return;
            }

            switch (ability)
            {
                case TowerAbilityKind.FrostNova:
                    SpawnRing(startPos, frostColor, 1.05f, 0.24f);
                    SpawnTracer(startPos, targetPos, frostColor, tracerWidth * 1.15f, tracerDuration * 1.2f);
                    break;
                case TowerAbilityKind.ChainBolt:
                    SpawnZigzagLightning(startPos, targetPos, chainColor, 5, 0.18f, 0.13f);
                    break;
                case TowerAbilityKind.ArmorShred:
                    SpawnTracer(startPos, targetPos, shredColor, tracerWidth * 1.9f, tracerDuration * 1.35f);
                    SpawnRadialShards(startPos, delta.normalized, shredColor, 4, 0.14f, 3.2f, 0.18f);
                    break;
            }
        }

        public void PlayAbilityImpactEffect(Vector3 hitPos, TowerAbilityKind ability)
        {
            switch (ability)
            {
                case TowerAbilityKind.FrostNova:
                    SpawnRing(hitPos, frostColor, 1.35f, 0.28f);
                    SpawnRadialShards(hitPos, Vector3.zero, frostColor, 6, 0.15f, 2.5f, 0.26f);
                    break;
                case TowerAbilityKind.ChainBolt:
                    SpawnRing(hitPos, chainColor, 0.90f, 0.18f);
                    break;
                case TowerAbilityKind.ArmorShred:
                    SpawnCrossSlash(hitPos, shredColor, 0.95f, 0.18f);
                    SpawnRadialShards(hitPos, Vector3.zero, shredColor, 5, 0.13f, 3.8f, 0.22f);
                    break;
            }
        }

        public void PlayChainArcEffect(Vector3 fromPos, Vector3 toPos)
        {
            SpawnZigzagLightning(fromPos, toPos, chainColor, 6, 0.24f, 0.16f);
            SpawnRing(toPos, chainColor, 0.78f, 0.18f);
        }

        public void PlayEnemyKillEffect(Vector3 worldPos)
        {
            SpawnRing(worldPos, killRingColor, killRingMaxScale, ringDuration);
        }

        public void PlayGoalLeakEffect(Vector3 worldPos)
        {
            SpawnRing(worldPos, leakRingColor, leakRingMaxScale, ringDuration);
        }

        private Color GetAbilityColor(TowerAbilityKind ability)
        {
            switch (ability)
            {
                case TowerAbilityKind.FrostNova:
                    return frostColor;
                case TowerAbilityKind.ChainBolt:
                    return chainColor;
                case TowerAbilityKind.ArmorShred:
                    return shredColor;
                default:
                    return frostColor;
            }
        }

        private void UpdateTowerAnimations(float dt, float time)
        {
            for (int i = towers.Count - 1; i >= 0; i--)
            {
                AnimatedTower tower = towers[i];
                if (tower.View == null)
                {
                    towers.RemoveAt(i);
                    continue;
                }

                tower.View.Rotate(0f, 0f, towerIdleSpinSpeed * dt);
                float pulse = 1f + Mathf.Sin(time * towerIdlePulseSpeed + tower.Phase) * towerIdlePulseAmount;
                tower.View.localScale = Vector3.Lerp(tower.View.localScale, tower.BaseScale * pulse, dt * 10f);
            }
        }

        private void UpdateEnemyAnimations(float time)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                AnimatedEnemy enemy = enemies[i];
                if (enemy.View == null)
                {
                    enemies.RemoveAt(i);
                    continue;
                }

                float wave = Mathf.Sin(time * enemyBobSpeed + enemy.Phase);
                float squash = 1f + wave * enemyBobAmplitude;
                float stretch = 1f - wave * enemyBobAmplitude * 0.7f;
                enemy.View.localScale = new Vector3(0.55f * stretch, 0.55f * squash, 0.55f);
            }
        }

        private void SpawnRing(Vector3 worldPos, Color color, float maxScale, float duration)
        {
            GameObject ringObj = new GameObject("ShockwaveRingFX");
            ringObj.transform.position = new Vector3(worldPos.x, worldPos.y, -0.18f);
            ringObj.transform.localScale = new Vector3(0.15f, 0.15f, 1f);

            MeshFilter mf = ringObj.AddComponent<MeshFilter>();
            mf.sharedMesh = ringDiscMesh;

            MeshRenderer mr = ringObj.AddComponent<MeshRenderer>();
            Material mat = new Material(sharedUnlitMaterial);
            SetMaterialColor(mat, color);
            mr.material = mat;

            rings.Add(new ExpandingRing
            {
                View = ringObj.transform,
                Mat = mat,
                BaseColor = color,
                Elapsed = 0f,
                Duration = duration,
                MaxScale = maxScale
            });
        }

        private void SpawnZigzagLightning(Vector3 startPos, Vector3 endPos, Color color, int segments, float jitter, float duration)
        {
            Vector3 diff = endPos - startPos;
            if (diff.magnitude < 0.05f)
            {
                return;
            }

            Vector3 perp = new Vector3(-diff.y, diff.x, 0f).normalized;
            Vector3 prev = startPos;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector3 next = Vector3.Lerp(startPos, endPos, t);
                if (i < segments)
                {
                    next += perp * Random.Range(-jitter, jitter);
                }

                SpawnTracer(prev, next, color, tracerWidth * 0.9f, duration);
                prev = next;
            }
        }

        private void SpawnCrossSlash(Vector3 center, Color color, float slashLength, float duration)
        {
            Vector3 d1 = new Vector3(0.707f, 0.707f, 0f) * (slashLength * 0.5f);
            Vector3 d2 = new Vector3(-0.707f, 0.707f, 0f) * (slashLength * 0.5f);
            SpawnTracer(center - d1, center + d1, color, tracerWidth * 1.4f, duration);
            SpawnTracer(center - d2, center + d2, color, tracerWidth * 1.4f, duration);
        }

        private void SpawnRadialShards(Vector3 origin, Vector3 forwardDir, Color color, int count, float scale, float speed, float duration)
        {
            bool directional = forwardDir.sqrMagnitude > 0.01f;
            float baseAngle = directional ? Mathf.Atan2(forwardDir.y, forwardDir.x) : 0f;

            for (int i = 0; i < count; i++)
            {
                float angle = directional
                    ? baseAngle + Random.Range(-0.55f, 0.55f)
                    : (Mathf.PI * 2f * i / Mathf.Max(1, count));
                Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                GameObject shardObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shardObj.name = "AbilityShardFX";
                shardObj.transform.position = new Vector3(origin.x, origin.y, -0.19f);
                shardObj.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 45f);
                shardObj.transform.localScale = new Vector3(scale, scale, 1f);

                Collider col = shardObj.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer r = shardObj.GetComponent<Renderer>();
                Material mat = new Material(sharedUnlitMaterial);
                SetMaterialColor(mat, color);
                if (r != null)
                {
                    r.material = mat;
                }

                shards.Add(new CrystalShard
                {
                    View = shardObj.transform,
                    Mat = mat,
                    BaseColor = color,
                    Velocity = dir * (speed * Random.Range(0.7f, 1.2f)),
                    Elapsed = 0f,
                    Duration = duration,
                    StartScale = scale,
                    SpinSpeed = Random.Range(-360f, 360f)
                });
            }
        }

        private void SpawnTracer(Vector3 startPos, Vector3 targetPos, Color color, float width, float duration)
        {
            Vector3 delta = targetPos - startPos;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            GameObject tracerObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tracerObj.name = "ShotTracerFX";
            tracerObj.transform.position = new Vector3((startPos.x + targetPos.x) * 0.5f, (startPos.y + targetPos.y) * 0.5f, -0.14f);
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            tracerObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            tracerObj.transform.localScale = new Vector3(length, width, 1f);

            Collider col = tracerObj.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = tracerObj.GetComponent<Renderer>();
            Material mat = new Material(sharedUnlitMaterial);
            SetMaterialColor(mat, color);
            if (renderer != null)
            {
                renderer.material = mat;
            }

            tracers.Add(new ShotTracer
            {
                View = tracerObj.transform,
                Mat = mat,
                BaseColor = color,
                Elapsed = 0f,
                Duration = duration,
                Length = length,
                StartWidth = width
            });
        }

        private void UpdateRings(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                ExpandingRing ring = rings[i];
                if (ring.View == null)
                {
                    rings.RemoveAt(i);
                    continue;
                }

                ring.Elapsed += dt;
                float t = Mathf.Clamp01(ring.Elapsed / ring.Duration);
                float eased = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(0.18f, ring.MaxScale, eased);
                ring.View.localScale = new Vector3(s, s, 1f);
                SetMaterialColor(ring.Mat, new Color(ring.BaseColor.r, ring.BaseColor.g, ring.BaseColor.b, (1f - t) * ring.BaseColor.a));

                if (t >= 1f)
                {
                    Destroy(ring.View.gameObject);
                    rings.RemoveAt(i);
                }
            }
        }

        private void UpdateTracers(float dt)
        {
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                ShotTracer tracer = tracers[i];
                if (tracer.View == null)
                {
                    tracers.RemoveAt(i);
                    continue;
                }

                tracer.Elapsed += dt;
                float t = Mathf.Clamp01(tracer.Elapsed / tracer.Duration);
                float currentWidth = Mathf.Lerp(tracer.StartWidth, 0.005f, t);
                tracer.View.localScale = new Vector3(tracer.Length, currentWidth, 1f);
                SetMaterialColor(tracer.Mat, new Color(tracer.BaseColor.r, tracer.BaseColor.g, tracer.BaseColor.b, 1f - t));

                if (t >= 1f)
                {
                    Destroy(tracer.View.gameObject);
                    tracers.RemoveAt(i);
                }
            }
        }

        private void UpdateShards(float dt)
        {
            for (int i = shards.Count - 1; i >= 0; i--)
            {
                CrystalShard shard = shards[i];
                if (shard.View == null)
                {
                    shards.RemoveAt(i);
                    continue;
                }

                shard.Elapsed += dt;
                float t = Mathf.Clamp01(shard.Elapsed / shard.Duration);
                shard.View.position += shard.Velocity * dt;
                shard.View.Rotate(0f, 0f, shard.SpinSpeed * dt);
                float scale = Mathf.Lerp(shard.StartScale, 0.01f, t);
                shard.View.localScale = new Vector3(scale, scale, 1f);
                SetMaterialColor(shard.Mat, new Color(shard.BaseColor.r, shard.BaseColor.g, shard.BaseColor.b, 1f - t));

                if (t >= 1f)
                {
                    Destroy(shard.View.gameObject);
                    shards.RemoveAt(i);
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

        private static Mesh CreateRingMesh(int segments, float innerRadius, float outerRadius)
        {
            Mesh mesh = new Mesh();
            Vector3[] vertices = new Vector3[segments * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices[i * 2] = new Vector3(cos * innerRadius, sin * innerRadius, 0f);
                vertices[i * 2 + 1] = new Vector3(cos * outerRadius, sin * outerRadius, 0f);

                int next = (i + 1) % segments;
                int v0 = i * 2;
                int v1 = v0 + 1;
                int v2 = next * 2;
                int v3 = v2 + 1;

                int tIndex = i * 6;
                triangles[tIndex] = v0;
                triangles[tIndex + 1] = v1;
                triangles[tIndex + 2] = v3;
                triangles[tIndex + 3] = v0;
                triangles[tIndex + 4] = v3;
                triangles[tIndex + 5] = v2;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
