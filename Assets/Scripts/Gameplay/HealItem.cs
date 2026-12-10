#pragma warning disable IDE1006
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using System;

using VRScavengerHunt.Characters;
namespace VRScavengerHunt
{
    namespace Gameplay
    {
        /// <summary>
        /// Represents a healing item that can restore the player's health.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Gameplay/Heal Item")]
        [RequireComponent(typeof(XRGrabInteractable))]
        [DisallowMultipleComponent]
        public class HealItem : MonoBehaviour
        {
            [SerializeField] private float healAmount = 50f; // The amount of health to restore
            [SerializeField] private bool singleUse = true; // Indicates if the item can only be used once
            [SerializeField] private float cooldown = 5f;
            [SerializeField] private protected GameSession gameSession = GameSession.Instance;
            public bool SingleUse => singleUse;
            public float HealAmount => healAmount;
            public float Cooldown => cooldown;
            private protected Player player => gameSession.Player;
            private protected Rigidbody body;
            private protected XRGrabInteractable grabInteractable;
            private Collider[] heldColliders;
            private bool[] heldColliderStates;

            private void Start()
            {
                if (gameSession == null)
                {
                    Debug.LogError("GameSession instance is not available in HealItem.", this);
                    Destroy(this);
                    Debug.LogError("Destroying HealItem due to missing GameSession instance.", this);
                    return;
                }

                grabInteractable = GetComponent<XRGrabInteractable>();
                if (grabInteractable == null)
                {
                    Debug.LogError("XRGrabInteractable component is not available in HealItem.", this);
                    Destroy(this);
                    return;
                }

                body = GetComponent<Rigidbody>();
                if (body == null)
                {
                    Debug.LogError("Rigidbody component is not available in HealItem.", this);
                    Destroy(this);
                    return;
                }
            }

            private void OnEnable()
            {
                if (grabInteractable == null)
                {
                    grabInteractable = GetComponent<XRGrabInteractable>();
                    if (grabInteractable == null)
                    {
                        Debug.LogError("XRGrabInteractable component is not available in HealItem.", this);
                        Destroy(this);
                        return;
                    }
                }

                if (grabInteractable != null)
                {
                    grabInteractable.selectEntered.AddListener(OnSelectEntered);
                    grabInteractable.selectExited.AddListener(OnSelectExited);
#if UNITY_6000_0_OR_NEWER
                    grabInteractable.activated.AddListener(OnActivated);
#else
                        grabInteractable.onActivate.AddListener(OnActivated);
#endif
                }
            }

            private void OnDisable()
            {
                RestoreHeldColliders();

                if (grabInteractable != null)
                {
                    grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                    grabInteractable.selectExited.RemoveListener(OnSelectExited);
#if UNITY_6000_0_OR_NEWER
                    grabInteractable.activated.RemoveListener(OnActivated);
#else
                        grabInteractable.onActivate.RemoveListener(OnActivated);
#endif
                }
            }

            private void OnSelectEntered(SelectEnterEventArgs args)
            {
                DisableHeldColliders();
            }

            private void OnSelectExited(SelectExitEventArgs args)
            {
                if (grabInteractable != null && grabInteractable.isSelected)
                {
                    return;
                }

                RestoreHeldColliders();
            }

            private void DisableHeldColliders()
            {
                if (heldColliders != null)
                {
                    return;
                }

                heldColliders = GetComponentsInChildren<Collider>(true);
                heldColliderStates = new bool[heldColliders.Length];
                for (int i = 0; i < heldColliders.Length; i++)
                {
                    heldColliderStates[i] = heldColliders[i].enabled;
                    heldColliders[i].enabled = false;
                }
            }

            private void RestoreHeldColliders()
            {
                if (heldColliders == null)
                {
                    return;
                }

                for (int i = 0; i < heldColliders.Length; i++)
                {
                    if (heldColliders[i] != null)
                    {
                        heldColliders[i].enabled = heldColliderStates[i];
                    }
                }

                heldColliders = null;
                heldColliderStates = null;
            }
            private void OnActivated(ActivateEventArgs args)
            {
                Use();
            }

            public void Use()
            {
                if (player == null)
                {
                    Debug.LogError("Player instance is not available in HealItem.", this);
                    return;
                }

                player.PlayerHealth.Heal(healAmount);

                if (singleUse)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
