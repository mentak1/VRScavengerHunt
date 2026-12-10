using System.Collections;
using UnityEngine;
using UnityEngine.UI;

using VRScavengerHunt.Controls;
namespace VRScavengerHunt
{
    namespace Characters
    {
        /// <summary>
        /// Represents the player character, managing player state and game-session interactions.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Characters/Player")]
        [DisallowMultipleComponent]
        public class Player : MonoBehaviour
        {
            public static Player Instance { get; private set; }
            
            [Tooltip("Reference to the game session managing the player's state.")]
            [SerializeField] private GameSession gameSession;
            [Tooltip("Reference to the player game object.")]
            [SerializeField] private GameObject playerObject;
            [Tooltip("Color used for the damage flash effect.")]
            [SerializeField] private Color damageFlashColor = new Color(0.75f, 0.05f, 0.05f, 0.3f);
            [Tooltip("Duration of the damage flash effect.")]
            [SerializeField, Min(0f)] private float damageFlashDuration = 0.35f;

            private protected Health health;
            private protected Stamina stamina;
            private DifficultySettings difficultySettings;
            private SprintInteraction sprintInteraction;
            private Image damageFlashImage;
            private Coroutine damageFlashCoroutine;
            private GameObject damageFlashCanvasObject;
            private bool initialized;
            private bool initializationErrorLogged;

            public ref Health PlayerHealth
            {
                get
                {
                    TryInitialize();
                    return ref health;
                }
            }

            public ref Stamina PlayerStamina
            {
                get
                {
                    TryInitialize();
                    return ref stamina;
                }
            }

            private void Awake()
            {
                if (Instance != null && Instance != this)
                {
                    Destroy(gameObject);
                    return;
                }

                Instance = this;
                playerObject ??= gameObject;
                gameSession ??= GameSession.Instance;
                sprintInteraction = playerObject.GetComponentInChildren<SprintInteraction>(true);
            }

            private void Start()
            {
                TryInitialize();
            }

            private void Update()
            {
                if (!initialized && !TryInitialize())
                {
                    return;
                }

                if (gameSession.State != SessionState.Active)
                {
                    sprintInteraction?.SetSprintAllowed(false);
                    return;
                }

                bool canSprint = !stamina.IsExhausted;
                sprintInteraction?.SetSprintAllowed(canSprint);

                if (sprintInteraction != null && sprintInteraction.IsSprinting)
                {
                    stamina.Deplete(stamina.DepletionRate * Time.deltaTime);
                }
                else if (stamina.CanRegen)
                {
                    stamina.RegenerateStamina(stamina.RegenRate * Time.deltaTime);
                }
            }

            private void OnEnable()
            {
                health.Died += OnPlayerDied;
                health.HealthChanged += OnPlayerHealthChanged;
                health.Damaged += OnPlayerDamaged;
                stamina.Exhausted += OnStaminaExhausted;
            }

            private void OnDisable()
            {
                health.Died -= OnPlayerDied;
                health.HealthChanged -= OnPlayerHealthChanged;
                health.Damaged -= OnPlayerDamaged;
                stamina.Exhausted -= OnStaminaExhausted;
                sprintInteraction?.SetSprintAllowed(false);
                StopDamageFlash();
            }

            private void OnDestroy()
            {
                if (Instance == this)
                {
                    Instance = null;
                }

                if (damageFlashCanvasObject != null)
                {
                    Destroy(damageFlashCanvasObject);
                }
            }

            private bool TryInitialize()
            {
                if (initialized)
                {
                    return true;
                }

                gameSession ??= GameSession.Instance;
                if (gameSession == null)
                {
                    return false;
                }

                difficultySettings = gameSession.CurrentLevel?.DifficultySettings;
                if (difficultySettings == null)
                {
                    LogInitializationError("Player requires difficulty settings on the current level.");
                    return false;
                }

                var difficulty = gameSession.CurrentDifficulty;
                float maxHealth = difficultySettings.GetMaxHealth(difficulty);
                float maxStamina = difficultySettings.GetMaxStamina(difficulty);
                if (!IsPositiveFinite(maxHealth) || !IsPositiveFinite(maxStamina))
                {
                    LogInitializationError("Player health and stamina must have positive finite maximum values.");
                    return false;
                }

                health.Initialize(
                    newMaxHealth: maxHealth,
                    ableToDie: difficultySettings.CanDie(difficulty),
                    ableToTakeDamage: true,
                    ableToRegen: difficultySettings.CanRegenHealth(difficulty),
                    regenerationRate: difficultySettings.GetHealthRegenRate(difficulty),
                    isPlayer: true
                );

                stamina.Initialize(
                    newMaxStamina: maxStamina,
                    ableToRegen: difficultySettings.CanRegenStamina(difficulty),
                    ableToDeplete: difficultySettings.CanDepleteStamina(difficulty),
                    newRegenRate: difficultySettings.GetStaminaRegenRate(difficulty),
                    newDepletionRate: difficultySettings.GetStaminaDepletionRate(difficulty),
                    isPlayer: true
                );

                sprintInteraction ??= playerObject.GetComponentInChildren<SprintInteraction>(true);
                if (sprintInteraction != null)
                {
                    sprintInteraction.ConfigureMovement(
                        difficultySettings.GetWalkSpeed(difficulty),
                        difficultySettings.GetRunMultiplier(difficulty)
                    );
                }

                initialized = true;
                initializationErrorLogged = false;
                return true;
            }

            private void LogInitializationError(string message)
            {
                if (initializationErrorLogged)
                {
                    return;
                }

                Debug.LogError(message, this);
                initializationErrorLogged = true;
            }

            // Screen-space overlay canvases don't render in XR, so the flash is a world-space canvas parented to the camera.
            private bool CreateDamageFlashOverlay()
            {
                Camera playerCamera = playerObject.GetComponentInChildren<Camera>(true);
                if (playerCamera == null)
                {
                    playerCamera = Camera.main;
                }

                if (playerCamera == null)
                {
                    return false;
                }

                damageFlashCanvasObject = new GameObject("Player Damage Flash", typeof(RectTransform), typeof(Canvas));
                RectTransform canvasTransform = damageFlashCanvasObject.GetComponent<RectTransform>();
                canvasTransform.SetParent(playerCamera.transform, false);
                canvasTransform.localPosition = new Vector3(0f, 0f, 0.3f);
                canvasTransform.localRotation = Quaternion.identity;
                canvasTransform.sizeDelta = new Vector2(1000f, 1000f);
                canvasTransform.localScale = Vector3.one * 0.002f;

                Canvas canvas = damageFlashCanvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = short.MaxValue;

                GameObject imageObject = new("Damage Flash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform imageTransform = imageObject.GetComponent<RectTransform>();
                imageTransform.SetParent(canvas.transform, false);
                imageTransform.anchorMin = Vector2.zero;
                imageTransform.anchorMax = Vector2.one;
                imageTransform.offsetMin = Vector2.zero;
                imageTransform.offsetMax = Vector2.zero;

                damageFlashImage = imageObject.GetComponent<Image>();
                damageFlashImage.color = new Color(damageFlashColor.r, damageFlashColor.g, damageFlashColor.b, 0f);
                damageFlashImage.raycastTarget = false;

                // Draw over world geometry regardless of depth.
                Material material = new(damageFlashImage.material);
                material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
                damageFlashImage.material = material;
                return true;
            }

            private void OnPlayerDamaged(float damage)
            {
                Debug.Log($"Player took {damage} damage. Health Remaining: {health.CurrentHealth}/{health.MaxHealth}");
                if (damageFlashImage == null && !CreateDamageFlashOverlay())
                {
                    Debug.LogError("Player damage flash cannot be shown because no camera was found.", this);
                    return;
                }

                if (damageFlashCoroutine != null)
                {
                    StopCoroutine(damageFlashCoroutine);
                }

                damageFlashCoroutine = StartCoroutine(FlashScreen());
            }

            private IEnumerator FlashScreen()
            {
                float duration = Mathf.Max(0f, damageFlashDuration);
                damageFlashImage.color = damageFlashColor;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    Color color = damageFlashColor;
                    color.a *= 1f - elapsed / duration;
                    damageFlashImage.color = color;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                Color clearColor = damageFlashColor;
                clearColor.a = 0f;
                damageFlashImage.color = clearColor;
                damageFlashCoroutine = null;
            }

            private void StopDamageFlash()
            {
                if (damageFlashCoroutine != null)
                {
                    StopCoroutine(damageFlashCoroutine);
                    damageFlashCoroutine = null;
                }

                if (damageFlashImage != null)
                {
                    Color clearColor = damageFlashColor;
                    clearColor.a = 0f;
                    damageFlashImage.color = clearColor;
                }
            }

            private void OnPlayerDied()
            {
                Debug.Log("Player has died.");
                sprintInteraction?.SetSprintAllowed(false);

                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                }

                if (gameSession == null)
                {
                    Debug.LogError("Player cannot end the level because no GameSession is available.", this);
                    return;
                }

                gameSession.EndForPlayerDeath();
            }

            private void OnPlayerHealthChanged()
            {
                Debug.Log($"Player health changed: {health.CurrentHealth}/{health.MaxHealth}");
            }

            private void OnStaminaExhausted()
            {
                sprintInteraction?.SetSprintAllowed(false);
            }

            internal static bool IsPositiveFinite(float value)
            {
                return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
            }
        }
    }
}
