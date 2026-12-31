using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public sealed class TowerDefensePlayController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private EmbeddedPlacementInput placementInput;
        [SerializeField] private BoardVisualGuide boardVisualGuide;
        [SerializeField] private TowerDefenseJuice juice;
        [SerializeField] private TowerDefenseAnimationEffects animationEffects;
        [SerializeField] private TowerDefenseAbilities abilities;
        [SerializeField] private TowerAbilitySelector abilitySelector;
        [SerializeField] private EnemyOverheadGauge overheadGauge;
        [SerializeField] private Transform[] waypoints;

        [Header("Economy & Base Values")]
        [SerializeField] private int startingGold = 120;
        [SerializeField] private int towerCost = 40;
        [SerializeField] private int startingLives = 10;
        [SerializeField] private int killGoldReward = 15;
        [SerializeField] private int shardsPerKill = 5;
        [SerializeField] private int clearBonusShards = 40;

        [Header("Grid & Placement Values")]
        [SerializeField] private float gridCellSize = 1.0f;
        [SerializeField] private float minDistanceFromPath = 0.85f;
        [SerializeField] private float buildBoundsHalfWidth = 8.0f;
        [SerializeField] private float buildBoundsHalfHeight = 4.5f;

        [Header("Wave & Enemy Values")]
        [SerializeField] private int totalWaves = 3;
        [SerializeField] private int enemiesPerWave = 5;
        [SerializeField] private float spawnInterval = 1.1f;
        [SerializeField] private float enemyBaseHp = 45.0f;
        [SerializeField] private float enemyHpPerWave = 20.0f;
        [SerializeField] private float enemyMoveSpeed = 2.2f;

        [Header("Tower Combat Values")]
        [SerializeField] private float towerRange = 3.2f;
        [SerializeField] private float projectileSpeed = 11.0f;

        private sealed class EnemyData
        {
            public Transform View;
            public Renderer Renderer;
            public int WaypointIndex;
            public float Hp;
            public float MaxHp;
        }

        private sealed class TowerData
        {
            public Transform View;
            public Vector2Int Cell;
            public float Cooldown;
            public TowerAbilityKind Ability;
        }

        private sealed class ProjectileData
        {
            public Transform View;
            public EnemyData Target;
            public int Damage;
            public TowerAbilityKind Ability;
        }

        private readonly List<EnemyData> enemies = new List<EnemyData>();
        private readonly List<TowerData> towers = new List<TowerData>();
        private readonly List<ProjectileData> projectiles = new List<ProjectileData>();
        private readonly HashSet<Vector2Int> occupiedCells = new HashSet<Vector2Int>();

        private int gold;
        private int lives;
        private int currentWave = 1;
        private int spawnedInWave;
        private int kills;
        private float spawnTimer;
        private bool matchEnded;
        private Material unlitTemplate;

        public int Gold => gold;
        public int Lives => lives;
        public int CurrentWave => currentWave;
        public int TotalWaves => totalWaves;
        public int TowerCost => towerCost;
        public int Kills => kills;

        public event Action OnHudChanged;

        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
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
            unlitTemplate = new Material(shader);

            gold = startingGold;
            lives = startingLives;
            spawnTimer = 0.4f;

            if (placementInput != null)
            {
                placementInput.OnLeftClickScreen += HandleLeftClick;
            }

            OnHudChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (placementInput != null)
            {
                placementInput.OnLeftClickScreen -= HandleLeftClick;
            }
        }

        private void Update()
        {
            if (matchEnded)
            {
                return;
            }

            float dt = Time.deltaTime;
            UpdateSpawning(dt);
            UpdateEnemies(dt);
            UpdateTowers(dt);
            UpdateProjectiles(dt);
        }

        private void HandleLeftClick(Vector2 screenPosition)
        {
            if (matchEnded || targetCamera == null || gold < towerCost)
            {
                return;
            }

            Plane groundPlane = new Plane(Vector3.forward, Vector3.zero);
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);
            if (!groundPlane.Raycast(ray, out float enter))
            {
                return;
            }

            Vector3 worldPoint = ray.GetPoint(enter);
            if (Mathf.Abs(worldPoint.x) > buildBoundsHalfWidth || Mathf.Abs(worldPoint.y) > buildBoundsHalfHeight)
            {
                return;
            }

            Vector2Int cell = new Vector2Int(
                Mathf.RoundToInt(worldPoint.x / gridCellSize),
                Mathf.RoundToInt(worldPoint.y / gridCellSize)
            );

            if (occupiedCells.Contains(cell))
            {
                return;
            }

            Vector3 snapped = new Vector3(cell.x * gridCellSize, cell.y * gridCellSize, 0f);
            if (IsTooCloseToPath(snapped))
            {
                return;
            }

            gold -= towerCost;
            occupiedCells.Add(cell);
            if (boardVisualGuide != null)
            {
                boardVisualGuide.MarkCellOccupied(cell);
            }

            GameObject towerObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            towerObj.name = $"Tower_{cell.x}_{cell.y}";
            towerObj.transform.position = snapped;
            towerObj.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            Renderer r = towerObj.GetComponent<Renderer>();
            ApplyUnlitColor(r, new Color(0.18f, 0.62f, 0.95f));

            TowerAbilityKind assignedAbility = abilitySelector != null
                ? abilitySelector.SelectedAbility
                : (TowerAbilityKind)(towers.Count % 3);

            if (abilities != null)
            {
                assignedAbility = abilitySelector != null
                    ? abilities.AssignSpecificTowerAbility(towerObj.transform, r, abilitySelector.SelectedAbility)
                    : abilities.AssignTowerAbility(towerObj.transform, r, towers.Count);
            }

            towers.Add(new TowerData
            {
                View = towerObj.transform,
                Cell = cell,
                Cooldown = 0f,
                Ability = assignedAbility
            });

            if (animationEffects != null)
            {
                animationEffects.RegisterTower(towerObj.transform);
            }
            if (juice != null)
            {
                juice.PlayTowerPlaced(towerObj.transform, snapped);
            }

            OnHudChanged?.Invoke();
        }

        private bool IsTooCloseToPath(Vector3 point)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                Vector3 a = waypoints[i].position;
                Vector3 b = waypoints[i + 1].position;
                Vector3 ab = b - a;
                float sqrLen = ab.sqrMagnitude;
                float t = sqrLen > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / sqrLen) : 0f;
                Vector3 closest = a + ab * t;
                if (Vector3.Distance(point, closest) < minDistanceFromPath)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateSpawning(float dt)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return;
            }

            if (spawnedInWave >= enemiesPerWave)
            {
                if (enemies.Count == 0)
                {
                    if (currentWave >= totalWaves)
                    {
                        FinishMatch(true);
                        return;
                    }

                    currentWave++;
                    spawnedInWave = 0;
                    spawnTimer = 1.0f;
                    OnHudChanged?.Invoke();
                }
                return;
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                spawnTimer = spawnInterval;
                spawnedInWave++;

                GameObject enemyObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                enemyObj.name = $"Enemy_W{currentWave}_{spawnedInWave}";
                enemyObj.transform.position = waypoints[0].position;
                enemyObj.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
                Renderer r = enemyObj.GetComponent<Renderer>();
                ApplyUnlitColor(r, new Color(0.92f, 0.28f, 0.28f));

                float maxHp = enemyBaseHp + (currentWave - 1) * enemyHpPerWave;
                enemies.Add(new EnemyData
                {
                    View = enemyObj.transform,
                    Renderer = r,
                    WaypointIndex = 1,
                    Hp = maxHp,
                    MaxHp = maxHp
                });

                float initialShield = 0f;
                if (abilities != null)
                {
                    abilities.AssignEnemyAbility(enemyObj.transform, r, currentWave, spawnedInWave);
                    initialShield = abilities.GetEnemyShield(enemyObj.transform);
                }

                if (overheadGauge != null)
                {
                    overheadGauge.RegisterEnemy(enemyObj.transform, maxHp, initialShield);
                }

                if (animationEffects != null)
                {
                    animationEffects.RegisterEnemy(enemyObj.transform);
                }
            }
        }

        private void UpdateEnemies(float dt)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                EnemyData enemy = enemies[i];
                float currentSpeed = enemyMoveSpeed;
                bool healed = false;

                if (abilities != null)
                {
                    currentSpeed = abilities.TickEnemyAndGetMoveSpeed(
                        enemy.View,
                        enemyMoveSpeed,
                        dt,
                        heal =>
                        {
                            enemy.Hp = Mathf.Min(enemy.MaxHp, enemy.Hp + heal);
                            healed = true;
                        }
                    );
                }

                if (healed && overheadGauge != null)
                {
                    float shield = abilities != null ? abilities.GetEnemyShield(enemy.View) : 0f;
                    overheadGauge.UpdateGauge(enemy.View, enemy.Hp, enemy.MaxHp, shield);
                }

                Vector3 target = waypoints[enemy.WaypointIndex].position;
                enemy.View.position = Vector3.MoveTowards(enemy.View.position, target, currentSpeed * dt);

                if (Vector3.Distance(enemy.View.position, target) < 0.05f)
                {
                    enemy.WaypointIndex++;
                    if (enemy.WaypointIndex >= waypoints.Length)
                    {
                        Vector3 leakPos = enemy.View.position;
                        if (overheadGauge != null)
                        {
                            overheadGauge.UnregisterEnemy(enemy.View);
                        }
                        if (abilities != null)
                        {
                            abilities.UnregisterEnemy(enemy.View);
                        }
                        Destroy(enemy.View.gameObject);
                        enemies.RemoveAt(i);
                        lives = Mathf.Max(0, lives - 1);

                        if (animationEffects != null)
                        {
                            animationEffects.PlayGoalLeakEffect(leakPos);
                        }
                        if (juice != null)
                        {
                            juice.PlayGoalLeaked(leakPos);
                        }

                        OnHudChanged?.Invoke();

                        if (lives <= 0)
                        {
                            FinishMatch(false);
                            return;
                        }
                    }
                }
            }
        }

        private void UpdateTowers(float dt)
        {
            int damage = GameBootstrap.Instance != null ? GameBootstrap.Instance.GetCurrentTowerDamage() : 20;
            float fireInterval = GameBootstrap.Instance != null ? GameBootstrap.Instance.GetCurrentTowerFireInterval() : 0.75f;

            for (int i = 0; i < towers.Count; i++)
            {
                TowerData tower = towers[i];
                tower.Cooldown -= dt;
                if (tower.Cooldown > 0f)
                {
                    continue;
                }

                EnemyData target = FindNearestEnemy(tower.View.position, towerRange);
                if (target == null)
                {
                    continue;
                }

                tower.Cooldown = fireInterval;
                GameObject projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projObj.name = "Projectile";
                projObj.transform.position = tower.View.position;
                projObj.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
                Renderer r = projObj.GetComponent<Renderer>();
                ApplyUnlitColor(r, new Color(1.0f, 0.88f, 0.22f));

                if (animationEffects != null)
                {
                    animationEffects.AttachProjectileTrail(projObj, tower.Ability);
                    animationEffects.PlayTowerShotEffect(tower.View, tower.View.position, target.View.position, tower.Ability);
                }

                projectiles.Add(new ProjectileData
                {
                    View = projObj.transform,
                    Target = target,
                    Damage = damage,
                    Ability = tower.Ability
                });

                if (juice != null)
                {
                    juice.PlayTowerFired(tower.View, tower.View.position);
                }
            }
        }

        private EnemyData FindNearestEnemy(Vector3 origin, float maxRange)
        {
            EnemyData best = null;
            float bestDist = maxRange;

            for (int i = 0; i < enemies.Count; i++)
            {
                float d = Vector3.Distance(origin, enemies[i].View.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = enemies[i];
                }
            }

            return best;
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileData proj = projectiles[i];
                if (proj.Target == null || proj.Target.View == null)
                {
                    Destroy(proj.View.gameObject);
                    projectiles.RemoveAt(i);
                    continue;
                }

                Vector3 targetPos = proj.Target.View.position;
                proj.View.position = Vector3.MoveTowards(proj.View.position, targetPos, projectileSpeed * dt);

                if (Vector3.Distance(proj.View.position, targetPos) < 0.12f)
                {
                    EnemyData primary = proj.Target;
                    TowerAbilityKind sourceAbility = proj.Ability;
                    float rawDamage = proj.Damage;

                    Destroy(proj.View.gameObject);
                    projectiles.RemoveAt(i);

                    ApplyHitToEnemy(primary, sourceAbility, rawDamage, targetPos);

                    if (abilities != null && sourceAbility == TowerAbilityKind.ChainBolt)
                    {
                        List<Transform> snapshot = new List<Transform>(enemies.Count);
                        for (int e = 0; e < enemies.Count; e++)
                        {
                            snapshot.Add(enemies[e].View);
                        }

                        abilities.ApplyChainDamage(
                            primary.View,
                            targetPos,
                            rawDamage,
                            snapshot,
                            (extraView, extraRaw) =>
                            {
                                EnemyData extra = FindEnemyByView(extraView);
                                if (extra != null)
                                {
                                    Vector3 extraPos = extra.View.position;
                                    if (animationEffects != null)
                                    {
                                        animationEffects.PlayChainArcEffect(targetPos, extraPos);
                                    }
                                    ApplyHitToEnemy(extra, TowerAbilityKind.ChainBolt, extraRaw, extraPos);
                                }
                            }
                        );
                    }
                }
            }
        }

        private EnemyData FindEnemyByView(Transform view)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].View == view)
                {
                    return enemies[i];
                }
            }

            return null;
        }

        private void ApplyHitToEnemy(EnemyData target, TowerAbilityKind sourceAbility, float rawDamage, Vector3 hitPos)
        {
            if (target == null || !enemies.Contains(target))
            {
                return;
            }

            if (animationEffects != null)
            {
                animationEffects.PlayAbilityImpactEffect(hitPos, sourceAbility);
            }

            float finalDamage = abilities != null
                ? abilities.ComputeHpDamage(target.View, sourceAbility, rawDamage)
                : rawDamage;

            target.Hp -= finalDamage;

            if (target.Hp <= 0f)
            {
                if (overheadGauge != null)
                {
                    overheadGauge.UnregisterEnemy(target.View);
                }
                if (abilities != null)
                {
                    abilities.UnregisterEnemy(target.View);
                }
                Destroy(target.View.gameObject);
                enemies.Remove(target);
                kills++;
                gold += killGoldReward;

                if (animationEffects != null)
                {
                    animationEffects.PlayEnemyKillEffect(hitPos);
                }
                if (juice != null)
                {
                    juice.PlayEnemyKilled(hitPos);
                }

                OnHudChanged?.Invoke();
            }
            else
            {
                if (overheadGauge != null)
                {
                    float shield = abilities != null ? abilities.GetEnemyShield(target.View) : 0f;
                    overheadGauge.UpdateGauge(target.View, target.Hp, target.MaxHp, shield);
                }
                if (juice != null)
                {
                    juice.PlayEnemyHit(target.View, target.Renderer, hitPos);
                }
            }
        }

        private void ApplyUnlitColor(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            Material mat = new Material(unlitTemplate);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
            renderer.material = mat;
        }

        public void AbortToResult()
        {
            if (!matchEnded)
            {
                FinishMatch(false);
            }
        }

        private void FinishMatch(bool cleared)
        {
            matchEnded = true;
            int earned = kills * shardsPerKill + (cleared ? clearBonusShards : 0);
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.RecordMatchResult(cleared, currentWave, kills, earned);
                GameBootstrap.Instance.LoadScene(GameSceneId.Result);
            }
        }
    }
}
