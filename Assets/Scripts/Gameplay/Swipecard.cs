using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VRScavengerHunt
{
    namespace Gameplay
    {
        [DisallowMultipleComponent]
        [RequireComponent(typeof(Rigidbody))]
        [RequireComponent(typeof(XRGrabInteractable))]
        [AddComponentMenu("VRScavengerHunt/Gameplay/Swipecard")]
        /// <summary>
        /// Represents a swipecard that can be held by the player.
        /// </summary>
        public class Swipecard : MonoBehaviour
        {
            private XRGrabInteractable grabInteractable;
            public bool IsHeld => grabInteractable != null && grabInteractable.isSelected;

            private void Awake()
            {
                grabInteractable = GetComponent<XRGrabInteractable>();
            }
        }
    }
}
