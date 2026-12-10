using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Android;

namespace VRScavengerHunt
{
    /// <summary>
    /// Contains the difficulty-related settings for the game, including time limits, hint radii, and player health values.
    /// </summary>
    [Serializable] public struct DifficultyTimeLimit // Represents the time limit for a specific difficulty level.
    {
        public DifficultyValue difficulty; // The difficulty level this time limit applies to.
        [Min(0f)] public float seconds; // The time limit in seconds for this difficulty level.
    }

    /// <summary>
    /// Holds the time limit and health settings for each difficulty level in the game.
    /// </summary>
    [Serializable] public struct DifficultyHealthValues // Represents the health values for a specific difficulty level.
    {
        public DifficultyValue difficulty; // The difficulty level this health value applies to.
        [Min(0f)] public float maxHealth; // The maximum health value for this difficulty level.
        public bool canDie; // Indicates whether the player can die at this difficulty level.
        public bool canRegen; // Indicates whether the player can regen health at this difficulty level.
        public bool canTakeDamage; // Indicates whether the player can take damage at this difficulty level.
        [Min(0f)] public float regenRate; // The regeneration multiplier applied to the player's health at this difficulty level.
        [Min(0f)] public float damageMultiplier; // The damage multiplier applied to the player at this difficulty level.
    }
    
    /// <summary>
    /// Contains the stamina-related settings for the game for each difficulty, including maximum stamina, walk speed, run multiplier, and depletion multiplier.
    /// </summary>
    [Serializable] public struct DifficultyStaminaValues // Represents the stamina values for a specific difficulty level.
    {
        public DifficultyValue difficulty; // The difficulty level this stamina value applies to.
        [Min(0f)] public float maxStamina; // The maximum stamina value for this difficulty level.
        [Min(0f)] public float walkSpeed; // The walking speed of the player at this difficulty level.
        [Min(0f)] public float runMultiplier; // The running speed of the player at this difficulty level.
        [Min(0f)] public float depletionRate; // The depletion multiplier applied to the player's stamina at this difficulty level.
        [Min(0f)] public float regenRate; // The regeneration multiplier applied to the player's stamina at this difficulty level.
        public bool canRegen; // Indicates whether the player's stamina can regen at this difficulty level.
        public bool canDeplete; // Indicates whether the player's stamina can deplete at this difficulty level.
    }

    /// <summary>
    /// ScriptableObject that holds the difficulty settings for the game.
    /// </summary>
    [CreateAssetMenu(fileName = "DifficultySettings", menuName = "VRScavengerHunt/Difficulty Settings")] // Allows creating a new DifficultySettings asset from the Unity editor.
    public class DifficultySettings : ScriptableObject
    {
        [Header("Timed Modes")]
        // Array of time limits for each difficulty level.
        [SerializeField] private DifficultyTimeLimit[] timeLimits =
        {
            new DifficultyTimeLimit { difficulty = DifficultyValue.Practice, seconds = float.PositiveInfinity },
            new DifficultyTimeLimit { difficulty = DifficultyValue.Easy, seconds = 900f },
            new DifficultyTimeLimit { difficulty = DifficultyValue.Medium, seconds = 600f },
            new DifficultyTimeLimit { difficulty = DifficultyValue.Hard, seconds = 360f }
        };

        [Header("Hints")]
        [Tooltip("The radius within which proximity hints are shown for each difficulty level.")]
        [SerializeField] Dictionary<DifficultyValue, float> hintRadii = new Dictionary<DifficultyValue, float>() // Dictionary mapping difficulty levels to their respective hint radii.
        {
            { DifficultyValue.Practice, 12.0f },
            { DifficultyValue.Easy, 8.0f },
            { DifficultyValue.Medium, 4.0f },
            { DifficultyValue.Hard, 0.0f }
        }; 

        [Header("Player Settings")]
        // Array of health values for each difficulty level.
        [SerializeField] private DifficultyHealthValues[] healthValues =
        {
            new DifficultyHealthValues { difficulty = DifficultyValue.Practice, maxHealth = float.PositiveInfinity, canDie = false, canTakeDamage = false, damageMultiplier = 0f, canRegen = false },
            new DifficultyHealthValues { difficulty = DifficultyValue.Easy, maxHealth = 100f, canDie = true, canTakeDamage = true, damageMultiplier = 1f, canRegen = true },
            new DifficultyHealthValues { difficulty = DifficultyValue.Medium, maxHealth = 100f, canDie = true, canTakeDamage = true, damageMultiplier = 1.5f, canRegen = true },
            new DifficultyHealthValues { difficulty = DifficultyValue.Hard, maxHealth = 100f, canDie = true, canTakeDamage = true, damageMultiplier = 2f, canRegen = true }
        };
        // Array of stamina values for each difficulty level.
        [SerializeField] private DifficultyStaminaValues[] staminaValues =
        {
            new DifficultyStaminaValues { difficulty = DifficultyValue.Practice, maxStamina = float.PositiveInfinity, canDeplete = false, depletionRate = 0f, walkSpeed = 2f, runMultiplier = 1.5f, canRegen = false, regenRate = 1f },
            new DifficultyStaminaValues { difficulty = DifficultyValue.Easy, maxStamina = 100f, canDeplete = true, depletionRate = 1f, walkSpeed = 2f, runMultiplier = 1.5f, canRegen = true, regenRate = 1f },
            new DifficultyStaminaValues { difficulty = DifficultyValue.Medium, maxStamina = 100f, canDeplete = true, depletionRate = 1.5f, walkSpeed = 2f, runMultiplier = 1.5f, canRegen = true, regenRate = 1f },
            new DifficultyStaminaValues { difficulty = DifficultyValue.Hard, maxStamina = 100f, canDeplete = true, depletionRate = 2f, walkSpeed = 2f, runMultiplier = 1.5f, canRegen = true, regenRate = 1f }
        };

        private float practiceHintRadius // The radius within which hints are shown for practice difficulty.
        {
            get
            {
                return hintRadii[DifficultyValue.Practice];
            }
        }
        private float easyHintRadius // The radius within which hints are shown for easy difficulty.
        {
            get
            {
                return hintRadii[DifficultyValue.Easy];
            }
        }
        private float mediumHintRadius // The radius within which hints are shown for medium difficulty.
        {
            get
            {
                return hintRadii[DifficultyValue.Medium];
            }
        }
        private float hardHintRadius // The radius within which hints are shown for hard difficulty.
        {
            get
            {
                return hintRadii[DifficultyValue.Hard];
            }
        }

        public bool UsesTimer(DifficultyValue difficulty) => difficulty != DifficultyValue.Practice && difficulty != DifficultyValue.Error; // Returns true if the given difficulty uses a timer, false otherwise.

        public float GetTimeLimit(DifficultyValue difficulty)
        {
            if (!UsesTimer(difficulty)) 
            {
                return 0f;
            }

            foreach (DifficultyTimeLimit entry in timeLimits)
            {
                if (entry.difficulty == difficulty) 
                {
                    return entry.seconds;
                }
            }

            Debug.LogWarning($"No time limit configured for {difficulty}. Using 0 seconds.");
            return 0f;
        }

        public bool AllowsProximityHints(DifficultyValue difficulty) // Returns true if proximity hints are allowed for the given difficulty, false otherwise.
        {
            return difficulty == DifficultyValue.Practice || difficulty == DifficultyValue.Easy;
        }
 
        public float GetHintRadius(DifficultyValue difficulty) // Returns the hint radius for the given difficulty level.
        {
            switch (difficulty)
            {
                case DifficultyValue.Error:
                    return 0f;
                case DifficultyValue.Practice:
                    return practiceHintRadius;
                case DifficultyValue.Easy:
                    return easyHintRadius;
                case DifficultyValue.Medium:
                    return mediumHintRadius;
                case DifficultyValue.Hard:
                    return hardHintRadius;
                default:
                    return 0f;
            }
        }

        public bool UsesTimer(Difficulty difficulty) => difficulty != DifficultyValue.Practice && difficulty.DifficultyValue != DifficultyValue.Error; // Returns true if the given difficulty uses a timer, false otherwise.

        public float GetTimeLimit(Difficulty difficulty)
        {
            if (!UsesTimer(difficulty)) 
            {
                return 0f;
            }

            foreach (DifficultyTimeLimit entry in timeLimits)
            {
                if (entry.difficulty == difficulty) 
                {
                    return entry.seconds;
                }
            }

            Debug.LogWarning($"No time limit configured for {difficulty}. Using 0 seconds.");
            return 0f;
        }
        public float GetMaxHealth(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.maxHealth;
                }
            }

            Debug.LogWarning($"No health value configured for {difficulty}. Using 0.");
            return 0f;
        }

        public float GetMaxStamina(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.maxStamina;
                }
            }

            Debug.LogWarning($"No stamina value configured for {difficulty}. Using 0.");
            return 0f;
        }

        public bool CanTakeDamage(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.canTakeDamage;
                }
            }

            Debug.LogWarning($"No canTakeDamage value configured for {difficulty}. Using true.");
            return true;
        }

        public float GetStaminaRegenRate(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.regenRate;
                }
            }

            Debug.LogWarning($"No stamina regen rate configured for {difficulty}. Using 1.");
            return 1f;
        }

        public float GetStaminaDepletionRate(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.depletionRate;
                }
            }

            Debug.LogWarning($"No stamina depletion rate configured for {difficulty}. Using 0.");
            return 0f;
        }

        public bool CanDepleteStamina(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.canDeplete;
                }
            }

            Debug.LogWarning($"No canDeplete value configured for {difficulty}. Using true.");
            return true;
        }

        public float GetWalkSpeed(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.walkSpeed;
                }
            }

            Debug.LogWarning($"No walk speed configured for {difficulty}. Using 0.");
            return 0f;
        }

        public float GetRunMultiplier(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.runMultiplier;
                }
            }

            Debug.LogWarning($"No run multiplier configured for {difficulty}. Using 1.");
            return 1f;
        }

        public float GetHealthRegenRate(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.regenRate;
                }
            }

            Debug.LogWarning($"No health regen rate configured for {difficulty}. Using 1.");
            return 1f;
        }

        public float GetDamageMultiplier(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.damageMultiplier;
                }
            }

            Debug.LogWarning($"No damage multiplier configured for {difficulty}. Using 1.");
            return 1f;
        }

        public bool CanRegenHealth(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.canRegen;
                }
            }

            Debug.LogWarning($"No canRegen value configured for {difficulty}. Using true.");
            return true;
        }

        public bool CanRegenStamina(Difficulty difficulty)
        {
            foreach (DifficultyStaminaValues entry in staminaValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.canRegen;
                }
            }

            Debug.LogWarning($"No canRegen value configured for {difficulty}. Using true.");
            return true;
        }

        public bool CanDie(Difficulty difficulty)
        {
            foreach (DifficultyHealthValues entry in healthValues)
            {
                if (entry.difficulty == difficulty)
                {
                    return entry.canDie;
                }
            }

            Debug.LogWarning($"No canDie value configured for {difficulty}. Using true.");
            return true;
        }

        public bool AllowsProximityHints(Difficulty difficulty) // Returns true if proximity hints are allowed for the given difficulty, false otherwise.
        {
            return difficulty == DifficultyValue.Practice || difficulty == DifficultyValue.Easy;
        }

        public float GetHintRadius(Difficulty difficulty) // Returns the hint radius for the given difficulty level.
        {
            if (difficulty == DifficultyValue.Error)
            {
                return 0f;
            }
            else if (difficulty == DifficultyValue.Practice)
            {
                return practiceHintRadius;
            }
            else if (difficulty == DifficultyValue.Easy)
            {
                return easyHintRadius;
            }
            else if (difficulty == DifficultyValue.Medium)
            {
                return mediumHintRadius;
            }
            else if (difficulty == DifficultyValue.Hard)
            {
                return hardHintRadius;
            }
            else
            {
                Debug.LogWarning($"Unhandled difficulty: {difficulty}. Using 0f as hint radius.");
                return 0f;
            }
        }
    }
}
