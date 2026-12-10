using System;
using UnityEngine;

using VRScavengerHunt.Characters;
namespace VRScavengerHunt
{
    /// <summary>
    /// Contains gameplay-related classes for the VRScavengerHunt namespace.
    /// </summary>
    namespace Gameplay
    {
        /// <summary>
        /// Kills characters that enter the trigger collider.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Gameplay/Death Trigger")]
        [RequireComponent(typeof(Collider))]
        [DisallowMultipleComponent]
        public class DeathTrigger : MonoBehaviour
        {
            [Tooltip("Indicates if the death trigger can damage the player.")]
            [SerializeField] private bool canDamagePlayer = true;
            [Tooltip("Indicates if the death trigger can damage NPCs.")]
            [SerializeField] private bool canDamageNPC = true;
            [Tooltip("Override the CanDie property of characters when killing them to force death even if they normally cannot die.")]
            [SerializeField] private bool overrideCanDie = false;
            [Tooltip("Reference to the game session managing the player's state.")]
            [SerializeField] private protected GameSession gameSession = GameSession.Instance;
            private Collider triggerCollider; // The collider component attached to this death trigger

            private void Awake()
            {
                triggerCollider = GetComponent<Collider>();
                if (triggerCollider == null)
                {
                    Debug.LogError("DeathTrigger requires a Collider component.", this);
                }
                if (gameSession == null)
                {
                    Debug.LogError("GameSession instance is not available in DeathTrigger.", this);
                    Destroy(this);
                    Debug.LogError("Destroying DeathTrigger due to missing GameSession instance.", this);
                    return;
                }
            }

            private void Start()
            {
                if (triggerCollider == null)
                {
                    Debug.LogError("DeathTrigger requires a Collider component.", this);
                    Destroy(this);
                    Debug.LogError("Destroying DeathTrigger due to missing Collider component.", this);
                    return;
                }
                if (gameSession == null)
                {
                    Debug.LogError("GameSession instance is not available in DeathTrigger.", this);
                    Destroy(this);
                    Debug.LogError("Destroying DeathTrigger due to missing GameSession instance.", this);
                    return;
                }
            }

            private void OnTriggerEnter(Collider other)
            {
                TryKill(other);
            }

            private void TryKill(Collider other)
            {
                var player = other.GetComponent<Player>();
                var npc = other.GetComponent<NonPlayerCharacter>();

                if (player != null)
                {
                    if (canDamagePlayer && player.PlayerHealth.CanDie)
                    {
                        player.PlayerHealth.Kill();
                    }
                    else if (canDamagePlayer == false)
                    {
                        Debug.Log("Cannot kill Player because canDamagePlayer is false.", this);
                    }
                    else if (canDamagePlayer && overrideCanDie == true)
                    {
                        player.PlayerHealth.Kill(true);
                    }
                    else if (canDamagePlayer && player.PlayerHealth.CanDie == false && overrideCanDie == true)
                    {
                        player.PlayerHealth.Kill(true);
                    }
                    else if (canDamagePlayer && player.PlayerHealth.CanDie == false && overrideCanDie == false)
                    {
                        Debug.Log("Cannot kill Player because it cannot die and overrideCanDie is false.", this);
                    }
                    else if (canDamagePlayer && player.PlayerHealth.CanDie == false)
                    {
                        Debug.Log("Cannot kill Player because it cannot die.", this);
                    }
                    else
                    {
                        Debug.Log("Cannot kill Player for an unknown reason.", this);
                    }
                }

                if (npc != null)
                {
                    if (canDamageNPC && npc.NPCHealth.CanDie)
                    {
                        npc.NPCHealth.Kill();
                    }
                    else if (canDamageNPC == false)
                    {
                        Debug.Log("Cannot kill NPC because canDamageNPC is false.", this);
                    }
                    else if (canDamageNPC && overrideCanDie == true)
                    {
                        npc.NPCHealth.Kill(true);
                    }
                    else if (canDamageNPC && npc.NPCHealth.CanDie == false)
                    {
                        Debug.Log("Cannot kill NPC because it cannot die.", this);
                    }
                    else if (canDamageNPC && npc.NPCHealth.CanDie == false && overrideCanDie == false)
                    {
                        Debug.Log("Cannot kill NPC because it cannot die and overrideCanDie is false.", this);
                    }
                    else if (canDamageNPC && npc.NPCHealth.CanDie == false && overrideCanDie == true)
                    {
                        npc.NPCHealth.Kill(true);
                    }
                    else
                    {
                        Debug.Log("Cannot kill NPC for an unknown reason.", this);
                    }
                }
            }
        }
    }
}