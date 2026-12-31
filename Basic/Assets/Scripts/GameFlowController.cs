using System;
using UnityEngine;

namespace MiningClicker
{
    public enum GamePhase
    {
        Title,
        Playing,
        Result,
        Shop
    }

    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private PlayerEconomy economy;
        [SerializeField] private OreSpawner oreSpawner;
        [SerializeField] private GamePhase currentPhase = GamePhase.Title;
        [SerializeField] private float remainingTime;

        public GamePhase CurrentPhase => currentPhase;
        public float RemainingTime => remainingTime;

        public event Action<GamePhase> OnPhaseChanged;

        private void Start()
        {
            SetPhase(GamePhase.Title);
        }

        private void Update()
        {
            if (currentPhase != GamePhase.Playing)
            {
                return;
            }

            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                SetPhase(GamePhase.Result);
            }
        }

        public void StartRound()
        {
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

            SetPhase(GamePhase.Playing);
        }

        public void OpenShop()
        {
            if (oreSpawner != null)
            {
                oreSpawner.SetFieldVisible(false);
            }

            SetPhase(GamePhase.Shop);
        }

        public void ReturnToTitle()
        {
            if (oreSpawner != null)
            {
                oreSpawner.SetFieldVisible(false);
            }

            SetPhase(GamePhase.Title);
        }

        private void SetPhase(GamePhase next)
        {
            currentPhase = next;
            if (next != GamePhase.Playing && oreSpawner != null)
            {
                oreSpawner.SetFieldVisible(false);
            }

            OnPhaseChanged?.Invoke(currentPhase);
        }
    }
}
