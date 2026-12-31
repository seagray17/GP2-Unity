using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MiningClicker
{
    public class GameSceneController : MonoBehaviour
    {
        [Header("Scene Names")]
        [SerializeField] private string resultSceneName = "ResultScene";

        [Header("Scene References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private MiningInputReader inputReader;
        [SerializeField] private OreSpawner oreSpawner;
        [SerializeField] private PlayerEconomy economy;
        [SerializeField] private GameSettings settings;
        [SerializeField] private MiningJuiceFX juiceFX;
        [SerializeField] private Transform rangeIndicator;

        [Header("HUD TMP UI")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text roundOreText;
        [SerializeField] private TMP_Text totalOreText;

        private float remainingTime;
        private bool isRunning;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            economy = PlayerEconomy.Instance != null
                ? PlayerEconomy.Instance
                : (economy != null ? economy : FindFirstObjectByType<PlayerEconomy>());

            settings = GameSettings.Instance != null
                ? GameSettings.Instance
                : (settings != null ? settings : FindFirstObjectByType<GameSettings>());

            if (juiceFX == null)
            {
                juiceFX = FindFirstObjectByType<MiningJuiceFX>();
                if (juiceFX == null)
                {
                    juiceFX = new GameObject("MiningJuiceFX").AddComponent<MiningJuiceFX>();
                }
            }
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnMineClicked += HandleMineClick;
            }

            if (economy != null)
            {
                economy.OnEconomyChanged += RefreshHud;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnMineClicked -= HandleMineClick;
            }

            if (economy != null)
            {
                economy.OnEconomyChanged -= RefreshHud;
            }
        }

        private void Start()
        {
            if (PlayerEconomy.Instance != null)
            {
                economy = PlayerEconomy.Instance;
            }

            if (economy != null)
            {
                economy.ResetRoundOre();
                remainingTime = economy.MiningDuration;
            }
            else
            {
                remainingTime = 20f;
            }

            if (oreSpawner != null)
            {
                oreSpawner.PrepareField();
                oreSpawner.SetFieldVisible(true);
            }

            isRunning = true;
            RefreshHud();
        }

        private void Update()
        {
            if (!isRunning)
            {
                return;
            }

            remainingTime -= Time.deltaTime;
            if (timerText != null)
            {
                timerText.text = $"남은 시간: {Mathf.Max(0f, remainingTime):0.0}초";
            }

            UpdateRangeIndicator();

            if (remainingTime <= 0f)
            {
                isRunning = false;
                SceneManager.LoadScene(resultSceneName);
            }
        }

        private void UpdateRangeIndicator()
        {
            if (rangeIndicator == null || inputReader == null || economy == null)
            {
                return;
            }

            rangeIndicator.gameObject.SetActive(true);
            Vector3 world = ScreenToFieldPoint(inputReader.PointerScreenPosition);
            rangeIndicator.position = new Vector3(world.x, world.y, -0.35f);
            float diameter = economy.PickaxeRadius * 2f;
            rangeIndicator.localScale = new Vector3(diameter, diameter, 0.02f);
        }

        private void HandleMineClick(Vector2 screenPos)
        {
            if (!isRunning || oreSpawner == null || economy == null)
            {
                return;
            }

            Vector3 hitPoint = ScreenToFieldPoint(screenPos);
            float radius = economy.PickaxeRadius;
            float damage = economy.PickaxeDamage;
            bool flash = settings == null || settings.EnableHitFlash;

            if (juiceFX != null)
            {
                juiceFX.PlaySwingRing(hitPoint, radius);
            }

            IReadOnlyList<OreNode> nodes = oreSpawner.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                OreNode node = nodes[i];
                if (node == null || !node.gameObject.activeInHierarchy || node.IsBroken)
                {
                    continue;
                }

                Vector2 delta = (Vector2)node.transform.position - (Vector2)hitPoint;
                if (delta.magnitude <= radius)
                {
                    Vector3 nodePos = node.transform.position;
                    Color chipColor = node.BaseColor;

                    bool broke = node.ApplyDamage(damage, flash, out int earned);
                    if (juiceFX != null)
                    {
                        juiceFX.PlayHit(nodePos, screenPos, damage, chipColor);
                    }

                    if (broke)
                    {
                        economy.AddOre(earned);
                        oreSpawner.NotifyNodeBroken(node);
                        if (juiceFX != null)
                        {
                            juiceFX.PlayBreak(nodePos, screenPos, earned, chipColor);
                        }
                    }
                }
            }
        }

        private void RefreshHud()
        {
            if (economy == null)
            {
                return;
            }

            if (roundOreText != null)
            {
                roundOreText.text = $"이번 획득: {economy.RoundOre}";
            }

            if (totalOreText != null)
            {
                totalOreText.text = $"보유 자원: {economy.TotalOre}";
            }
        }

        private Vector3 ScreenToFieldPoint(Vector2 screenPos)
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return Vector3.zero;
            }

            float distance = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distance));
            world.z = 0f;
            return world;
        }
    }
}
