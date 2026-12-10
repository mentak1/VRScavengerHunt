using UnityEngine;
using UnityEngine.XR;
using TMPro;

namespace VRScavengerHunt
{
    namespace Controls
    {
        /// <summary>
        /// Handles pausing and resuming the game session based on player input.
        /// Toggles the visibility of the pause text accordingly.
        /// </summary>
        [DisallowMultipleComponent]
        public class PauseInteraction : MonoBehaviour
        {
            [Header("References")]
            [Tooltip("Reference to the current game session.")]
            [SerializeField] private GameSession gameSession = null; // Reference to the current game session
            [Tooltip("The pause text GameObject to toggle visibility for.")]
            [SerializeField] private GameObject pauseText; // The pause text GameObject to toggle visibility for
            private bool pauseButtonWasPressed = false; // Tracks the previous state of the pause toggle button

            private void Start()
            {
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                    if (gameSession == null)
                    {
                        Debug.LogError($"PauseInteraction requires an active GameSession.", this);
                        return;
                    }
                }
                pauseButtonWasPressed = false; // Initialize the previous state of the pause toggle button
                pauseText.SetActive(false); // Ensure the pause text is hidden at the start
            }

            private void Update()
            {
                bool togglePressed;
                InputDevice leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                bool buttonPressed = leftController.isValid &&
                    leftController.TryGetFeatureValue(CommonUsages.primaryButton, out bool isPressed) && isPressed;
                togglePressed = buttonPressed && !pauseButtonWasPressed;
                pauseButtonWasPressed = buttonPressed;

                if (!togglePressed || gameSession == null)
                {    
                    return;
                }

                if (gameSession.State == SessionState.Active)
                {
                    gameSession.PauseLevel();
                    if (pauseText != null)
                    {
                        pauseText.SetActive(true);
                    }
                }
                else if (gameSession.State == SessionState.Paused)
                {
                    gameSession.ResumeLevel();
                    if (pauseText != null)
                    {
                        pauseText.SetActive(false);
                    }
                }
            }
        }
    }
}