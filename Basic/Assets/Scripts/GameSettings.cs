using System;
using UnityEngine;

namespace MiningClicker
{
    public class GameSettings : MonoBehaviour
    {
        private const string VolumeKey = "MiningClicker_MasterVolume";
        private const string HitFlashKey = "MiningClicker_HitFlash";

        public static GameSettings Instance { get; private set; }

        [Header("Audio & Feedback")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 0.8f;
        [SerializeField] private bool enableHitFlash = true;

        public float MasterVolume => masterVolume;
        public bool EnableHitFlash => enableHitFlash;

        public event Action OnSettingsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            masterVolume = PlayerPrefs.GetFloat(VolumeKey, masterVolume);
            enableHitFlash = PlayerPrefs.GetInt(HitFlashKey, enableHitFlash ? 1 : 0) == 1;
            ApplyVolume();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, masterVolume);
            PlayerPrefs.Save();
            ApplyVolume();
            OnSettingsChanged?.Invoke();
        }

        public void SetHitFlash(bool enabled)
        {
            enableHitFlash = enabled;
            PlayerPrefs.SetInt(HitFlashKey, enableHitFlash ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        private void ApplyVolume()
        {
            AudioListener.volume = masterVolume;
        }
    }
}
