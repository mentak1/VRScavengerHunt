using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

using VRScavengerHunt.Gameplay;
namespace VRScavengerHunt
{
    /// <summary>
    /// Contains UI-related classes for the VRScavengerHunt project.
    /// </summary>
    namespace UI
    {
        // Manages the gameplay HUD, updating score, collection progress, timer, and displaying messages.
        [DisallowMultipleComponent]
        [AddComponentMenu("VRScavengerHunt/UI/Gameplay HUD")]
        public class GameplayHUD : MonoBehaviour
        {
            public static GameplayHUD Instance { get; private set; }

            [Header("References")]
            [SerializeField] private GameSession gameSession = null; // Reference to the current game session.
            [SerializeField] private CollectibleRegistry collectibleRegistry; // reference to the collectible registry instance.
            [SerializeField] private ScoreManager scoreManager; // reference to the score manager instance.
            [SerializeField] private TimerManager timerManager; // reference to the timer manager instance.
            [Header("Text Elements")]
            [SerializeField] private TMP_Text scoreText; // Text element displaying the current score.
            [SerializeField] private TMP_Text collectiblesText; // Text element displaying the collection progress.
            [SerializeField] private TMP_Text timerText; // Text element displaying the remaining time.
            [SerializeField] private TMP_Text difficultyText; // Text element displaying the selected difficulty.
            [SerializeField] private TMP_Text collectionMessageText; // Text element displaying collection messages.
            [SerializeField] private TMP_Text itemListText; // Text element displaying the list of collectible items.
            [SerializeField] private TMP_Text staminaText; // Text element displaying the player's stamina.
            [SerializeField] private TMP_Text healthText; // Text element displaying the player's health.

            private const float CollectionMessageDuration = 3f;
            private float collectionMessageExpiresAt;
            
            private void OnEnable()
            {
                scoreManager.ScoreChanged += UpdateScore;
                timerManager.TimeChanged += UpdateTime;
                collectibleRegistry.CollectionProgressChanged += UpdateCollectionProgress;
                collectibleRegistry.CollectibleCollected += ShowCollectionMessage;
            }

            private void Awake()
            {
                if (Instance != null && Instance != this)
                {
                    Destroy(gameObject);
                    return;
                }
                Instance = this;
            }

            private void Start()
            {
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                    if (gameSession == null)
                    {
                        Debug.LogError($"GameplayHUD requires an active GameSession.", this);
                        return;
                    }
                }
                if (timerManager == null)
                {
                    gameSession.SetState(SessionState.Error);
                    Debug.LogError($"GameplayHUD requires an active TimerManager.", this);
                    return;
                }
                if (collectibleRegistry == null)
                {
                    gameSession.SetState(SessionState.Error);
                    Debug.LogError($"GameplayHUD requires an active CollectibleRegistry.", this);
                    return;
                }
                if (scoreManager == null)
                {
                    gameSession.SetState(SessionState.Error);
                    Debug.LogError($"GameplayHUD requires an active ScoreManager.", this);
                    return;
                }
                UpdateScore(scoreManager.FinalScore);
                UpdateCollectionProgress(collectibleRegistry.CollectedCount, collectibleRegistry.TotalCount);
                difficultyText.text = $"Difficulty: {gameSession.SelectedDifficulty}";
                UpdateTime(timerManager.RemainingSeconds);
                UpdateHealth(gameSession.Player.PlayerHealth.CurrentHealth, gameSession.Player.PlayerHealth.MaxHealth);
                UpdateStamina(gameSession.Player.PlayerStamina.CurrentStamina, gameSession.Player.PlayerStamina.MaxStamina);
            }

            private void Update()
            {
                if (collectionMessageText != null && collectionMessageText.text != string.Empty
                    && Time.unscaledTime >= collectionMessageExpiresAt)
                {
                    collectionMessageText.text = string.Empty;
                }
                UpdateHealth(gameSession.Player.PlayerHealth.CurrentHealth, gameSession.Player.PlayerHealth.MaxHealth);
                UpdateStamina(gameSession.Player.PlayerStamina.CurrentStamina, gameSession.Player.PlayerStamina.MaxStamina);
            }

            private void OnDisable()
            {
                scoreManager.ScoreChanged -= UpdateScore;
                timerManager.TimeChanged -= UpdateTime;
                collectibleRegistry.CollectionProgressChanged -= UpdateCollectionProgress;
                collectibleRegistry.CollectibleCollected -= ShowCollectionMessage;
            }

            private void OnDestroy()
            {
                if (Instance != null && Instance == this)
                {
                    Instance = null;
                }
            }

            private void UpdateScore(int score)
            {
                scoreText.text = $"Score: {score:N0}";
            }

            private void UpdateHealth(float currentHealth, float maxHealth)
            {
            healthText.text = gameSession.Player.PlayerHealth.ToGUIString();
            }

            private void UpdateStamina(float currentStamina, float maxStamina)
            {
                staminaText.text = gameSession.Player.PlayerStamina.ToGUIString();
            }

            private void UpdateCollectionProgress(int collected, int total)
            {
                collectiblesText.text = $"Objects: {collected} / {total}";
                UpdateItemList();
            }

            private void UpdateItemList()
            {
                if (itemListText == null) 
                {
                    return;
                }

                System.Text.StringBuilder list = new();
                foreach (CollectibleStatus status in collectibleRegistry.CollectibleStatuses)
                {
                    if (list.Length > 0) 
                    {
                        list.AppendLine();
                    }
                    list.Append(status.IsFound ? "[X] " : "[ ] ");
                    list.Append(status.DisplayName);
                }

                itemListText.text = list.ToString();
            }

            private void UpdateTime(float seconds)
            {
                if (timerText == null || timerManager == null)
                {
                    return;
                }

                timerText.gameObject.SetActive(timerManager.HasTimer);
                if (!timerManager.HasTimer)
                {
                    return;
                }

                TimeSpan time = TimeSpan.FromSeconds(Mathf.CeilToInt(seconds));
                timerText.text = $"Time: {time.Minutes:00}:{time.Seconds:00}";
            }

            private void ShowCollectionMessage(CollectibleItem item)
            {
                if (collectionMessageText != null)
                {
                    collectionMessageText.text = $"+{item.PointValue}  {item.DisplayName}";
                    collectionMessageExpiresAt = Time.unscaledTime + CollectionMessageDuration;
                }
            }
        }
    }
}
