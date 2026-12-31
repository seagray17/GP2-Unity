using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TowerDefense
{
    public sealed class EmbeddedPlacementInput : MonoBehaviour
    {
        private InputActionMap placementMap;
        private InputAction placeAction;
        private InputAction pointerPositionAction;

        private bool hasPendingClick;
        private Vector2 pendingScreenPosition;

        public event Action<Vector2> OnLeftClickScreen;

        private void Awake()
        {
            placementMap = new InputActionMap("TowerPlacement");

            placeAction = placementMap.AddAction(
                name: "PlaceTower",
                type: InputActionType.Button,
                binding: "<Mouse>/leftButton"
            );

            pointerPositionAction = placementMap.AddAction(
                name: "PointerPosition",
                type: InputActionType.Value,
                binding: "<Pointer>/position"
            );
        }

        private void OnEnable()
        {
            placeAction.performed += HandlePlacePerformed;
            placementMap.Enable();
        }

        private void OnDisable()
        {
            placeAction.performed -= HandlePlacePerformed;
            hasPendingClick = false;
            placementMap.Disable();
        }

        private void OnDestroy()
        {
            placementMap?.Dispose();
        }

        private void HandlePlacePerformed(InputAction.CallbackContext context)
        {
            pendingScreenPosition = pointerPositionAction.ReadValue<Vector2>();
            hasPendingClick = true;
        }

        private void Update()
        {
            if (!hasPendingClick)
            {
                return;
            }

            hasPendingClick = false;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            OnLeftClickScreen?.Invoke(pendingScreenPosition);
        }
    }
}
