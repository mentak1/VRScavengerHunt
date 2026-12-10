using System;
using UnityEngine;

namespace VRScavengerHunt
{ 
    /// <summary>
    /// Represents the different difficulty levels available in the game.
    /// Used in conjunction with the Difficulty struct for type-safe difficulty handling.
    /// </summary>
    [Serializable]
    public enum DifficultyValue
    {
        Error, // Error difficulty
        None, // None difficulty
        All, // All difficulty
        Practice, // Practice difficulty
        Easy, // Easy difficulty
        Medium, // Medium difficulty
        Hard // Hard difficulty
    }
}