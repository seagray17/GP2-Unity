using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public sealed class EnemyOverheadGauge : MonoBehaviour
    {
        [Header("Gauge Layout")]
        [SerializeField] private Vector3 headOffset = new Vector3(0f, 0.50f, -0.25f);
        [SerializeField] private float barWidth = 0.72f;
        [SerializeField] private float hpBarHeight = 0.09f;
        [SerializeField] private float shieldBarHeight = 0.06f;
        [SerializeField] private float shieldGap = 0.02f;
        [SerializeField] private float backgroundPadding = 0.03f;

        [Header("Gauge Colors")]
        [SerializeField] private Color backgroundColor = new Color(0.05f, 0.07f, 0.10f, 0.90f);
        [SerializeField] private Color hpFillColor = new Color(0.24f, 0.88f, 0.42f, 1.0f);
        [SerializeField] private Color lowHpFillColor = new Color(0.96f, 0.28f, 0.24f, 1.0f);
        [SerializeField] private Color shieldFillColor = new Color(0.32f, 0.68f, 1.0f, 1.0f);

        private sealed class GaugeEntry
        {
            public Transform Enemy;
            public Transform Root;
            public Transform HpFill;
            public Material HpMat;
            public Transform ShieldBg;
            public Transform ShieldFill;
            public float MaxHp;
            public float MaxShield;
        }

        private readonly Dictionary<Transform, GaugeEntry> entries = new Dictionary<Transform, GaugeEntry>();
        private readonly List<Transform> staleKeys = new List<Transform>();
        private Material unlitTemplate;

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
            unlitTemplate = new Material(shader);
        }

        private void LateUpdate()
        {
            staleKeys.Clear();

            foreach (KeyValuePair<Transform, GaugeEntry> pair in entries)
            {
                GaugeEntry entry = pair.Value;
                if (entry.Enemy == null || entry.Root == null)
                {
                    if (entry.Root != null)
                    {
                        Destroy(entry.Root.gameObject);
                    }
                    staleKeys.Add(pair.Key);
                    continue;
                }

                entry.Root.position = entry.Enemy.position + headOffset;
            }

            for (int i = 0; i < staleKeys.Count; i++)
            {
                entries.Remove(staleKeys[i]);
            }
        }

        public void RegisterEnemy(Transform enemyView, float maxHp, float initialShield)
        {
            if (enemyView == null)
            {
                return;
            }

            UnregisterEnemy(enemyView);

            GameObject rootObj = new GameObject("EnemyOverheadGauge");
            rootObj.transform.SetParent(transform, false);
            rootObj.transform.position = enemyView.position + headOffset;

            CreateQuad(
                rootObj.transform,
                "HpBackground",
                new Vector3(0f, 0f, 0f),
                new Vector3(barWidth + backgroundPadding, hpBarHeight + backgroundPadding, 1f),
                backgroundColor,
                out _
            );

            Transform hpFill = CreateQuad(
                rootObj.transform,
                "HpFill",
                new Vector3(0f, 0f, -0.01f),
                new Vector3(barWidth, hpBarHeight, 1f),
                hpFillColor,
                out Material hpMat
            );

            float shieldY = (hpBarHeight * 0.5f) + shieldGap + (shieldBarHeight * 0.5f);
            Transform shieldBg = CreateQuad(
                rootObj.transform,
                "ShieldBackground",
                new Vector3(0f, shieldY, 0f),
                new Vector3(barWidth + backgroundPadding, shieldBarHeight + backgroundPadding, 1f),
                backgroundColor,
                out _
            );

            Transform shieldFill = CreateQuad(
                rootObj.transform,
                "ShieldFill",
                new Vector3(0f, shieldY, -0.01f),
                new Vector3(barWidth, shieldBarHeight, 1f),
                shieldFillColor,
                out _
            );

            GaugeEntry entry = new GaugeEntry
            {
                Enemy = enemyView,
                Root = rootObj.transform,
                HpFill = hpFill,
                HpMat = hpMat,
                ShieldBg = shieldBg,
                ShieldFill = shieldFill,
                MaxHp = Mathf.Max(1f, maxHp),
                MaxShield = Mathf.Max(0f, initialShield)
            };

            entries[enemyView] = entry;
            UpdateGauge(enemyView, maxHp, maxHp, initialShield);
        }

        public void UpdateGauge(Transform enemyView, float currentHp, float maxHp, float currentShield)
        {
            if (enemyView == null || !entries.TryGetValue(enemyView, out GaugeEntry entry))
            {
                return;
            }

            entry.MaxHp = Mathf.Max(1f, maxHp);
            float hpRatio = Mathf.Clamp01(currentHp / entry.MaxHp);
            ApplyLeftAlignedBar(entry.HpFill, hpRatio, hpBarHeight, -0.01f);
            SetMaterialColor(entry.HpMat, hpRatio <= 0.35f ? lowHpFillColor : hpFillColor);

            if (currentShield > entry.MaxShield)
            {
                entry.MaxShield = currentShield;
            }

            bool showShield = entry.MaxShield > 0.01f && currentShield > 0.01f;
            entry.ShieldBg.gameObject.SetActive(showShield);
            entry.ShieldFill.gameObject.SetActive(showShield);

            if (showShield)
            {
                float shieldRatio = Mathf.Clamp01(currentShield / entry.MaxShield);
                ApplyLeftAlignedBar(entry.ShieldFill, shieldRatio, shieldBarHeight, -0.01f);
            }
        }

        public void UnregisterEnemy(Transform enemyView)
        {
            if (enemyView == null)
            {
                return;
            }

            if (entries.TryGetValue(enemyView, out GaugeEntry entry))
            {
                if (entry.Root != null)
                {
                    Destroy(entry.Root.gameObject);
                }
                entries.Remove(enemyView);
            }
        }

        private void ApplyLeftAlignedBar(Transform bar, float ratio, float height, float localZ)
        {
            float clamped = Mathf.Clamp01(ratio);
            float width = Mathf.Max(0.0001f, barWidth * clamped);
            float offsetX = -0.5f * (barWidth - width);
            Vector3 pos = bar.localPosition;
            bar.localPosition = new Vector3(offsetX, pos.y, localZ);
            bar.localScale = new Vector3(width, height, 1f);
        }

        private Transform CreateQuad(
            Transform parent,
            string objectName,
            Vector3 localPosition,
            Vector3 localScale,
            Color color,
            out Material mat)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = objectName;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPosition;
            quad.transform.localScale = localScale;

            Collider col = quad.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            mat = new Material(unlitTemplate);
            SetMaterialColor(mat, color);
            Renderer r = quad.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = mat;
            }

            return quad.transform;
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
    }
}
