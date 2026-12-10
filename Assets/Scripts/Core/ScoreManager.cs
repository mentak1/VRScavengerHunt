using System;
using UnityEngine;

namespace VRScavengerHunt
{
    /// <summary>
    /// Manages the player's score, including base score, completion bonuses, and score-related events.
    /// </summary>
    [AddComponentMenu("VRScavengerHunt/Game Systems/Score Manager")]
    [DisallowMultipleComponent]
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; } // Singleton instance of the ScoreManager.
        public int BaseScore { get; private set; } // The base score accumulated from collectibles and other actions.
        public int CompletionBonus { get; private set; } // The bonus awarded upon level completion.
        public int FinalScore => BaseScore + CompletionBonus; // The total score combining base score and completion bonus.

        public event Action<int> ScoreChanged; // Event triggered whenever the score changes.

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        // Resets the score to its initial state.
        public void ResetScore()
        {
            BaseScore = 0;
            CompletionBonus = 0;
            ScoreChanged?.Invoke(FinalScore);
        }

        // Adds points to the base score from collectibles or other actions.
        public void AddCollectiblePoints(int points)
        {
            BaseScore += Mathf.Max(0, points);
            ScoreChanged?.Invoke(FinalScore);
        }

        // Awards the completion bonus based on remaining time and a multiplier.
        public void AwardCompletionBonus(float remainingSeconds, int multiplier)
        {
            CompletionBonus = Mathf.Max(0, Mathf.FloorToInt(remainingSeconds)) * Mathf.Max(0, multiplier);
            ScoreChanged?.Invoke(FinalScore);
        }

        private void OnDestroy()
        {
            if (Instance != null && Instance == this)
            {
                Instance = null;
            }
        }
    }
}
