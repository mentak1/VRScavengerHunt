using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace VRScavengerHunt
{
    namespace Controls
    {
        /// <summary>
        /// Handles sprinting interaction for the player, modifying movement speed based on input.
        /// </summary>
        [DisallowMultipleComponent]
        public class SprintInteraction : MonoBehaviour
        {
            [Header("Settings")]
            [Tooltip("The multiplier applied to the player's movement speed when sprinting.")]
            [SerializeField, Min(1f)] private float sprintMultiplier = 2f;

            [Header("References")]
            [Tooltip("Reference to the locomotion object containing the DynamicMoveProvider.")]
            [SerializeField] private GameObject locomotionMove;

            private DynamicMoveProvider moveProvider;
            private bool sprintButtonWasPressed;
            private bool isSprinting;
            private bool sprintAllowed = true;
            private float originalSpeed;

            public float OriginalSpeed => originalSpeed;
            public bool IsSprinting => isSprinting;

            private void Awake()
            {
                if (locomotionMove != null)
                    moveProvider = locomotionMove.GetComponent<DynamicMoveProvider>();

                if (moveProvider == null)
                {
                    Debug.LogWarning("SprintInteraction requires a DynamicMoveProvider on the locomotion object.", this);
                    enabled = false;
                    return;
                }

                originalSpeed = moveProvider.moveSpeed;
            }

            public void ConfigureMovement(float walkSpeed, float runMultiplier)
            {
                if (float.IsNaN(walkSpeed) || float.IsInfinity(walkSpeed) || walkSpeed < 0f ||
                    float.IsNaN(runMultiplier) || float.IsInfinity(runMultiplier) || runMultiplier < 1f)
                {
                    Debug.LogWarning("Walk speed must be non-negative and the run multiplier must be at least 1.", this);
                    return;
                }

                originalSpeed = walkSpeed;
                sprintMultiplier = runMultiplier;
                ApplySpeed();
            }

            public void SetSprintAllowed(bool allowed)
            {
                sprintAllowed = allowed;
                if (!sprintAllowed)
                {
                    isSprinting = false;
                }

                ApplySpeed();
            }

            private void Update()
            {
                InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                bool buttonPressed = leftController.isValid &&
                    leftController.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool isPressed) && isPressed;

                // Toggle only on the button's rising edge, so holding the stick click doesn't toggle every frame.
                if (buttonPressed && !sprintButtonWasPressed && sprintAllowed)
                    isSprinting = !isSprinting;

                sprintButtonWasPressed = buttonPressed;
                ApplySpeed();
            }

            private void OnDisable()
            {
                isSprinting = false;
                sprintButtonWasPressed = false;
                if (moveProvider != null)
                    moveProvider.moveSpeed = originalSpeed;
            }

            private void ApplySpeed()
            {
                if (moveProvider != null)
                {
                    moveProvider.moveSpeed = isSprinting ? originalSpeed * sprintMultiplier : originalSpeed;
                }
            }
        }
    }
}