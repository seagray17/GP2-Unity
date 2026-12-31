using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public enum TowerAbilityKind
    {
        FrostNova = 0,
        ChainBolt = 1,
        ArmorShred = 2
    }

    public enum EnemyAbilityKind
    {
        HasteDash = 0,
        AegisShield = 1,
        SelfMend = 2
    }

    public sealed class TowerDefenseAbilities : MonoBehaviour
    {
        [Header("Tower Ability Settings")]
        [SerializeField] private float frostSlowMultiplier = 0.50f;
        [SerializeField] private float frostSlowDuration = 2.1f;
        [SerializeField] private float chainSearchRange = 2.6f;
        [SerializeField] private int chainMaxTargets = 2;
        [SerializeField] private float chainDamageRatio = 0.65f;
        [SerializeField] private float shredBonusMultiplier = 1.35f;
        [SerializeField] private float shredDuration = 3.2f;

        [Header("Enemy Ability Settings")]
        [SerializeField] private float dashCooldown = 3.8f;
        [SerializeField] private float dashDuration = 0.75f;
        [SerializeField] private float dashSpeedMultiplier = 2.15f;
        [SerializeField] private float aegisShieldAmount = 32.0f;
        [SerializeField] private float mendInterval = 2.6f;
        [SerializeField] private float mendHealAmount = 14.0f;

        [Header("Visual Colors")]
        [SerializeField] private Color frostTowerColor = new Color(0.22f, 0.78f, 0.98f, 1.0f);
        [SerializeField] private Color chainTowerColor = new Color(0.76f, 0.42f, 1.0f, 1.0f);
        [SerializeField] private Color shredTowerColor = new Color(1.0f, 0.58f, 0.18f, 1.0f);
        [SerializeField] private Color dashEnemyColor = new Color(0.98f, 0.36f, 0.24f, 1.0f);
        [SerializeField] private Color shieldEnemyColor = new Color(0.32f, 0.58f, 0.98f, 1.0f);
        [SerializeField] private Color mendEnemyColor = new Color(0.32f, 0.88f, 0.48f, 1.0f);
        [SerializeField] private Color slowedTintColor = new Color(0.45f, 0.90f, 1.0f, 1.0f);

        private sealed class EnemyState
        {
            public EnemyAbilityKind Kind;
            public Renderer Renderer;
            public Color BaseColor;
            public bool IsSlowTintActive;
            public float SlowRemaining;
            public float ShredRemaining;
            public float ShieldHp;
            public float DashTimer;
            public float DashActiveRemaining;
            public float MendTimer;
        }

        private readonly Dictionary<Transform, TowerAbilityKind> towerAbilities = new Dictionary<Transform, TowerAbilityKind>();
        private readonly Dictionary<Transform, EnemyState> enemyStates = new Dictionary<Transform, EnemyState>();

        public TowerAbilityKind AssignTowerAbility(Transform towerView, Renderer towerRenderer, int towerIndex)
        {
            TowerAbilityKind kind = (TowerAbilityKind)(towerIndex % 3);
            return AssignSpecificTowerAbility(towerView, towerRenderer, kind);
        }

        public TowerAbilityKind AssignSpecificTowerAbility(Transform towerView, Renderer towerRenderer, TowerAbilityKind kind)
        {
            if (towerView != null)
            {
                towerAbilities[towerView] = kind;
            }

            if (towerRenderer != null)
            {
                ApplyUnlitColor(towerRenderer, GetTowerColor(kind));
            }

            return kind;
        }

        public EnemyAbilityKind AssignEnemyAbility(Transform enemyView, Renderer enemyRenderer, int wave, int spawnIndex)
        {
            EnemyAbilityKind kind = (EnemyAbilityKind)((wave + spawnIndex - 1) % 3);
            Color baseColor = GetEnemyColor(kind);

            if (enemyRenderer != null)
            {
                ApplyUnlitColor(enemyRenderer, baseColor);
            }

            if (enemyView != null)
            {
                enemyStates[enemyView] = new EnemyState
                {
                    Kind = kind,
                    Renderer = enemyRenderer,
                    BaseColor = baseColor,
                    IsSlowTintActive = false,
                    ShieldHp = kind == EnemyAbilityKind.AegisShield ? aegisShieldAmount + (wave - 1) * 10f : 0f,
                    DashTimer = dashCooldown * 0.55f,
                    MendTimer = mendInterval
                };
            }

            return kind;
        }

        public float GetEnemyShield(Transform enemyView)
        {
            if (enemyView != null && enemyStates.TryGetValue(enemyView, out EnemyState state))
            {
                return state.ShieldHp;
            }

            return 0f;
        }

        public void UnregisterEnemy(Transform enemyView)
        {
            if (enemyView != null)
            {
                enemyStates.Remove(enemyView);
            }
        }

        public TowerAbilityKind GetTowerAbility(Transform towerView)
        {
            if (towerView != null && towerAbilities.TryGetValue(towerView, out TowerAbilityKind kind))
            {
                return kind;
            }

            return TowerAbilityKind.FrostNova;
        }

        public float TickEnemyAndGetMoveSpeed(Transform enemyView, float baseMoveSpeed, float dt, Action<float> healCallback)
        {
            if (enemyView == null || !enemyStates.TryGetValue(enemyView, out EnemyState state))
            {
                return baseMoveSpeed;
            }

            if (state.SlowRemaining > 0f)
            {
                state.SlowRemaining = Mathf.Max(0f, state.SlowRemaining - dt);
            }

            if (state.ShredRemaining > 0f)
            {
                state.ShredRemaining = Mathf.Max(0f, state.ShredRemaining - dt);
            }

            float speed = baseMoveSpeed;

            if (state.Kind == EnemyAbilityKind.HasteDash)
            {
                if (state.DashActiveRemaining > 0f)
                {
                    state.DashActiveRemaining = Mathf.Max(0f, state.DashActiveRemaining - dt);
                    speed *= dashSpeedMultiplier;
                }
                else
                {
                    state.DashTimer -= dt;
                    if (state.DashTimer <= 0f)
                    {
                        state.DashTimer = dashCooldown;
                        state.DashActiveRemaining = dashDuration;
                    }
                }
            }
            else if (state.Kind == EnemyAbilityKind.SelfMend)
            {
                state.MendTimer -= dt;
                if (state.MendTimer <= 0f)
                {
                    state.MendTimer = mendInterval;
                    healCallback?.Invoke(mendHealAmount);
                }
            }

            if (state.SlowRemaining > 0f)
            {
                speed *= frostSlowMultiplier;
                if (!state.IsSlowTintActive && state.Renderer != null)
                {
                    state.IsSlowTintActive = true;
                    SetMaterialColor(state.Renderer.material, slowedTintColor);
                }
            }
            else if (state.IsSlowTintActive)
            {
                state.IsSlowTintActive = false;
                if (state.Renderer != null)
                {
                    SetMaterialColor(state.Renderer.material, state.BaseColor);
                }
            }

            return speed;
        }

        public float ComputeHpDamage(Transform targetView, TowerAbilityKind sourceAbility, float rawDamage)
        {
            float adjusted = rawDamage;

            if (targetView != null && enemyStates.TryGetValue(targetView, out EnemyState state))
            {
                if (state.ShredRemaining > 0f)
                {
                    adjusted *= shredBonusMultiplier;
                }

                if (sourceAbility == TowerAbilityKind.FrostNova)
                {
                    state.SlowRemaining = frostSlowDuration;
                }
                else if (sourceAbility == TowerAbilityKind.ArmorShred)
                {
                    state.ShredRemaining = shredDuration;
                }

                if (state.ShieldHp > 0f)
                {
                    float absorbed = Mathf.Min(state.ShieldHp, adjusted);
                    state.ShieldHp -= absorbed;
                    adjusted -= absorbed;
                }
            }

            return adjusted;
        }

        public void ApplyChainDamage(
            Transform primaryTarget,
            Vector3 impactPosition,
            float baseDamage,
            IList<Transform> candidateEnemies,
            Action<Transform, float> extraDamageCallback)
        {
            if (candidateEnemies == null || extraDamageCallback == null)
            {
                return;
            }

            int chained = 0;
            float chainDamage = baseDamage * chainDamageRatio;

            for (int i = 0; i < candidateEnemies.Count && chained < chainMaxTargets; i++)
            {
                Transform other = candidateEnemies[i];
                if (other == null || other == primaryTarget)
                {
                    continue;
                }

                if (Vector3.Distance(impactPosition, other.position) <= chainSearchRange)
                {
                    chained++;
                    extraDamageCallback(other, chainDamage);
                }
            }
        }

        private static void ApplyUnlitColor(Renderer renderer, Color color)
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

            Material mat = new Material(shader);
            SetMaterialColor(mat, color);
            renderer.material = mat;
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

        private Color GetTowerColor(TowerAbilityKind kind)
        {
            switch (kind)
            {
                case TowerAbilityKind.FrostNova:
                    return frostTowerColor;
                case TowerAbilityKind.ChainBolt:
                    return chainTowerColor;
                case TowerAbilityKind.ArmorShred:
                    return shredTowerColor;
                default:
                    return frostTowerColor;
            }
        }

        private Color GetEnemyColor(EnemyAbilityKind kind)
        {
            switch (kind)
            {
                case EnemyAbilityKind.HasteDash:
                    return dashEnemyColor;
                case EnemyAbilityKind.AegisShield:
                    return shieldEnemyColor;
                case EnemyAbilityKind.SelfMend:
                    return mendEnemyColor;
                default:
                    return dashEnemyColor;
            }
        }
    }
}
