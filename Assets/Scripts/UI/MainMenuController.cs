using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using System.Collections;
using System.Collections.Generic;

namespace VRScavengerHunt
{
    namespace UI
    {
        /// <summary>
        /// Controls the main menu UI, allowing the player to select levels and difficulty settings.
        /// </summary>  \
        [AddComponentMenu("VRScavengerHunt/UI/Main Menu Controller")]
        [DisallowMultipleComponent]
        public class MainMenuController : MonoBehaviour
        {
            public static MainMenuController Instance { get; private set; }

            [SerializeField] private LevelDefinition[] levels; // Array of available levels.
            [SerializeField] private DifficultyValue selectedDifficulty = DifficultyValue.Easy; // Currently selected difficulty level.

            private Button[] difficultyButtons; // Array of buttons for selecting difficulty levels.
            private DifficultyValue[] difficultyOptions; // Playable difficulty values shown in the menu.
            private Button[] levelButtons; // Array of buttons for selecting levels.
            private TMP_Text selectedLevelText; // Text element displaying the currently selected level.
            private Button startButton; // Button to start the selected level.
            private int selectedLevelIndex; // Index of the currently selected level.
            private GameObject mainMenuObject;
            private GameObject loadingScreen;
            private RectTransform loadingProgressFill;
            private TMP_Text loadingStatusText;
            private bool isLoading;

            private static readonly Color BackgroundColor = new(0.035f, 0.075f, 0.08f, 0.97f); // Background color of the main menu canvas.
            private static readonly Color ButtonColor = new(0.09f, 0.16f, 0.16f, 1f); // Color of the buttons in the main menu.
            private static readonly Color SelectedColor = new(0.2f, 0.72f, 0.58f, 1f); // Color of the selected button or text.
            private static readonly Color TextColor = new(0.9f, 0.97f, 0.92f, 1f); // Color of the text elements in the main menu.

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
                BuildMenu();
            }

            private void BuildMenu()
            {
                GameObject canvasObject = new("Main Menu Canvas", typeof(RectTransform), typeof(Canvas));
                Canvas canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

                RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
                canvasRect.sizeDelta = new Vector2(1100f, 850f);
                canvasRect.localScale = new Vector3(-0.001f, 0.001f, 0.001f);

                Camera menuCamera = Camera.main;
                if (menuCamera != null)
                {
                    Transform cameraTransform = menuCamera.transform;
                    canvasRect.position = cameraTransform.position + cameraTransform.forward * 2f - cameraTransform.up * 0.08f;
                    canvasRect.rotation = Quaternion.LookRotation(-cameraTransform.forward, cameraTransform.up);
                }
                else
                {
                    canvasRect.position = transform.position + transform.forward * 2f;
                    canvasRect.rotation = Quaternion.LookRotation(-transform.forward, Vector3.up);
                }

                Image backdrop = canvasObject.AddComponent<Image>();
                backdrop.color = BackgroundColor;
                backdrop.raycastTarget = false;

                mainMenuObject = new("Main Menu", typeof(RectTransform));
                RectTransform mainMenu = mainMenuObject.GetComponent<RectTransform>();
                mainMenu.SetParent(canvasRect, false);
                mainMenu.sizeDelta = canvasRect.sizeDelta;

                GameObject controlsObject = new("Controls Screen", typeof(RectTransform));
                RectTransform controlsScreen = controlsObject.GetComponent<RectTransform>();
                controlsScreen.SetParent(canvasRect, false);
                controlsScreen.sizeDelta = canvasRect.sizeDelta;
                controlsObject.SetActive(false);

                CreateText(mainMenu, "MENTA PROJECT", new Vector2(0f, 340f), new Vector2(900f, 100f), 72f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);
                CreateText(mainMenu, "VR SCAVENGER HUNT", new Vector2(0f, 286f), new Vector2(700f, 42f), 24f, SelectedColor, TextAlignmentOptions.Center, FontStyles.Bold);
                CreateText(mainMenu, "CHOOSE A LEVEL", new Vector2(0f, 220f), new Vector2(700f, 44f), 28f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);

                CreateLevelList(mainMenu);

                CreateText(mainMenu, "DIFFICULTY", new Vector2(0f, -103f), new Vector2(700f, 42f), 25f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);
                CreateDifficultyButtons(mainMenu);

                selectedLevelText = CreateText(mainMenu, string.Empty, new Vector2(0f, -222f), new Vector2(800f, 38f), 20f, TextColor, TextAlignmentOptions.Center);
                startButton = CreateButton(mainMenu, "START LEVEL", new Vector2(-230f, -320f), new Vector2(440f, 84f), StartSelectedLevel);
                CreateButton(mainMenu, "CONTROLS", new Vector2(230f, -320f), new Vector2(440f, 84f), () =>
                {
                    mainMenuObject.SetActive(false);
                    controlsObject.SetActive(true);
                });

                CreateControlsScreen(controlsScreen, mainMenuObject);
                CreateLoadingScreen(canvasRect);
                RefreshSelection();
            }

            private void CreateLoadingScreen(RectTransform canvasRect)
            {
                loadingScreen = new GameObject("Loading Screen", typeof(RectTransform));
                RectTransform screen = loadingScreen.GetComponent<RectTransform>();
                screen.SetParent(canvasRect, false);
                screen.sizeDelta = canvasRect.sizeDelta;

                CreateText(screen, "LOADING LEVEL", new Vector2(0f, 100f), new Vector2(900f, 100f), 60f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);
                loadingStatusText = CreateText(screen, "LOADING... 0%", new Vector2(0f, -75f), new Vector2(800f, 50f), 28f, TextColor, TextAlignmentOptions.Center);

                GameObject barObject = new("Progress Bar", typeof(RectTransform), typeof(Image));
                RectTransform bar = barObject.GetComponent<RectTransform>();
                bar.SetParent(screen, false);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(760f, 32f);
                barObject.GetComponent<Image>().color = ButtonColor;

                GameObject fillObject = new("Progress Fill", typeof(RectTransform), typeof(Image));
                loadingProgressFill = fillObject.GetComponent<RectTransform>();
                loadingProgressFill.SetParent(bar, false);
                loadingProgressFill.anchorMin = Vector2.zero;
                loadingProgressFill.anchorMax = new Vector2(0f, 1f);
                loadingProgressFill.offsetMin = Vector2.zero;
                loadingProgressFill.offsetMax = Vector2.zero;
                fillObject.GetComponent<Image>().color = SelectedColor;
                loadingScreen.SetActive(false);
            }

            private void CreateControlsScreen(RectTransform controlsScreen, GameObject mainMenuObject)
            {
                CreateText(controlsScreen, "CONTROLS", new Vector2(0f, 325f), new Vector2(900f, 90f), 60f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);
                CreateText(controlsScreen, "VR CONTROLLERS", new Vector2(0f, 265f), new Vector2(800f, 40f), 24f, SelectedColor, TextAlignmentOptions.Center, FontStyles.Bold);

                string controls =
                    "Thumbsticks  -  Move and turn\n" +
                    "Left thumbstick click  -  Toggle sprint\n" +
                    "Left primary button  -  Pause / resume\n" +
                    "Left secondary button  -  Show / hide map\n" +
                    "Right secondary button  -  Show / hide item list\n" +
                    "Grip  -  Grab items; hold collectibles to collect\n" +
                    "Trigger  -  Select UI / activate held items";
                CreateText(controlsScreen, controls, new Vector2(0f, 5f), new Vector2(900f, 440f), 28f, TextColor, TextAlignmentOptions.MidlineLeft);

                CreateButton(controlsScreen, "BACK TO MENU", new Vector2(0f, -320f), new Vector2(440f, 84f), () =>
                {
                    controlsScreen.gameObject.SetActive(false);
                    mainMenuObject.SetActive(true);
                });
            }

            private void CreateLevelList(RectTransform canvasRect)
            {
                GameObject viewportObject = new("Level Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
                RectTransform viewport = viewportObject.GetComponent<RectTransform>();
                viewport.SetParent(canvasRect, false);
                viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.5f);
                viewport.pivot = new Vector2(0.5f, 0.5f);
                viewport.anchoredPosition = new Vector2(0f, 61f);
                viewport.sizeDelta = new Vector2(760f, 260f);

                Image viewportImage = viewportObject.GetComponent<Image>();
                viewportImage.color = new Color(0.07f, 0.12f, 0.13f, 1f);

                GameObject contentObject = new("Level List", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                RectTransform content = contentObject.GetComponent<RectTransform>();
                content.SetParent(viewport, false);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(0f, 0f);

                VerticalLayoutGroup layout = contentObject.GetComponent<VerticalLayoutGroup>();
                layout.spacing = 10f;
                layout.padding = new RectOffset(12, 12, 12, 12);
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                ScrollRect scrollRect = viewportObject.GetComponent<ScrollRect>();
                scrollRect.viewport = viewport;
                scrollRect.content = content;
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = ScrollRect.MovementType.Clamped;
                scrollRect.scrollSensitivity = 35f;

                int levelCount = levels == null ? 0 : levels.Length;
                levelButtons = new Button[levelCount];
                for (int index = 0; index < levelCount; index++)
                {
                    int capturedIndex = index;
                    LevelDefinition level = levels[index];
                    string label = level == null || string.IsNullOrWhiteSpace(level.DisplayName) ? $"Level {index + 1}" : level.DisplayName;
                    Button button = CreateButton(content, label, Vector2.zero, new Vector2(0f, 72f), () => SelectLevel(capturedIndex));
                    button.interactable = level != null;
                    LayoutElement layoutElement = button.gameObject.AddComponent<LayoutElement>();
                    layoutElement.preferredHeight = 72f;
                    levelButtons[index] = button;
                }
            }

            private void CreateDifficultyButtons(RectTransform canvasRect)
            {
                List<DifficultyValue> difficulties = new List<DifficultyValue>();
                
                foreach (DifficultyValue d in Enum.GetValues(typeof(DifficultyValue)))
                {
                    if (d == DifficultyValue.All || d == DifficultyValue.None || d == DifficultyValue.Error)
                    {
                        continue; // Skip invalid difficulties used for control or error handling
                    }
                    else
                    {
                        difficulties.Add(d); // Keep valid difficulties
                    }
                }
        
                difficultyOptions = difficulties.ToArray();
                difficultyButtons = new Button[difficulties.Count];
                float buttonWidth = 174f;
                float gap = 16f;
                float startX = -((buttonWidth * difficulties.Count) + (gap * (difficulties.Count - 1))) / 2f + buttonWidth / 2f;

                for (int index = 0; index < difficulties.Count; index++)
                {
                    DifficultyValue difficulty = difficulties[index];
                    float x = startX + index * (buttonWidth + gap);
                    difficultyButtons[index] = CreateButton(canvasRect, difficulty.ToString().ToUpperInvariant(), new Vector2(x, -164f), new Vector2(buttonWidth, 66f), () => SelectDifficulty(difficulty));
                }
            }

            private Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
            {
                GameObject buttonObject = new(label, typeof(RectTransform), typeof(Image), typeof(Button));
                RectTransform rect = buttonObject.GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position;
                rect.sizeDelta = size;

                Image image = buttonObject.GetComponent<Image>();
                image.color = ButtonColor;
                Button button = buttonObject.GetComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(onClick);

                ColorBlock colors = button.colors;
                colors.normalColor = ButtonColor;
                colors.highlightedColor = new Color(0.14f, 0.28f, 0.25f, 1f);
                colors.pressedColor = new Color(0.12f, 0.52f, 0.42f, 1f);
                colors.selectedColor = colors.highlightedColor;
                button.colors = colors;

                TMP_Text text = CreateText(rect, label, Vector2.zero, Vector2.zero, 24f, TextColor, TextAlignmentOptions.Center, FontStyles.Bold);
                RectTransform textRect = text.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(12f, 4f);
                textRect.offsetMax = new Vector2(-12f, -4f);
                return button;
            }

            private TMP_Text CreateText(Transform parent, string value, Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
            {
                GameObject textObject = new("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                RectTransform rect = textObject.GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position;
                rect.sizeDelta = size;

                TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
                text.font = TMP_Settings.defaultFontAsset;
                text.text = value;
                text.fontSize = fontSize;
                text.fontStyle = style;
                text.color = color;
                text.alignment = alignment;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.raycastTarget = false;
                return text;
            }

            private void SelectLevel(int index)
            {
                selectedLevelIndex = index;
                RefreshSelection();
            }

            private void SelectDifficulty(DifficultyValue difficulty)
            {
                selectedDifficulty = difficulty;
                RefreshSelection();
            }

            private void RefreshSelection()
            {
                for (int index = 0; index < difficultyButtons.Length; index++)
                    difficultyButtons[index].targetGraphic.color = difficultyOptions[index] == selectedDifficulty ? SelectedColor : ButtonColor;

                bool hasLevel = GetSelectedLevel() != null;
                for (int index = 0; index < levelButtons.Length; index++)
                {
                    levelButtons[index].targetGraphic.color = index == selectedLevelIndex ? SelectedColor : ButtonColor;
                    levelButtons[index].interactable = levels[index] != null;
                }

                if (hasLevel)
                {
                    LevelDefinition level = GetSelectedLevel();
                    string name = string.IsNullOrWhiteSpace(level.DisplayName) ? $"Level {selectedLevelIndex + 1}" : level.DisplayName;
                    selectedLevelText.text = string.IsNullOrWhiteSpace(level.ThemeDescription) ? name : $"{name}  |  {level.ThemeDescription}";
                }
                else
                {
                    selectedLevelText.text = "Add levels to this menu in the Inspector.";
                }

                startButton.interactable = hasLevel && !string.IsNullOrWhiteSpace(GetSelectedLevel().SceneName);
            }

            private void StartSelectedLevel()
            {
                if (isLoading) return;

                LevelDefinition level = GetSelectedLevel();
                if (level == null) return;

                string sceneName = level.SceneName;
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    Debug.LogError($"Scene '{sceneName}' is not included in Build Settings.");
                    selectedLevelText.text = "Could not load level. Please try again.";
                    return;
                }

                isLoading = true;
                loadingProgressFill.anchorMax = new Vector2(0f, 1f);
                loadingStatusText.text = "LOADING... 0%";
                mainMenuObject.SetActive(false);
                loadingScreen.SetActive(true);
                StartCoroutine(LoadSelectedLevel(sceneName, level));
            }

            private IEnumerator LoadSelectedLevel(string sceneName, LevelDefinition level)
            {
                // Render the loading screen before starting potentially expensive scene loading.
                yield return null;

                AsyncOperation operation;
                try
                {
                    operation = SceneManager.LoadSceneAsync(sceneName);
                }
                catch (ArgumentException exception)
                {
                    Debug.LogException(exception, this);
                    RestoreMenuAfterLoadingFailure();
                    yield break;
                }
                catch (UnityException exception)
                {
                    Debug.LogException(exception, this);
                    RestoreMenuAfterLoadingFailure();
                    yield break;
                }

                if (operation == null)
                {
                    Debug.LogError($"Failed to start loading scene '{sceneName}'.", this);
                    RestoreMenuAfterLoadingFailure();
                    yield break;
                }

                GameSession.SetNextLevelDifficulty(selectedDifficulty);
                GameSession.SetNextLevelDefinition(level);

                while (!operation.isDone)
                {
                    float progress = Mathf.Clamp01(operation.progress);
                    loadingProgressFill.anchorMax = new Vector2(progress, 1f);
                    loadingStatusText.text = progress >= 0.9f
                        ? "FINALIZING LEVEL..."
                        : $"LOADING... {Mathf.FloorToInt(progress * 100f)}%";
                    yield return null;
                }
            }

            private void RestoreMenuAfterLoadingFailure()
            {
                isLoading = false;
                loadingScreen.SetActive(false);
                mainMenuObject.SetActive(true);
                selectedLevelText.text = "Could not load level. Please try again.";
            }
    
            private LevelDefinition GetSelectedLevel()
            {
                if (levels == null || selectedLevelIndex < 0 || selectedLevelIndex >= levels.Length) return null;
                return levels[selectedLevelIndex];
            }
        }
    }
}
