using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

namespace VRScavengerHunt
{
    namespace Controls
    {
        /// <summary>
        /// Handles the interaction for toggling the mini map visibility based on player input.
        /// </summary>
        [DisallowMultipleComponent]
        public class MapInteraction : MonoBehaviour
        {
            [Tooltip("The mini map image GameObject to toggle visibility for.")]
            [SerializeField] private GameObject miniMapImage; // The mini map image GameObject to toggle visibility for
            private bool miniMapButtonWasPressed = false; // Tracks the previous state of the mini map toggle button

            private void Start()
            {
                miniMapButtonWasPressed = false; // Initialize the previous state of the mini map toggle button
                miniMapImage.SetActive(false); // Ensure the mini map is hidden at the start
            }
            private void Update()
            {
                if (miniMapImage == null)
                {
                    return; // Exit early if the mini map image is not assigned
                }

                bool togglePressed;
                InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                bool buttonPressed = leftController.isValid &&
                    leftController.TryGetFeatureValue(CommonUsages.secondaryButton, out bool isPressed) && isPressed;
                togglePressed = buttonPressed && !miniMapButtonWasPressed;
                miniMapButtonWasPressed = buttonPressed;

                if (togglePressed) // Toggle the mini map visibility if the toggle button was pressed
                {
                    miniMapImage.SetActive(!miniMapImage.activeSelf);
                }
            }
        }
    }
}