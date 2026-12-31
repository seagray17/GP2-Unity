using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TowerDefense
{
    public sealed class TowerAbilitySelector : MonoBehaviour
    {
        [Header("Default Selection")]
        [SerializeField] private TowerAbilityKind selectedAbility = TowerAbilityKind.FrostNova;

        [Header("Optional Bottom Selector Buttons")]
        [SerializeField] private Button frostButton;
        [SerializeField] private Button chainButton;
        [SerializeField] private Button shredButton;
        [SerializeField] private TMP_Text statusLabel;

        [Header("Button Highlight Colors")]
        [SerializeField] private Color frostActiveColor = new Color(0.22f, 0.78f, 0.98f, 1.0f);
        [SerializeField] private Color chainActiveColor = new Color(0.76f, 0.42f, 1.0f, 1.0f);
        [SerializeField] private Color shredActiveColor = new Color(1.0f, 0.58f, 0.18f, 1.0f);
        [SerializeField] private Color inactiveColor = new Color(0.18f, 0.22f, 0.28f, 0.92f);

        private InputActionMap selectorMap;
        private InputAction selectFrostAction;
        private InputAction selectChainAction;
        private InputAction selectShredAction;

        public TowerAbilityKind SelectedAbility => selectedAbility;

        public event Action<TowerAbilityKind> OnSelectionChanged;

        private void Awake()
        {
            selectorMap = new InputActionMap("TowerAbilitySelector");

            selectFrostAction = selectorMap.AddAction(
                name: "SelectFrost",
                type: InputActionType.Button,
                binding: "<Keyboard>/1"
            );
            selectFrostAction.AddBinding("<Keyboard>/numpad1");

            selectChainAction = selectorMap.AddAction(
                name: "SelectChain",
                type: InputActionType.Button,
                binding: "<Keyboard>/2"
            );
            selectChainAction.AddBinding("<Keyboard>/numpad2");

            selectShredAction = selectorMap.AddAction(
                name: "SelectShred",
                type: InputActionType.Button,
                binding: "<Keyboard>/3"
            );
            selectShredAction.AddBinding("<Keyboard>/numpad3");
        }

        private void Start()
        {
            if (frostButton != null)
            {
                frostButton.onClick.AddListener(SelectFrost);
            }
            if (chainButton != null)
            {
                chainButton.onClick.AddListener(SelectChain);
            }
            if (shredButton != null)
            {
                shredButton.onClick.AddListener(SelectShred);
            }

            RefreshVisuals();
        }

        private void OnEnable()
        {
            selectFrostAction.performed += HandleFrostKey;
            selectChainAction.performed += HandleChainKey;
            selectShredAction.performed += HandleShredKey;
            selectorMap.Enable();
        }

        private void OnDisable()
        {
            selectFrostAction.performed -= HandleFrostKey;
            selectChainAction.performed -= HandleChainKey;
            selectShredAction.performed -= HandleShredKey;
            selectorMap.Disable();
        }

        private void OnDestroy()
        {
            if (frostButton != null)
            {
                frostButton.onClick.RemoveListener(SelectFrost);
            }
            if (chainButton != null)
            {
                chainButton.onClick.RemoveListener(SelectChain);
            }
            if (shredButton != null)
            {
                shredButton.onClick.RemoveListener(SelectShred);
            }

            selectorMap?.Dispose();
        }

        public void SelectAbility(TowerAbilityKind ability)
        {
            if (selectedAbility == ability)
            {
                RefreshVisuals();
                return;
            }

            selectedAbility = ability;
            RefreshVisuals();
            OnSelectionChanged?.Invoke(selectedAbility);
        }

        private void SelectFrost() => SelectAbility(TowerAbilityKind.FrostNova);
        private void SelectChain() => SelectAbility(TowerAbilityKind.ChainBolt);
        private void SelectShred() => SelectAbility(TowerAbilityKind.ArmorShred);

        private void HandleFrostKey(InputAction.CallbackContext context) => SelectFrost();
        private void HandleChainKey(InputAction.CallbackContext context) => SelectChain();
        private void HandleShredKey(InputAction.CallbackContext context) => SelectShred();

        private void RefreshVisuals()
        {
            ApplyButtonColor(frostButton, selectedAbility == TowerAbilityKind.FrostNova ? frostActiveColor : inactiveColor);
            ApplyButtonColor(chainButton, selectedAbility == TowerAbilityKind.ChainBolt ? chainActiveColor : inactiveColor);
            ApplyButtonColor(shredButton, selectedAbility == TowerAbilityKind.ArmorShred ? shredActiveColor : inactiveColor);

            if (statusLabel != null)
            {
                statusLabel.text = $"선택된 타워: {GetDisplayName(selectedAbility)} (숫자 1 / 2 / 3)";
            }
        }

        private static void ApplyButtonColor(Button button, Color color)
        {
            if (button == null)
            {
                return;
            }

            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        private static string GetDisplayName(TowerAbilityKind ability)
        {
            switch (ability)
            {
                case TowerAbilityKind.FrostNova:
                    return "[1] 서리 파동 (감속)";
                case TowerAbilityKind.ChainBolt:
                    return "[2] 연쇄 번개 (연쇄 피해)";
                case TowerAbilityKind.ArmorShred:
                    return "[3] 방어 파쇄 (피해 증폭)";
                default:
                    return ability.ToString();
            }
        }
    }
}
