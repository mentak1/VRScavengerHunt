using System;
using UnityEngine;

namespace VRScavengerHunt
{
    /// <summary>
    /// ScriptableObject that defines the properties and settings for a game level.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "VRScavengerHunt/Level Definition")] // Allows creating a new LevelDefinition asset from the Unity editor.
    public class LevelDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("The unique identifier for the level.")]
        [SerializeField] private string levelId = "level"; // The unique identifier for the level.
        [Tooltip("The display name of the level.")]
        [SerializeField] private string displayName = "Level Name"; // The display name of the level.
        [Tooltip("A brief description of the level's theme or setting.")]
        [TextArea] [SerializeField] private string themeDescription = "Description of the level theme."; // A brief description of the level's theme or setting.
        [Tooltip("The name of the scene associated with this level.")]
        [SerializeField] private string sceneName; // The name of the scene associated with this level.

        [Header("Scoring")]
        [Tooltip("The bonus points awarded per second upon level completion.")]
        [Min(0)] [SerializeField] private int completionBonusPerSecond = 10; // The bonus points awarded per second upon level completion.
 
        [Header("Hints")]
        [Tooltip("Indicates whether proximity hints are allowed for this level.")]
        [SerializeField] private bool allowProximityHints = true; // Indicates whether proximity hints are allowed for this level.
        [Tooltip("Indicates whether map hints are allowed for this level.")]
        [SerializeField] private bool allowMapHints = true; // Indicates whether map hints are allowed for this level.

        [Header("Difficulty Settings")]
        [Tooltip("The settings file containing the configurations for different difficulty levels.")]
        [SerializeField] private DifficultySettings difficultySettings; // The settings for different difficulty levels.

        public string LevelId => levelId; // The unique identifier for the level.
        public string DisplayName => displayName; // The display name of the level.
        public string ThemeDescription => themeDescription; // A brief description of the level's theme or setting.
        public string SceneName => sceneName; // The name of the scene associated with this level.
        public int CompletionBonusPerSecond => completionBonusPerSecond; // The bonus points awarded per second upon level completion.
        public bool AllowProximityHints => allowProximityHints; // Indicates whether proximity hints are allowed for this level.
        public bool AllowMapHints => allowMapHints; // Indicates whether map hints are allowed for this level.
        public DifficultySettings DifficultySettings => difficultySettings; // The settings for different difficulty levels.
    }
}
