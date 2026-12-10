using UnityEngine;
using UnityEngine.Events;

namespace VRScavengerHunt
{
    namespace Gameplay
    {
        [DisallowMultipleComponent]
        [AddComponentMenu("VRScavengerHunt/Gameplay/Door")]
        /// <summary>
        /// Represents a door that can be unlocked and opened.
        /// </summary>
        public class Door : MonoBehaviour
        {
            [Tooltip("Optional Animator to trigger when the door unlocks.")]
            [SerializeField] private Animator animator;
            [Tooltip("Animator trigger used to open the door.")]
            [SerializeField] private string openTrigger = "Open";
            [Tooltip("Invoked once when the door unlocks.")]
            [SerializeField] private UnityEvent onUnlocked = new UnityEvent();

            public bool IsUnlocked { get; private set; }

            public void Unlock()
            {
                if (IsUnlocked)
                {
                    return;
                }

                IsUnlocked = true;
                if (animator != null)
                {
                    animator.SetTrigger(openTrigger);
                }

                onUnlocked.Invoke();
            }

            public void Hide()
            {
                gameObject.SetActive(false);
            }
        }
    }
}
