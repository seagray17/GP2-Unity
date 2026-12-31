using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense
{
    public sealed class SceneUIPresenter : MonoBehaviour
    {
        [Header("Scene Role")]
        [SerializeField] private GameSceneId sceneRole = GameSceneId.Title;
        [SerializeField] private TowerDefensePlayController playController;

        [Header("TMP Labels")]
        [SerializeField] private TMP_Text primaryLabel;
        [SerializeField] private TMP_Text secondaryLabel;

        [Header("Buttons")]
        [SerializeField] private Button primaryButton;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private Button tertiaryButton;

        private void Start()
        {
            BindButtons();

            if (playController != null)
            {
                playController.OnHudChanged += RefreshUI;
            }

            RefreshUI();
        }

        private void OnDestroy()
        {
            UnbindButtons();

            if (playController != null)
            {
                playController.OnHudChanged -= RefreshUI;
            }
        }

        private void BindButtons()
        {
            if (primaryButton != null)
            {
                primaryButton.onClick.AddListener(HandlePrimaryButton);
            }
            if (secondaryButton != null)
            {
                secondaryButton.onClick.AddListener(HandleSecondaryButton);
            }
            if (tertiaryButton != null)
            {
                tertiaryButton.onClick.AddListener(HandleTertiaryButton);
            }
        }

        private void UnbindButtons()
        {
            if (primaryButton != null)
            {
                primaryButton.onClick.RemoveListener(HandlePrimaryButton);
            }
            if (secondaryButton != null)
            {
                secondaryButton.onClick.RemoveListener(HandleSecondaryButton);
            }
            if (tertiaryButton != null)
            {
                tertiaryButton.onClick.RemoveListener(HandleTertiaryButton);
            }
        }

        private void HandlePrimaryButton()
        {
            GameBootstrap boot = GameBootstrap.Instance;
            switch (sceneRole)
            {
                case GameSceneId.Title:
                    boot?.LoadScene(GameSceneId.Play);
                    break;
                case GameSceneId.Play:
                    playController?.AbortToResult();
                    break;
                case GameSceneId.Result:
                    boot?.LoadScene(GameSceneId.Play);
                    break;
                case GameSceneId.Upgrade:
                    boot?.TryUpgradeDamage();
                    RefreshUI();
                    break;
            }
        }

        private void HandleSecondaryButton()
        {
            GameBootstrap boot = GameBootstrap.Instance;
            switch (sceneRole)
            {
                case GameSceneId.Title:
                    boot?.LoadScene(GameSceneId.Upgrade);
                    break;
                case GameSceneId.Result:
                    boot?.LoadScene(GameSceneId.Upgrade);
                    break;
                case GameSceneId.Upgrade:
                    boot?.TryUpgradeFireRate();
                    RefreshUI();
                    break;
            }
        }

        private void HandleTertiaryButton()
        {
            GameBootstrap boot = GameBootstrap.Instance;
            if (sceneRole == GameSceneId.Result || sceneRole == GameSceneId.Upgrade)
            {
                boot?.LoadScene(GameSceneId.Title);
            }
        }

        public void RefreshUI()
        {
            GameBootstrap boot = GameBootstrap.Instance;

            switch (sceneRole)
            {
                case GameSceneId.Title:
                    if (primaryLabel != null)
                    {
                        primaryLabel.text = "타워 디펜스";
                    }
                    if (secondaryLabel != null)
                    {
                        int shards = boot != null ? boot.MetaShards : 50;
                        secondaryLabel.text = $"보유 파편: {shards}";
                    }
                    break;

                case GameSceneId.Play:
                    if (playController != null)
                    {
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = $"웨이브 {playController.CurrentWave}/{playController.TotalWaves} | 골드 {playController.Gold} | 생명력 {playController.Lives}";
                        }
                        if (secondaryLabel != null)
                        {
                            secondaryLabel.text = $"좌클릭: 타워 설치 ({playController.TowerCost}골드) | 처치: {playController.Kills}";
                        }
                    }
                    break;

                case GameSceneId.Result:
                    if (boot != null)
                    {
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = boot.LastCleared ? "방어 성공" : "방어 실패";
                        }
                        if (secondaryLabel != null)
                        {
                            secondaryLabel.text = $"도달 웨이브: {boot.LastWave} | 처치: {boot.LastKills} | 획득 파편: +{boot.LastEarnedShards} (보유: {boot.MetaShards})";
                        }
                    }
                    break;

                case GameSceneId.Upgrade:
                    if (boot != null)
                    {
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = $"강화 공방 (보유 파편: {boot.MetaShards})";
                        }
                        if (secondaryLabel != null)
                        {
                            secondaryLabel.text =
                                $"공격력 Lv.{boot.DamageLevel} ({boot.GetCurrentTowerDamage()}) [비용 {boot.GetDamageUpgradeCost()}]  |  " +
                                $"공격 주기 Lv.{boot.FireRateLevel} ({boot.GetCurrentTowerFireInterval():F2}초) [비용 {boot.GetFireRateUpgradeCost()}]";
                        }
                    }
                    break;
            }
        }
    }
}
