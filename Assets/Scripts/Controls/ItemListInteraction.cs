using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

namespace VRScavengerHunt
{
    namespace Controls
    {
        /// <summary>
        /// Handles the interaction for toggling the item list visibility based on player input.
        /// </summary>
        [DisallowMultipleComponent]
        public class ItemListInteraction : MonoBehaviour
        {
            [Tooltip("The item list text GameObject to toggle visibility for.")]
            [SerializeField] private GameObject itemListText; // The item list text GameObject to toggle visibility for
            private bool itemListButtonWasPressed = false; // Tracks the previous state of the item list toggle button

            private void Start()
            {
                itemListButtonWasPressed = false; // Initialize the previous state of the item list toggle button
            }

            private void Update()
            {
                if (itemListText == null)
                {
                    return; // Exit early if the itemListText is not assigned
                }

                bool togglePressed;
                InputDevice rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                bool buttonPressed = rightController.isValid &&
                    rightController.TryGetFeatureValue(CommonUsages.secondaryButton, out bool isPressed) && isPressed;
                togglePressed = buttonPressed && !itemListButtonWasPressed;
                itemListButtonWasPressed = buttonPressed;

                if (togglePressed) // Toggle the item list text visibility if the toggle button was pressed
                {    
                    itemListText.SetActive(!itemListText.activeSelf);
                }
            }
        }
    }
}
