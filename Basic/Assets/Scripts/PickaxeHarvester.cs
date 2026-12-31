using System.Collections.Generic;
using UnityEngine;

namespace MiningClicker
{
    public class PickaxeHarvester : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private MiningInputReader inputReader;
        [SerializeField] private OreSpawner oreSpawner;
        [SerializeField] private PlayerEconomy economy;
        [SerializeField] private GameSettings settings;
        [SerializeField] private GameFlowController flowController;
        [SerializeField] private Transform rangeIndicator;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnMineClicked += HandleMineClick;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnMineClicked -= HandleMineClick;
            }
        }

        private void Update()
        {
            if (rangeIndicator == null || flowController == null || inputReader == null || economy == null)
            {
                return;
            }

            bool isPlaying = flowController.CurrentPhase == GamePhase.Playing;
            rangeIndicator.gameObject.SetActive(isPlaying);
            if (!isPlaying)
            {
                return;
            }

            Vector3 world = ScreenToFieldPoint(inputReader.PointerScreenPosition);
            rangeIndicator.position = new Vector3(world.x, world.y, -0.35f);
            float diameter = economy.PickaxeRadius * 2f;
            rangeIndicator.localScale = new Vector3(diameter, diameter, 0.02f);
        }

        private void HandleMineClick(Vector2 screenPos)
        {
            if (flowController == null || flowController.CurrentPhase != GamePhase.Playing)
            {
                return;
            }

            if (oreSpawner == null || economy == null)
            {
                return;
            }

            Vector3 hitPoint = ScreenToFieldPoint(screenPos);
            float radius = economy.PickaxeRadius;
            float damage = economy.PickaxeDamage;
            bool flash = settings == null || settings.EnableHitFlash;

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
                    if (node.ApplyDamage(damage, flash, out int earned))
                    {
                        economy.AddOre(earned);
                        oreSpawner.NotifyNodeBroken(node);
                    }
                }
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
