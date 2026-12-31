using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MiningClicker
{
    public class MiningInputReader : MonoBehaviour
    {
        private InputActionMap gameplayMap;
        private InputAction pointerPositionAction;
        private InputAction mineClickAction;

        public Vector2 PointerScreenPosition =>
            pointerPositionAction != null ? pointerPositionAction.ReadValue<Vector2>() : Vector2.zero;

        public event Action<Vector2> OnMineClicked;

        private void Awake()
        {
            gameplayMap = new InputActionMap("MiningGameplay");

            pointerPositionAction = gameplayMap.AddAction(
                name: "PointerPosition",
                type: InputActionType.PassThrough,
                binding: "<Pointer>/position");

            mineClickAction = gameplayMap.AddAction(
                name: "MineClick",
                type: InputActionType.Button,
                binding: "<Mouse>/leftButton");
            mineClickAction.AddBinding("<Touchscreen>/primaryTouch/press");
            mineClickAction.performed += HandleMinePerformed;
        }

        private void OnEnable()
        {
            gameplayMap?.Enable();
        }

        private void OnDisable()
        {
            gameplayMap?.Disable();
        }

        private void OnDestroy()
        {
            if (mineClickAction != null)
            {
                mineClickAction.performed -= HandleMinePerformed;
            }

            gameplayMap?.Dispose();
        }

        private void HandleMinePerformed(InputAction.CallbackContext context)
        {
            OnMineClicked?.Invoke(PointerScreenPosition);
        }
    }
}
