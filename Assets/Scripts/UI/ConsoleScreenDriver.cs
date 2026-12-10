using UnityEngine;

using VRScavengerHunt.Gameplay;

namespace VRScavengerHunt
{
    namespace UI
    {
        // Feeds live session data (everything on the HUD except the minimap) into the Console Screen shader.
        [DisallowMultipleComponent]
        [AddComponentMenu("VRScavengerHunt/UI/Console Screen Driver")]
        public class ConsoleScreenDriver : MonoBehaviour
        {
            private const int MaxChecklistItems = 12;
            private static readonly int ScoreId = Shader.PropertyToID("_Score");
            private static readonly int SecondsId = Shader.PropertyToID("_Seconds");
            private static readonly int HasTimerId = Shader.PropertyToID("_HasTimer");
            private static readonly int CollectedId = Shader.PropertyToID("_Collected");
            private static readonly int TotalId = Shader.PropertyToID("_Total");
            private static readonly int HealthId = Shader.PropertyToID("_Health01");
            private static readonly int StaminaId = Shader.PropertyToID("_Stamina01");
            private static readonly int DifficultyId = Shader.PropertyToID("_Difficulty");
            private static readonly int ItemCountId = Shader.PropertyToID("_ItemCount");
            private static readonly int FoundMaskId = Shader.PropertyToID("_FoundMask");
            private static readonly int FlashId = Shader.PropertyToID("_MessageFlash");

            [Header("References")]
            [SerializeField] private Renderer screenRenderer; // Renderer using the Console Screen material.
            [SerializeField] private GameSession gameSession;
            [SerializeField] private CollectibleRegistry collectibleRegistry;
            [SerializeField] private ScoreManager scoreManager;
            [SerializeField] private TimerManager timerManager;
            [Header("Behavior")]
            [SerializeField, Min(0.1f)] private float flashDuration = 1.5f; // How long the collection banner stays lit.

            private MaterialPropertyBlock block;
            private float flashTimer;

            private void Awake()
            {
                block = new MaterialPropertyBlock();
                if (screenRenderer == null)
                {
                    screenRenderer = GetComponent<Renderer>();
                }
            }

            private void OnEnable()
            {
                if (collectibleRegistry != null)
                {
                    collectibleRegistry.CollectibleCollected += OnCollected;
                }
            }

            private void OnDisable()
            {
                if (collectibleRegistry != null)
                {
                    collectibleRegistry.CollectibleCollected -= OnCollected;
                }
            }

            private void Start()
            {
                if (gameSession == null) gameSession = GameSession.Instance;
                if (collectibleRegistry == null) collectibleRegistry = CollectibleRegistry.Instance;
                if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
                if (timerManager == null) timerManager = TimerManager.Instance;
                if (collectibleRegistry != null)
                {
                    collectibleRegistry.CollectibleCollected -= OnCollected;
                    collectibleRegistry.CollectibleCollected += OnCollected;
                }
            }

            private void OnCollected(CollectibleItem item)
            {
                flashTimer = flashDuration;
            }

            private void Update()
            {
                if (screenRenderer == null)
                {
                    return;
                }

                flashTimer = Mathf.Max(0f, flashTimer - Time.unscaledDeltaTime);
                screenRenderer.GetPropertyBlock(block);

                if (scoreManager != null)
                {
                    block.SetFloat(ScoreId, scoreManager.FinalScore);
                }

                if (timerManager != null)
                {
                    block.SetFloat(HasTimerId, timerManager.HasTimer ? 1f : 0f);
                    block.SetFloat(SecondsId, timerManager.RemainingSeconds);
                }

                if (collectibleRegistry != null)
                {
                    block.SetFloat(CollectedId, collectibleRegistry.CollectedCount);
                    block.SetFloat(TotalId, collectibleRegistry.TotalCount);

                    int count = 0;
                    int mask = 0;
                    foreach (CollectibleStatus status in collectibleRegistry.CollectibleStatuses)
                    {
                        if (count >= MaxChecklistItems)
                        {
                            break;
                        }
                        if (status.IsFound)
                        {
                            mask |= 1 << count;
                        }
                        count++;
                    }
                    block.SetFloat(ItemCountId, count);
                    block.SetFloat(FoundMaskId, mask);
                }

                if (gameSession != null)
                {
                    block.SetFloat(DifficultyId, DifficultyIndex(gameSession.SelectedDifficulty));
                    var player = gameSession.Player;
                    if (player != null)
                    {
                        block.SetFloat(HealthId, Normalize(player.PlayerHealth.CurrentHealth, player.PlayerHealth.MaxHealth));
                        block.SetFloat(StaminaId, Normalize(player.PlayerStamina.CurrentStamina, player.PlayerStamina.MaxStamina));
                    }
                }

                block.SetFloat(FlashId, flashTimer / flashDuration);
                screenRenderer.SetPropertyBlock(block);
            }

            private static float Normalize(float current, float max)
            {
                return max > 0f ? Mathf.Clamp01(current / max) : 0f;
            }

            private static int DifficultyIndex(Difficulty difficulty)
            {
                if (difficulty.Equals(Difficulty.Hard)) return 3;
                if (difficulty.Equals(Difficulty.Medium)) return 2;
                if (difficulty.Equals(Difficulty.Easy)) return 1;
                return 0;
            }
        }
    }
}
