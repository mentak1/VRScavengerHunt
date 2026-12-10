using System;
using System.Collections.Generic;
using UnityEngine;

using VRScavengerHunt.Characters;
namespace VRScavengerHunt
{
    /// <summary>
    /// Contains gameplay-related character scripts.
    /// </summary>
    namespace Gameplay
    {
        /// <summary>
        /// Inflicts damage to characters while they remain inside the trigger collider.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Gameplay/Damage Trigger")]
        [RequireComponent(typeof(Collider))]
        public class DamageTrigger : MonoBehaviour
        {
            [Tooltip("The amount of damage to inflict.")]
            [SerializeField][Min(0f)] private float damageAmount = 10f;  // The amount of damage to inflict
            [Tooltip("The time interval between consecutive damage applications.")]
            [SerializeField] private float damageTimeInterval = 1f; // The time interval between consecutive damage applications
            [Tooltip("Determines if this trigger can damage the player.")]
            [SerializeField] private bool canDamagePlayer = true; // Determines if this trigger can damage the player
            [Tooltip("Determines if this trigger can damage NPCs.")]
            [SerializeField] private bool canDamageNPC = true; // Determines if this trigger can damage NPCs
            [Tooltip("Reference to the game session managing the player's state.")]
            [SerializeField] private protected GameSession gameSession = GameSession.Instance;
            private Collider triggerCollider; // The collider component attached to this damage trigger
            private readonly Dictionary<Component, float> nextDamageTimes = new Dictionary<Component, float>();

            private void Start()
            {
                if (triggerCollider == null)
                {
                    Debug.LogError("DamageTrigger requires a Collider component.", this);
                    Destroy(this);
                    Debug.LogError("Destroying DamageTrigger due to missing Collider component.", this);
                    return;
                }
                if (gameSession == null)
                {
                    Debug.LogError("GameSession instance is not available in DamageTrigger.");
                    Destroy(this);
                    Debug.LogError("Destroying DamageTrigger due to missing GameSession instance.");
                    return;
                }
            }
            private void OnEnable()
            {
                if (gameSession == null)
                {
                    Debug.LogError("GameSession instance is not available in DamageTrigger.", this);
                    Destroy(this);
                    Debug.LogError("Destroying DamageTrigger due to missing GameSession instance.", this);
                    return;
                }
            }
            private void Awake()
            {
                triggerCollider = GetComponent<Collider>();
                if (triggerCollider == null)
                {
                    Debug.LogError("DamageTrigger requires a Collider component.", this);
                }
            }
            private void OnTriggerEnter(Collider other)
            {
                TryDamage(other);
            }

            private void OnTriggerStay(Collider other)
            {
                TryDamage(other);
            }

            private void TryDamage(Collider other)
            {
                var player = other.GetComponent<Player>();
                var npc = other.GetComponent<NonPlayerCharacter>();
                if (player != null)
                {
                    if (canDamagePlayer && gameSession.CurrentLevel.DifficultySettings.CanTakeDamage(gameSession.CurrentDifficulty) && IsDamageDue(player))
                    {
                        float damage = damageAmount;
                        damage *= gameSession.CurrentLevel.DifficultySettings.GetDamageMultiplier(gameSession.CurrentDifficulty);
                        player.PlayerHealth.TakeDamage(damage);
                    }
                }
                if (npc != null)
                {
                    if (canDamageNPC && IsDamageDue(npc))
                    {
                        npc.NPCHealth.TakeDamage(damageAmount);
                    }
                }
            }

            private bool IsDamageDue(Component target)
            {
                if (nextDamageTimes.TryGetValue(target, out float nextDamageTime) && Time.time < nextDamageTime)
                {
                    return false;
                }

                nextDamageTimes[target] = Time.time + Mathf.Max(damageTimeInterval, 0.01f);
                return true;
            }
        }
    }
}