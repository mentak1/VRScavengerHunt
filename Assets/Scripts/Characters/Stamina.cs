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
        /// Represents the stamina component for a character, managing current and maximum stamina, regeneration, and depletion.
        /// </summary>
        [Serializable] public struct Stamina : ISerializationCallbackReceiver, IEquatable<Stamina>
        {
            [Tooltip("Maximum stamina value for the character.")]
            [SerializeField] [Min(1f)] [Range(1f, float.PositiveInfinity)] private float maxStamina; // the maximum stamina value for the character
            [Tooltip("Stamina regeneration rate.")]
            [SerializeField] [Min(0f)] private float regenRate; // The rate at which stamina regenerates
            [Tooltip("Stamina depletion rate.")]
            [SerializeField] [Min(0f)] private float depletionRate; // The rate at which stamina depletes
            [Tooltip("Indicates if stamina can be depleted.")]
            [SerializeField] private bool canDeplete; // Indicates if stamina can be depleted
            [Tooltip("Indicates if stamina can regenerate.")]
            [SerializeField] private bool canRegen; // Indicates if stamina can regenerate
            [Tooltip("Indicates if the character is an NPC.")]
            [SerializeField] private bool isNPC; // Indicates if the character is an NPC
            private float currentStamina; // The current stamina value for the character
            public event Action? StaminaChanged; // Invoked whenever the stamina value changes
            public event Action<float>? DepleteStamina; // Invoked whenever stamina is depleted, passing the amount depleted
            public event Action? Exhausted; // Invoked when the character becomes exhausted (stamina reaches 0)
            public event Action? Recovered; // Invoked when the character recovers from exhaustion
            public event Action<float>? RegenStamina; // Invoked whenever stamina regenerates, passing the amount regenerated
            public float MaxStamina => maxStamina;
            public float CurrentStamina => currentStamina;
            public bool CanRegen => canRegen;
            public bool IsExhausted => currentStamina <= 0f;
            public bool IsNotExhausted => !IsExhausted;
            public bool IsNPC => isNPC;
            public bool IsPlayer => !isNPC;
            public bool CanDeplete => canDeplete;
            public float RegenRate => regenRate;
            public float DepletionRate => depletionRate;

            internal void Initialize(float newMaxStamina, bool ableToRegen, bool ableToDeplete, float newRegenRate, float newDepletionRate, bool isPlayer = false)
            {
                if (!IsNonNegativeFinite(newRegenRate) || !IsNonNegativeFinite(newDepletionRate))
                {
                    Debug.LogWarning("Stamina regeneration and depletion rates must be finite and non-negative.");
                    return;
                }

                canRegen = ableToRegen;
                canDeplete = ableToDeplete;
                isNPC = !isPlayer;
                regenRate = newRegenRate;
                depletionRate = newDepletionRate;
                maxStamina = newMaxStamina;
                currentStamina = newMaxStamina;
                Debug.Log($"Max stamina set to {maxStamina}. Current stamina set to {currentStamina}.");
            }

            /// <summary>
            /// Initializes a new instance of the Stamina class with the specified parameters.
            /// </summary>
            /// <param name="maxStamina">The maximum stamina value.</param>
            /// <param name="currentStamina">The current stamina value.</param>
            /// <param name="regenRate">The stamina regeneration rate.</param>
            /// <param name="depletionRate">The stamina depletion rate.</param>
            /// <param name="canRegen">Indicates if the character can regenerate stamina.</param>
            /// <param name="canDeplete">Indicates if the character can deplete stamina.</param>
            /// <param name="isNPC">Indicates if the character is an NPC.</param>
            /// <param name="staminaChanged">Action invoked when stamina changes.</param>
            /// <param name="depleteStamina">Action invoked when stamina is depleted.</param>
            /// <param name="exhausted">Action invoked when the character is exhausted.</param>
            /// <param name="recovered">Action invoked when the character recovers from exhaustion.</param>
            /// <param name="regenStamina">Action invoked when stamina is regenerated.</param>
            public Stamina(float maxStamina = 100f, float currentStamina = 100f, float regenRate = 1f, float depletionRate = 1f, bool canRegen = true, bool canDeplete = true, bool isNPC = false, Action? staminaChanged = null, Action<float>? depleteStamina = null, Action? exhausted = null, Action? recovered = null, Action<float>? regenStamina = null)
            {
                this.canRegen = canRegen;
                this.canDeplete = canDeplete;
                this.maxStamina = maxStamina;
                this.currentStamina = currentStamina;
                this.regenRate = regenRate;
                this.depletionRate = depletionRate;
                this.isNPC = isNPC;
                this.StaminaChanged = staminaChanged;
                this.DepleteStamina = depleteStamina;
                this.Exhausted = exhausted;
                this.Recovered = recovered;
                this.RegenStamina = regenStamina;
            }

            /// <summary>
            /// Sets the maximum stamina to the specified value.
            /// </summary>
            /// <param name="newMaxStamina">The new maximum stamina value.</param>
            public void SetMaxStamina(float newMaxStamina)
            {
                if (!IsPositiveFinite(newMaxStamina))
                {
                    Debug.LogWarning("Maximum stamina must be a positive finite value.");
                    return;
                }

                float previousMaxStamina = maxStamina;
                maxStamina = newMaxStamina;
                if (currentStamina > maxStamina)
                {
                    SetCurrentStamina(maxStamina);
                }
                else if (maxStamina != previousMaxStamina)
                {
                    StaminaChanged?.Invoke();
                }
            }

            /// <summary>
            /// Sets the current stamina to the specified value.
            /// </summary>
            /// <param name="newCurrentStamina">The new current stamina value.</param>
            internal void SetCurrentStamina(float newCurrentStamina)
            {
                if (float.IsNaN(newCurrentStamina) || float.IsInfinity(newCurrentStamina))
                {
                    Debug.LogWarning("Current stamina must be a finite value.");
                    return;
                }

                SetStamina(newCurrentStamina);
            }

            /// <summary>
            /// Sets the current stamina to the specified value.
            /// </summary>
            /// <param name="value">The new stamina value.</param>
            public void SetStamina(float value)
            {
                float previousStamina = currentStamina;
                currentStamina = Mathf.Clamp(value, 0f, maxStamina);
                if (currentStamina != previousStamina)
                {
                    StaminaChanged?.Invoke();
                    if (previousStamina > 0f && currentStamina <= 0f)
                    {
                        Exhausted?.Invoke();
                    }
                    else if (previousStamina <= 0f && currentStamina > 0f)
                    {
                        Recovered?.Invoke();
                    }
                }
            }


            /// <summary>
            /// Depletes the character's stamina by the specified amount.
            /// </summary>
            /// <param name="amount">The amount of stamina to deplete.</param>      
            public void Deplete(float amount)
            {
                if (!canDeplete || !IsPositiveFinite(amount))
                {
                    return;
                }

                float previousStamina = currentStamina;
                SetStamina(currentStamina - amount);
                float depletedAmount = previousStamina - currentStamina;
                if (depletedAmount > 0f)
                {
                    DepleteStamina?.Invoke(depletedAmount);
                }
            }

            /// <summary>
            /// Regenerates the character's stamina by the specified amount.
            /// </summary>
            /// <param name="amount">The amount of stamina to regenerate.</param>
            public void RegenerateStamina(float amount)
            {
                if (canRegen && IsPositiveFinite(amount))
                {
                    float previousStamina = currentStamina;
                    SetStamina(currentStamina + amount);
                    float regeneratedAmount = currentStamina - previousStamina;
                    if (regeneratedAmount > 0f)
                    {
                        RegenStamina?.Invoke(regeneratedAmount);
                    }
                }
            }

            public static bool operator ==(Stamina left, Stamina right)
            {
                if (ReferenceEquals(left, right))
                    return true;
                if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
                    return false;
                return left.currentStamina == right.currentStamina;
            }

            public static bool operator !=(Stamina left, Stamina right)
            {
                return !(left == right);
            }

            private static bool IsPositiveFinite(float value)
            {
                return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
            }

            private static bool IsNonNegativeFinite(float value)
            {
                return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
            }

            public override string ToString()
            {
                return $"Stamina: {this.currentStamina}/{this.maxStamina}";
            }

            
            public string ToGUIString()
            {
                if (this.maxStamina == float.PositiveInfinity || canDeplete == false)
                {    
                    return "Stamina: ∞";
                }
                else
                {
                    return $"Stamina: {(int)this.currentStamina}/{(int)this.maxStamina}";
                }
            }

            public static implicit operator string(Stamina stamina)
            {
                return stamina.ToString();
            }

            public static implicit operator float(Stamina stamina)
            {
                return stamina.currentStamina;
            }

            public static implicit operator int(Stamina stamina)
            {
                return (int)stamina.currentStamina;
            }

            public bool Equals(Stamina other) => this == other;

            public override bool Equals(object obj)
            {
                if (obj is Stamina stamina)
                {    
                    return this == stamina;
                }
                return false;
            }

            public override int GetHashCode()
            {
                return currentStamina.GetHashCode() + maxStamina.GetHashCode() + regenRate.GetHashCode() + depletionRate.GetHashCode() + canDeplete.GetHashCode() + canRegen.GetHashCode();
            }

            public static bool operator >(Stamina left, Stamina right) => left.currentStamina > right.currentStamina;
            public static bool operator <(Stamina left, Stamina right) => left.currentStamina < right.currentStamina;
            public static bool operator >=(Stamina left, Stamina right) => left.currentStamina >= right.currentStamina;
            public static bool operator <=(Stamina left, Stamina right) => left.currentStamina <= right.currentStamina;

            public static bool operator ==(Stamina left, float right) => left.currentStamina == right;
            public static bool operator !=(Stamina left, float right) => left.currentStamina != right;
            public static bool operator >(Stamina left, float right) => left.currentStamina > right;
            public static bool operator <(Stamina left, float right) => left.currentStamina < right;
            public static bool operator >=(Stamina left, float right) => left.currentStamina >= right;
            public static bool operator <=(Stamina left, float right) => left.currentStamina <= right;
            
            public static bool operator ==(float left, Stamina right) => left == right.currentStamina;
            public static bool operator !=(float left, Stamina right) => left != right.currentStamina;
            public static bool operator >(float left, Stamina right) => left > right.currentStamina;
            public static bool operator <(float left, Stamina right) => left < right.currentStamina;
            public static bool operator >=(float left, Stamina right) => left >= right.currentStamina;
            public static bool operator <=(float left, Stamina right) => left <= right.currentStamina;
        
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