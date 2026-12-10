using System;
using UnityEngine;
using UnityEngine.SceneManagement;

using VRScavengerHunt.Characters;
using VRScavengerHunt.Gameplay;
using VRScavengerHunt.UI;
using VRScavengerHunt.Controls;
namespace VRScavengerHunt
{   
    /// <summary>
    /// Manages the state and progression of a game session.
    /// </summary> 
    [AddComponentMenu("VRScavengerHunt/Game Systems/Game Session")]
    [DisallowMultipleComponent]
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; } // Singleton instance of the current game session.
        private static Difficulty? nextLevelDifficulty; // The difficulty setting for the next level, if specified.
        private static LevelDefinition nextLevelDefinition; // The level definition for the next level, if specified.

        [Header("Configuration")]
        [Tooltip("The current level definition for the game session.")]
        [SerializeField] private LevelDefinition currentLevel; // The current level definition.
        [Tooltip("The difficulty selected for the current session.")]
        [SerializeField] private DifficultyValue selectedDifficulty = DifficultyValue.Easy; // The difficulty selected for the current session.
        [Tooltip("Indicates whether hints are allowed for the current session.")]
        [SerializeField] private bool allowsHints = true; // Indicates whether hints are allowed for the current session.
        [Header("References")]
        [SerializeField] private Player player = null; // Reference to the player in the scene.
        [SerializeField] private CollectibleRegistry collectibleRegistry; // Reference to the collectible registry component in the scene.
        [SerializeField] private ScoreManager scoreManager; // Reference to the score manager component in the scene.
        [SerializeField] private TimerManager timerManager; // Reference to the timer manager component in the scene.
        internal DifficultySettings difficultySettings => currentLevel?.DifficultySettings; // Gets the difficulty settings for the current level.
        public SessionState State { get; private set; } = SessionState.NotStarted; // Gets the current session state.
        public LevelDefinition CurrentLevel => currentLevel; // Gets the current level definition.
        public Difficulty SelectedDifficulty => new Difficulty(selectedDifficulty); // Gets the selected difficulty for the current session.
        public bool ProximityHintsEnabled => currentLevel.AllowProximityHints && allowsHints == true; // Gets a value indicating whether proximity hints are enabled for the current session.
        public bool MapHintsEnabled => currentLevel.AllowMapHints && allowsHints == true; // Gets a value indicating whether map hints are enabled for the current session.
        public bool HintsAllowed => allowsHints == true; // Gets a value indicating whether hints are allowed for the current session.
        public Difficulty CurrentDifficulty => new Difficulty(selectedDifficulty); // Gets the current difficulty for the session.    
        public event Action<SessionState> StateChanged; // Invoked when the session state changes.
        public event Action LevelWon; // Invoked when the player wins the level.
        public event Action LevelExpired; // Invoked when the level ends due to time expiry.
        public event Action LevelLost; // Invoked when the player loses the level.
        public event Action LevelExited; // Invoked when the player exits the level.
        public event Action LevelPaused; // Invoked when the player pauses the level.
        public event Action LevelResumed; // Invoked when the player resumes the level.
        public event Action LevelRestarted; // Invoked when the player restarts the level.

        internal Player Player => player; // Gets the player for the current session.
        
        // Sets the difficulty for the next level, which will be used when the next game session starts.
        public static void SetNextLevelDifficulty(Difficulty difficulty)
        {
            nextLevelDifficulty = difficulty;
        }

        // Sets the difficulty for the next level, which will be used when the next game session starts.
        public static void SetNextLevelDifficulty(DifficultyValue difficulty)
        {
            nextLevelDifficulty = new Difficulty(difficulty);
        }

        // Sets the level definition for the next level, which will be used when the next game session starts.
        public static void SetNextLevelDefinition(LevelDefinition level)
        {
            nextLevelDefinition = level;
        }

        private void Start()
        {
            if (timerManager == null)
            {
                SetState(SessionState.Error);
                Debug.LogError($"GameSession requires an active TimerManager.", this);
                return;
            }
            if (collectibleRegistry == null)
            {
                SetState(SessionState.Error);
                Debug.LogError($"GameSession requires an active CollectibleRegistry.", this);
                return;
            }
            if (scoreManager == null)
            {
                SetState(SessionState.Error);
                Debug.LogError($"GameSession requires an active ScoreManager.", this);
                return;
            }
            if (player == null)
            {
                player = Player.Instance;
                if (player == null)
                {
                    SetState(SessionState.Error);
                    Debug.LogError($"GameSession requires an active Player.", this);
                    return;
                }
            }
            StartLevel();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                SetState(SessionState.Error);
                Destroy(gameObject);
                return;
            }

            if (nextLevelDifficulty.HasValue)
            {
                selectedDifficulty = nextLevelDifficulty.Value.DifficultyValue;
                nextLevelDifficulty = null;
            }

            if (nextLevelDefinition != null)
            {
                currentLevel = nextLevelDefinition;
                nextLevelDefinition = null;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            timerManager.TimeExpired += EndForTimeExpiry;
            collectibleRegistry.CollectibleCollected += HandleCollectibleCollected;
            collectibleRegistry.AllCollectiblesCollected += EndWithVictory;
        }

        private void OnDisable()
        {
            timerManager.TimeExpired -= EndForTimeExpiry;
            collectibleRegistry.CollectibleCollected -= HandleCollectibleCollected;
            collectibleRegistry.AllCollectiblesCollected -= EndWithVictory;
        }

        private void OnDestroy()
        {
            if (Instance != null && Instance == this)
            {
                Instance = null;
            }
        }

        public void SetDifficulty(Difficulty difficulty)
        {
            if (State == SessionState.NotStarted) 
            {
                selectedDifficulty = difficulty.DifficultyValue;
            }
        }

        public void SetDifficulty(DifficultyValue difficulty)
        {
            if (State == SessionState.NotStarted) 
            {
                selectedDifficulty = new Difficulty(difficulty);
            }
        }

        public void StartLevel()
        {
            if (difficultySettings == null || currentLevel == null || scoreManager == null || timerManager == null || collectibleRegistry == null)
            {
                SetState(SessionState.Error);
                Debug.LogError("GameSession is missing one or more required references.");
                return;
            }

            scoreManager.ResetScore();
            timerManager.Begin(difficultySettings.GetTimeLimit(selectedDifficulty));
            SetState(SessionState.Active);
        }

        public void PauseLevel()
        {
            if (State != SessionState.Active) 
            {
                return;
            }
            timerManager.Pause();
            Time.timeScale = 0f;
            SetState(SessionState.Paused);
            LevelPaused?.Invoke();
        }

        public void ResumeLevel()
        {
            if (State != SessionState.Paused) 
            {
                return;
            }
            Time.timeScale = 1f;
            timerManager.Resume();
            SetState(SessionState.Active);
            LevelResumed?.Invoke();
        }

        public void RestartLevel()
        {
            LevelRestarted?.Invoke();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenu(string mainMenuSceneName)
        {
            Time.timeScale = 1f;
            SetState(SessionState.Exited);
            LevelExited?.Invoke();
            Debug.Log("Returning to main menu.");
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void HandleCollectibleCollected(CollectibleItem item)
        {
            if (State == SessionState.Active) 
            {
                scoreManager.AddCollectiblePoints(item.PointValue);
            }
        }

        private void EndWithVictory()
        {
            if (State != SessionState.Active)
            {
                return;
            }
 
            timerManager.Stop();
            int multiplier = timerManager.HasTimer ? currentLevel.CompletionBonusPerSecond : 0;
            scoreManager.AwardCompletionBonus(timerManager.RemainingSeconds, multiplier);
            SetState(SessionState.Won);
            LevelWon?.Invoke();
        }

        private void EndForTimeExpiry()
        {
            if (State != SessionState.Active) 
            {
                return;
            }
            SetState(SessionState.TimeExpired);
            LevelExpired?.Invoke();
        }

        internal void EndForPlayerDeath()
        {
            if (State != SessionState.Active)
            {
                return;
            }

            timerManager.Stop();
            SetState(SessionState.Lost);
            LevelLost?.Invoke();
        }

        internal void SetState(SessionState newState)
        {
            State = newState;
            StateChanged?.Invoke(State);
        }

        public float GetHintProximityRange()
        {
            if (difficultySettings == null || currentLevel == null)
            {
                SetState(SessionState.Error);
                Debug.LogError("GameSession is missing required references for hint proximity range.");
                return 0f;
            }

            if (difficultySettings != null)
            {
                return difficultySettings.GetHintRadius(selectedDifficulty);
            }
            return currentLevel.DifficultySettings.GetHintRadius(selectedDifficulty);
        }
    }
}
