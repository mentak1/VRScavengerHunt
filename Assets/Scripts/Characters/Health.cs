#pragma warning disable 0171
#nullable enable annotations
using System;
using UnityEngine;

namespace VRScavengerHunt
{
    /// <summary>
    /// Contains character-related classes for the VRScavengerHunt game.
    /// </summary>
    namespace Characters
    {
        /// <summary>
        /// Represents the health component for a character, managing current and maximum health, damage, healing, and death.
        /// </summary>
        [Serializable] public struct Health : ISerializationCallbackReceiver, IEquatable<Health>
        {
            [Tooltip("Maximum health value.")]
            [SerializeField] [Min(1f)] [Range(1f, float.PositiveInfinity)] private float maxHealth; // maximum health value
            [Tooltip("Health regeneration rate.")]
            [SerializeField] [Min(1f)] private float regenRate; // health regeneration rate
            [Tooltip("Indicates if the character can die.")]
            [SerializeField] private bool canDie; // indicates if the character can die
            [Tooltip("Indicates if the character can take damage.")]
            [SerializeField] private bool canTakeDamage; // indicates if the character can take damage
            [Tooltip("Indicates if the character can regenerate health.")]
            [SerializeField] private bool canRegen; // indicates if the character can regenerate health
            [Tooltip("Indicates if the character is a non-player character (NPC).")]
            [SerializeField] private bool isNPC; // indicates if the character is a non-player character (NPC)
            private float currentHealth; // current health value
            public event Action? HealthChanged; // event triggered when health changes
            public event Action<float>? Damaged; // event triggered when damage is taken
            public event Action? Died; // event triggered when the character dies
            public float MaxHealth => maxHealth; // gets the maximum health value
            public float CurrentHealth => currentHealth; // gets the current health value
            public bool CanRegen => canRegen; // indicates if the character can regenerate health
            public float RegenRate => regenRate; // gets the health regeneration rate
            public bool IsAlive => currentHealth > 0f; // indicates if the character is alive
            public bool IsDead => !IsAlive; // indicates if the character is dead
            public bool CanDie => canDie; // indicates if the character can die
            public bool IsNPC => isNPC; // indicates if the character is a non-player character (NPC)
            public bool IsPlayer => !isNPC; // indicates if the character is a player
            public bool CanTakeDamage => canTakeDamage; // indicates if the character can take damage

            internal void Initialize(float newMaxHealth, float regenerationRate, bool ableToDie, bool ableToRegen, bool ableToTakeDamage, bool isPlayer = false)
            {
                canDie = ableToDie;
                canRegen = ableToRegen;
                regenRate = regenerationRate;
                canTakeDamage = ableToTakeDamage;
                isNPC = !isPlayer;
                maxHealth = newMaxHealth;
                currentHealth = newMaxHealth;
                Debug.Log($"Max health set to {maxHealth}. Current health set to {currentHealth}.");
            }

            /// <summary>
            /// Initializes a new instance of the Health class with the specified parameters.
            /// </summary>
            /// <param name="newMaxHealth">The maximum health value.</param>
            /// <param name="regenerationRate">The health regeneration rate.</param>
            /// <param name="ableToDie">Indicates if the character can die.</param>
            /// <param name="ableToRegen">Indicates if the character can regenerate health.</param>
            /// <param name="ableToTakeDamage">Indicates if the character can take damage.</param>
            /// <param name="isPlayer">Indicates if the character is a player.</param>
            public Health(float maxHealth = 100f, float regenRate = 1f, bool canRegen = true, float currentHealth = 100f, bool canDie = true, bool canTakeDamage = true, bool isNPC = false, Action? healthChanged = null, Action<float>? damaged = null, Action? died = null)
            {
                this.maxHealth = maxHealth;
                this.currentHealth = currentHealth;
                this.canDie = canDie;
                this.canRegen = canRegen;
                this.regenRate = regenRate;
                if (!canRegen)
                {
                    this.regenRate = 0f;
                    this.canRegen = false;
                    Debug.Log("Health regen disabled because canRegen is false.");
                }
                else if (canRegen && regenRate <= 0f)
                {
                    Debug.LogWarning("Health regen rate must be positive if canRegen is true. Setting canRegen to false.");
                    this.canRegen = false;
                }
                else if (canRegen == true)
                {
                    this.regenRate = regenRate;
                    Debug.Log($"Health regen rate set to {regenRate}.");
                }
                else
                {
                    this.canRegen = true;
                    this.regenRate = 1f;
                    Debug.LogWarning("Invalid health regen configuration. Setting canRegen to true and regenRate to 1.");
                }
                this.canTakeDamage = canTakeDamage;
                this.isNPC = isNPC;
                this.HealthChanged = healthChanged;
                this.Damaged = damaged;
                this.Died = died;
            }

            /// <summary>
            /// Resets the character's health to the maximum health value.
            /// </summary>
            public void ResetHealth()
            {
                SetHealth(maxHealth);
            }
            public void TakeDamage(float damage)
            {
                if (!IsPositiveFinite(damage))
                {
                    Debug.LogWarning("Damage must be a positive finite value.");
                    return;
                }

                if (!IsAlive)
                {
                    Debug.LogWarning("Cannot take damage because the character is not alive.");
                    return;
                }

                SetHealth(currentHealth - damage, true);
            }

            /// <summary>
            /// Heals the character by the specified amount.
            /// </summary>
            /// <param name="amount">The amount of health to restore.</param>
            public void Heal(float amount)
            {
                if (!IsPositiveFinite(amount))
                {
                    Debug.LogWarning("Healing must be a positive finite value.");
                    return;
                }

                SetHealth(currentHealth + amount);
            }

            /// <summary>
            /// Instantly kills the character, bypassing normal death conditions if force is true.
            /// </summary>
            /// <summary>
            /// Kills the character, optionally forcing it even if it cannot die.
            /// </summary>
            /// <param name="force">If true, the character will be killed regardless of CanDie.</param>
            public void Kill(bool force = false)
            {
                if (force)
                {
                    currentHealth = 0f;
                    Died?.Invoke();
                }
                else if (CanDie)
                {
                    Die();
                }
                else
                {
                    Debug.LogWarning("Cannot kill because the character cannot die and force was not used.");
                }
            }

            /// <summary>
            /// Sets the maximum health to the specified value.
            /// </summary>
            /// <param name="newMaxHealth">The new maximum health value.</param>
            public void SetMaxHealth(float newMaxHealth)
            {
                if (!IsPositiveFinite(newMaxHealth))
                {
                    Debug.LogWarning("Maximum health must be a positive finite value.");
                    return;
                }

                float previousMaxHealth = maxHealth;
                maxHealth = newMaxHealth;
                if (currentHealth > maxHealth)
                {
                    SetCurrentHealth(maxHealth);
                }
                else if (maxHealth != previousMaxHealth)
                {
                    HealthChanged?.Invoke();
                }
            }

            /// <summary>
            /// Sets the current health to the specified value.
            /// </summary>
            /// <param name="newCurrentHealth">The new current health value.</param>
            internal void SetCurrentHealth(float newCurrentHealth)
            {
                if (float.IsNaN(newCurrentHealth) || float.IsInfinity(newCurrentHealth))
                {
                    Debug.LogWarning("Current health must be a finite value.");
                    return;
                }

                SetHealth(newCurrentHealth);
            }

            /// <summary>
            /// Kills the character, optionally forcing it even if it cannot die.
            /// </summary>
            public void Die()
            {
                SetHealth(0f);
            }
            
            /// <summary>
            /// Sets the current health to the specified value, optionally indicating if it was caused by damage.
            /// </summary>
            private void SetHealth(float value, bool wasDamaged = false)
            {
                float previousHealth = currentHealth;
                float minimumHealth = canDie ? 0f : Mathf.Min(1f, maxHealth);
                currentHealth = Mathf.Clamp(value, minimumHealth, maxHealth);
                if (currentHealth == previousHealth)
                {
                    return;
                }

                if (wasDamaged && previousHealth > currentHealth)
                {
                    Damaged?.Invoke(previousHealth - currentHealth);
                }

                bool died = previousHealth > 0f && currentHealth <= 0f && canDie;
                HealthChanged?.Invoke();
                if (died)
                {
                    Died?.Invoke();
                }
            }

            private static bool IsPositiveFinite(float value)
            {
                return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
            }

            public override string ToString()
            {
                if (this.maxHealth == float.PositiveInfinity || canDie == false)
                {    
                    return "Health: ∞";
                }
                else
                {
                    return $"Health: {this.currentHealth}/{this.maxHealth}";
                }
            }

            public string ToGUIString()
            {
                if (this.maxHealth == float.PositiveInfinity || canDie == false)
                {    
                    return "Health: ∞";
                }
                else
                {
                    return $"Health: {(int)this.currentHealth}/{(int)this.maxHealth}";
                }
            }

            public static implicit operator string(Health health)
            {
                return health.ToString();
            }

            public static implicit operator float(Health health)
            {
                return health.currentHealth;
            }

            public static implicit operator int(Health health)
            {
                return (int)health.currentHealth;
            }

            public static bool operator ==(Health left, Health right)
            {
                if (ReferenceEquals(left, right))
                    return true;
                if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
                    return false;
                return left.currentHealth == right.currentHealth;
            }

            public static bool operator !=(Health left, Health right)
            {
                return !(left == right);
            }

            public bool Equals(Health other) => this == other;

            public override bool Equals(object obj)
            {
                if (obj is Health health)
                {    
                    return this == health;
                }
                return false;
            }

            public override int GetHashCode()
            {
                return currentHealth.GetHashCode() + maxHealth.GetHashCode() + canDie.GetHashCode() + isNPC.GetHashCode() + canRegen.GetHashCode() + regenRate.GetHashCode();
            }

            public static bool operator >(Health left, Health right) => left.currentHealth > right.currentHealth;
            public static bool operator <(Health left, Health right) => left.currentHealth < right.currentHealth;
            public static bool operator >=(Health left, Health right) => left.currentHealth >= right.currentHealth;
            public static bool operator <=(Health left, Health right) => left.currentHealth <= right.currentHealth;
            
            public static bool operator ==(Health left, float right) => left.currentHealth == right;
            public static bool operator !=(Health left, float right) => left.currentHealth != right;
            public static bool operator >(Health left, float right) => left.currentHealth > right;
            public static bool operator <(Health left, float right) => left.currentHealth < right;
            public static bool operator >=(Health left, float right) => left.currentHealth >= right;
            public static bool operator <=(Health left, float right) => left.currentHealth <= right;
            
            public static bool operator ==(float left, Health right) => left == right.currentHealth;
            public static bool operator !=(float left, Health right) => left != right.currentHealth;
            public static bool operator >(float left, Health right) => left > right.currentHealth;
            public static bool operator <(float left, Health right) => left < right.currentHealth;
            public static bool operator >=(float left, Health right) => left >= right.currentHealth;
            public static bool operator <=(float left, Health right) => left <= right.currentHealth;
        
            // Unity Serialization Support
            public void OnBeforeSerialize()
            {
            }
            public void OnAfterDeserialize()
            {
            }
        }
    }
}