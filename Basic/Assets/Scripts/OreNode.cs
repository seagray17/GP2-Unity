using UnityEngine;

namespace MiningClicker
{
    public class OreNode : MonoBehaviour
    {
        [Header("Ore Stats")]
        [SerializeField] private float maxHealth = 25f;
        [SerializeField] private int oreReward = 5;
        [SerializeField] private float currentHealth;

        [Header("Hit Juice")]
        [SerializeField] private float punchScaleAmount = 0.24f;
        [SerializeField] private float punchDecaySpeed = 12f;
        [SerializeField] private float shakeIntensity = 0.09f;
        [SerializeField] private float shakeDuration = 0.1f;

        private MeshRenderer cachedRenderer;
        private Material runtimeMaterial;
        private Color baseColor = new Color(0.35f, 0.72f, 0.92f, 1f);
        private Vector3 anchorLocalPos;
        private float flashTimer;
        private float punchAmount;
        private float shakeTimer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public bool IsBroken => currentHealth <= 0f;
        public int OreReward => oreReward;
        public Color BaseColor => baseColor;

        private void EnsureRuntimeMaterial()
        {
            if (cachedRenderer == null)
            {
                cachedRenderer = GetComponent<MeshRenderer>();
            }

            if (cachedRenderer == null || runtimeMaterial != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader != null)
            {
                runtimeMaterial = new Material(shader);
                cachedRenderer.sharedMaterial = runtimeMaterial;
            }
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
            }
        }

        public void Initialize(float health, int reward, Color color)
        {
            maxHealth = Mathf.Max(1f, health);
            currentHealth = maxHealth;
            oreReward = Mathf.Max(1, reward);
            baseColor = color;
            anchorLocalPos = transform.localPosition;
            flashTimer = 0f;
            punchAmount = 0.22f;
            shakeTimer = 0f;

            EnsureRuntimeMaterial();
            ApplyRendererColor(baseColor);

            transform.localScale = Vector3.one * (1f + punchAmount);
            gameObject.SetActive(true);
        }

        public bool ApplyDamage(float damage, bool showFlash, out int earnedOre)
        {
            earnedOre = 0;
            if (IsBroken || damage <= 0f)
            {
                return false;
            }

            currentHealth -= damage;
            punchAmount = punchScaleAmount;
            shakeTimer = shakeDuration;

            if (showFlash)
            {
                flashTimer = 0.08f;
                ApplyRendererColor(Color.white);
            }

            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                earnedOre = oreReward;
                transform.localPosition = anchorLocalPos;
                gameObject.SetActive(false);
                return true;
            }

            UpdateScaleVisual();
            return false;
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    ApplyRendererColor(baseColor);
                }
            }

            if (punchAmount > 0.001f)
            {
                punchAmount = Mathf.Lerp(punchAmount, 0f, Time.deltaTime * punchDecaySpeed);
                UpdateScaleVisual();
            }

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                if (shakeTimer <= 0f)
                {
                    transform.localPosition = anchorLocalPos;
                }
                else
                {
                    float strength = (shakeTimer / shakeDuration) * shakeIntensity;
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * strength;
                    transform.localPosition = anchorLocalPos + new Vector3(offset.x, offset.y, 0f);
                }
            }
        }

        private void ApplyRendererColor(Color color)
        {
            if (runtimeMaterial == null)
            {
                return;
            }

            runtimeMaterial.color = color;
            if (runtimeMaterial.HasProperty(BaseColorId))
            {
                runtimeMaterial.SetColor(BaseColorId, color);
            }
            if (runtimeMaterial.HasProperty(ColorId))
            {
                runtimeMaterial.SetColor(ColorId, color);
            }
        }

        private void UpdateScaleVisual()
        {
            float healthRatio = Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(currentHealth / maxHealth));
            float squashX = 1f + punchAmount;
            float stretchY = 1f - punchAmount * 0.45f;
            transform.localScale = new Vector3(
                healthRatio * squashX,
                healthRatio * stretchY,
                healthRatio * squashX);
        }
    }
}
