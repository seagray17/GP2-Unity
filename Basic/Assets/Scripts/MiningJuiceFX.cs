using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiningClicker
{
    public class MiningJuiceFX : MonoBehaviour
    {
        private class PopupEntry
        {
            public Vector2 screenPos;
            public string text;
            public Color color;
            public int fontSize;
            public float elapsed;
            public float duration;
        }

        [Header("Camera Shake")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float hitShakeStrength = 0.08f;
        [SerializeField] private float breakShakeStrength = 0.22f;
        [SerializeField] private float shakeDuration = 0.12f;

        [Header("Break Hitstop")]
        [SerializeField] private float breakHitstopSeconds = 0.025f;

        [Header("Debris Burst")]
        [SerializeField] private int hitDebrisCount = 4;
        [SerializeField] private int breakDebrisCount = 12;
        [SerializeField] private float debrisLifetime = 0.42f;

        [Header("Screen Popup")]
        [SerializeField] private float popupLifetime = 0.75f;
        [SerializeField] private float popupRisePixels = 85f;
        [SerializeField] private int hitPopupFontSize = 28;
        [SerializeField] private int breakPopupFontSize = 38;

        private readonly List<PopupEntry> activePopups = new List<PopupEntry>();

        private Vector3 cameraRestPosition;
        private float cameraShakeTimer;
        private float cameraShakePower;
        private Coroutine hitstopRoutine;
        private Material sharedDebrisMaterial;
        private Canvas popupCanvas;
        private RectTransform popupCanvasRect;
        private TMP_FontAsset sceneTmpFont;
        private GUIStyle fallbackGuiStyle;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                cameraRestPosition = targetCamera.transform.position;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader != null)
            {
                sharedDebrisMaterial = new Material(shader);
            }

            EnsurePopupCanvas();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (sharedDebrisMaterial != null)
            {
                Destroy(sharedDebrisMaterial);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = activePopups.Count - 1; i >= 0; i--)
            {
                activePopups[i].elapsed += dt;
                if (activePopups[i].elapsed >= activePopups[i].duration)
                {
                    activePopups.RemoveAt(i);
                }
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null || cameraShakeTimer <= 0f)
            {
                return;
            }

            cameraShakeTimer -= Time.unscaledDeltaTime;
            if (cameraShakeTimer <= 0f)
            {
                targetCamera.transform.position = cameraRestPosition;
                return;
            }

            float decay = cameraShakeTimer / Mathf.Max(0.001f, shakeDuration);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * (cameraShakePower * decay);
            targetCamera.transform.position = cameraRestPosition + new Vector3(offset.x, offset.y, 0f);
        }

        private void OnGUI()
        {
            if (activePopups.Count == 0)
            {
                return;
            }

            if (fallbackGuiStyle == null)
            {
                fallbackGuiStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Overflow,
                };
            }

            Color prevColor = GUI.color;
            for (int i = 0; i < activePopups.Count; i++)
            {
                PopupEntry p = activePopups[i];
                float t = Mathf.Clamp01(p.elapsed / Mathf.Max(0.001f, p.duration));
                float eased = 1f - (1f - t) * (1f - t);
                float guiX = p.screenPos.x;
                float guiY = (Screen.height - p.screenPos.y) - (popupRisePixels * eased);
                float alpha = 1f - t;

                fallbackGuiStyle.fontSize = p.fontSize;
                Rect rect = new Rect(guiX - 110f, guiY - 30f, 220f, 60f);

                GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), p.text, fallbackGuiStyle);

                GUI.color = new Color(p.color.r, p.color.g, p.color.b, alpha);
                GUI.Label(rect, p.text, fallbackGuiStyle);
            }

            GUI.color = prevColor;
        }

        public void PlaySwingRing(Vector3 worldPos, float radius)
        {
            StartCoroutine(SwingRingRoutine(worldPos, radius));
        }

        public void PlayHit(Vector3 worldPos, float damage, Color chipColor)
        {
            Vector2 screenPos = ResolveScreenPos(worldPos, Vector2.zero);
            PlayHit(worldPos, screenPos, damage, chipColor);
        }

        public void PlayHit(Vector3 worldPos, Vector2 clickScreenPos, float damage, Color chipColor)
        {
            TriggerCameraShake(hitShakeStrength);
            SpawnDebris(worldPos, hitDebrisCount, chipColor, 2.4f, 0.11f);
            Vector2 pos = ResolveScreenPos(worldPos, clickScreenPos) + new Vector2(UnityEngine.Random.Range(-18f, 18f), 18f);
            EnqueuePopup(pos, $"-{damage:0.#}", new Color(1f, 0.38f, 0.28f, 1f), hitPopupFontSize);
        }

        public void PlayBreak(Vector3 worldPos, int earnedOre, Color chipColor)
        {
            Vector2 screenPos = ResolveScreenPos(worldPos, Vector2.zero);
            PlayBreak(worldPos, screenPos, earnedOre, chipColor);
        }

        public void PlayBreak(Vector3 worldPos, Vector2 clickScreenPos, int earnedOre, Color chipColor)
        {
            TriggerCameraShake(breakShakeStrength);
            TriggerHitstop();
            SpawnDebris(worldPos, breakDebrisCount, chipColor, 4.6f, 0.18f);
            Vector2 pos = ResolveScreenPos(worldPos, clickScreenPos) + new Vector2(UnityEngine.Random.Range(-14f, 14f), 46f);
            EnqueuePopup(pos, $"+{earnedOre}", new Color(1f, 0.86f, 0.22f, 1f), breakPopupFontSize);
        }

        private Vector2 ResolveScreenPos(Vector3 worldPos, Vector2 fallbackClickScreenPos)
        {
            if (fallbackClickScreenPos.sqrMagnitude > 1f)
            {
                return fallbackClickScreenPos;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(worldPos);
                if (sp.z > 0f)
                {
                    return new Vector2(sp.x, sp.y);
                }
            }

            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private void EnqueuePopup(Vector2 screenPos, string label, Color color, int fontSize)
        {
            activePopups.Add(new PopupEntry
            {
                screenPos = screenPos,
                text = label,
                color = color,
                fontSize = fontSize,
                elapsed = 0f,
                duration = popupLifetime,
            });

            SpawnTmpOverlayPopup(screenPos, label, color, fontSize);
        }

        private void EnsurePopupCanvas()
        {
            if (popupCanvas != null && popupCanvasRect != null)
            {
                return;
            }

            Canvas existing = null;
            TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font != null)
                {
                    sceneTmpFont = texts[i].font;
                    existing = texts[i].canvas;
                    break;
                }
            }

            if (existing != null)
            {
                popupCanvas = existing;
                popupCanvasRect = existing.GetComponent<RectTransform>();
            }
        }

        private void SpawnTmpOverlayPopup(Vector2 screenPos, string label, Color color, int fontSize)
        {
            EnsurePopupCanvas();
            if (popupCanvasRect == null || sceneTmpFont == null)
            {
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                popupCanvasRect,
                screenPos,
                popupCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : popupCanvas.worldCamera,
                out Vector2 localPos);

            GameObject go = new GameObject("FloatingPopupTMP");
            go.transform.SetParent(popupCanvasRect, false);
            go.transform.SetAsLastSibling();

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = localPos;
            rt.sizeDelta = new Vector2(240f, 70f);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = sceneTmpFont;
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.color = color;

            StartCoroutine(TmpPopupRoutine(go, rt, tmp, localPos, color));
        }

        private IEnumerator TmpPopupRoutine(
            GameObject go,
            RectTransform rt,
            TextMeshProUGUI tmp,
            Vector2 startPos,
            Color baseColor)
        {
            float elapsed = 0f;
            while (elapsed < popupLifetime && go != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popupLifetime);
                float eased = 1f - (1f - t) * (1f - t);
                rt.anchoredPosition = startPos + Vector2.up * (popupRisePixels * eased);
                tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t);
                yield return null;
            }

            if (go != null)
            {
                Destroy(go);
            }
        }

        private void TriggerCameraShake(float strength)
        {
            cameraShakePower = Mathf.Max(cameraShakePower, strength);
            cameraShakeTimer = shakeDuration;
        }

        private void TriggerHitstop()
        {
            if (breakHitstopSeconds <= 0f)
            {
                return;
            }

            if (hitstopRoutine != null)
            {
                StopCoroutine(hitstopRoutine);
            }

            hitstopRoutine = StartCoroutine(HitstopRoutine());
        }

        private IEnumerator HitstopRoutine()
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(breakHitstopSeconds);
            Time.timeScale = 1f;
            hitstopRoutine = null;
        }

        private void SpawnDebris(Vector3 origin, int count, Color color, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chip.name = "OreDebris";
                Collider col = chip.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer rend = chip.GetComponent<Renderer>();
                if (rend != null && sharedDebrisMaterial != null)
                {
                    Material mat = new Material(sharedDebrisMaterial);
                    mat.color = color;
                    if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
                    if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
                    rend.sharedMaterial = mat;
                }

                chip.transform.position = new Vector3(origin.x, origin.y, -0.2f);
                chip.transform.localScale = Vector3.one * UnityEngine.Random.Range(size * 0.65f, size * 1.25f);

                Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
                Vector3 velocity = new Vector3(dir.x, dir.y + 0.45f, 0f) * UnityEngine.Random.Range(speed * 0.6f, speed);
                Vector3 spin = new Vector3(
                    UnityEngine.Random.Range(-360f, 360f),
                    UnityEngine.Random.Range(-360f, 360f),
                    UnityEngine.Random.Range(-360f, 360f));

                StartCoroutine(DebrisRoutine(chip, velocity, spin));
            }
        }

        private IEnumerator DebrisRoutine(GameObject chip, Vector3 velocity, Vector3 spin)
        {
            float elapsed = 0f;
            Vector3 startScale = chip.transform.localScale;

            while (elapsed < debrisLifetime && chip != null)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                velocity.y -= 9.5f * dt;
                chip.transform.position += velocity * dt;
                chip.transform.Rotate(spin * dt);

                float t = Mathf.Clamp01(elapsed / debrisLifetime);
                chip.transform.localScale = startScale * (1f - t);
                yield return null;
            }

            if (chip != null)
            {
                Destroy(chip);
            }
        }

        private IEnumerator SwingRingRoutine(Vector3 worldPos, float radius)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SwingRing";
            Collider col = ring.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Material mat = sharedDebrisMaterial != null ? new Material(sharedDebrisMaterial) : null;
            Renderer rend = ring.GetComponent<Renderer>();
            if (rend != null && mat != null)
            {
                rend.sharedMaterial = mat;
            }

            ring.transform.position = new Vector3(worldPos.x, worldPos.y, -0.32f);
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            float elapsed = 0f;
            const float duration = 0.16f;
            while (elapsed < duration && ring != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float diameter = Mathf.Lerp(radius * 0.5f, radius * 2.15f, t);
                ring.transform.localScale = new Vector3(diameter, diameter, 0.015f);
                if (mat != null)
                {
                    Color c = new Color(1f, 0.9f, 0.45f, Mathf.Lerp(0.5f, 0f, t));
                    mat.color = c;
                    if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
                    if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, c);
                }

                yield return null;
            }

            if (mat != null)
            {
                Destroy(mat);
            }

            if (ring != null)
            {
                Destroy(ring);
            }
        }
    }
}
