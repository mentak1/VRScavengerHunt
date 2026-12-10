using System;
using NUnit.Framework.Internal;
using UnityEngine;

namespace VRScavengerHunt 
{
    /// <summary>
    /// Contains character-related classes for the VRScavengerHunt game.
    /// </summary>
    namespace Characters
    {
        using NPC = NonPlayerCharacter; // Alias for the NonPlayerCharacter class within this namespace
        /// <summary>
        /// Represents a non-player character in the game, managing health, game session interactions, and NPC-specific events.
        /// <remarks>
        /// This class requires several components to function correctly, including Health, Stamina, MeshFilter, MeshRenderer, Rigidbody, and Animator.
        /// </remarks>
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Characters/Non-Player Character")]
        [RequireComponent(typeof(Health))]
        [RequireComponent(typeof(Stamina))]
        [RequireComponent(typeof(MeshFilter))]
        [RequireComponent(typeof(MeshRenderer))]
        [RequireComponent(typeof(MeshCollider))]
        [RequireComponent(typeof(Rigidbody))]
        [RequireComponent(typeof(Animator))]
        [DisallowMultipleComponent]
        public class NonPlayerCharacter : MonoBehaviour
        {
            [Header("References")]
            [Tooltip("Reference to the game session in the scene.")]
            [SerializeField] private GameSession gameSession = null;
            private Health health; // The npc's health component
            private Stamina stamina; // The npc's stamina component
            private MeshFilter meshFilter; // The npc's mesh filter component
            private MeshRenderer meshRenderer; // The npc's mesh renderer component
            private MeshCollider meshCollider; // The npc's mesh collider component
            private Rigidbody rigidbody; // The npc's rigidbody component
            private Animator animator; // The npc's animator component
            public Health NPCHealth => health; 
            public Stamina NPCStamina => stamina;
            internal MeshFilter NPCMeshFilter => meshFilter;
            internal MeshRenderer NPCMeshRenderer => meshRenderer;
            internal MeshCollider NPCMeshCollider => meshCollider;
            internal Rigidbody NPCRigidbody => rigidbody;
            internal Animator NPCAnimator => animator;

            private void Awake()
            {
                meshFilter = GetComponent<MeshFilter>(); // Get the mesh filter component attached to the NPC
                meshRenderer = GetComponent<MeshRenderer>(); // Get the mesh renderer component attached to the NPC
                meshCollider = GetComponent<MeshCollider>(); // Get the mesh collider component attached to the NPC
                rigidbody = GetComponent<Rigidbody>(); // Get the rigidbody component attached to the NPC
                animator = GetComponent<Animator>(); // Get the animator component attached to the NPC
                health = GetComponent<Health>(); // Get the health component attached to the NPC
                stamina = GetComponent<Stamina>(); // Get the stamina component attached to the NPC

                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                }

            }

            private void Start()
            {
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                    if (gameSession == null)
                    {
                        Debug.LogError("NPC health cannot be initialized because no GameSession is available.", this); // Log an error if no GameSession is available
                        return;
                    }
                }

                if (meshCollider == null)
                {
                    meshCollider = GetComponent<MeshCollider>();
                    if (meshCollider == null)
                    {
                        Debug.LogError("NPC mesh collider component is missing.", this);
                        return;
                    }
                }

                if (meshFilter == null)
                {
                    meshFilter = GetComponent<MeshFilter>();
                    if (meshFilter == null)
                    {
                        Debug.LogError("NPC mesh filter component is missing.", this);
                        return;
                    }
                }

                if (meshRenderer == null)
                {
                    meshRenderer = GetComponent<MeshRenderer>();
                    if (meshRenderer == null)
                    {
                        Debug.LogError("NPC mesh renderer component is missing.", this);
                        return;
                    }
                }

                if (rigidbody == null)
                {
                    rigidbody = GetComponent<Rigidbody>();
                    if (rigidbody == null)
                    {
                        Debug.LogError("NPC rigidbody component is missing.", this);
                        return;
                    }
                }

                if (animator == null)
                {
                    animator = GetComponent<Animator>();
                    if (animator == null)
                    {
                        Debug.LogError("NPC animator component is missing.", this);
                        return;
                    }
                }

                if (health == null)
                {
                    health = GetComponent<Health>();
                    if (health == null)
                    {
                        Debug.LogError("NPC health component is missing.", this);
                        return;
                    }
                }

                if (stamina == null)
                {
                    stamina = GetComponent<Stamina>();
                    if (stamina == null)
                    {
                        Debug.LogError("NPC stamina component is missing.", this);
                        return;
                    }
                }
            }

            private void OnEnable()
            {
                health.Died += OnDied;
                health.HealthChanged += OnHealthChanged;
            }

            private void OnDisable()
            {
                health.Died -= OnDied;
                health.HealthChanged -= OnHealthChanged;
            }

            private void OnDied()
            {
                Debug.Log("NPC has died.");
            }

            private void OnHealthChanged()
            {
                Debug.Log($"NPC health changed: {health.CurrentHealth}/{health.MaxHealth}");
            }

            private void OnDamaged()
            {
                Debug.Log($"NPC took damage: {health.CurrentHealth}/{health.MaxHealth}");
            }
        }
    }
}
