using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VRScavengerHunt
{
    namespace UI
    {
        /// <summary>
        /// Builds and shows a world-space results panel in front of the player when the level ends.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/UI/Results Screen")]
        public class ResultsScreen : MonoBehaviour
        {
            private const string MainMenuSceneName = "Menu";
            private const float PanelDistance = 0.6f;
            private static readonly Vector3 PanelScale = Vector3.one * 0.00055f;
            private GameSession gameSession;
            private GameObject panel;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
            private static void Bootstrap()
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            private static void HandleSceneLoaded(Scene _, LoadSceneMode __)
            {
                if (GameSession.Instance != null && FindAnyObjectByType<ResultsScreen>() == null)
                {
                    new GameObject("ResultsScreen").AddComponent<ResultsScreen>();
                }
            }

            private void Start()
            {
                
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                    if (gameSession == null)
                    {
                        Debug.LogError("ResultsScreen requires an active GameSession.", this);
                        return;
                    }
                }
                gameSession.StateChanged += HandleStateChanged;
                HandleStateChanged(gameSession.State);
            }

            private void OnDestroy()
            {
                if (gameSession != null)
                {
                    gameSession.StateChanged -= HandleStateChanged;
                }
            }

            private void HandleStateChanged(SessionState state)
            {
                if ((state == SessionState.Won || state == SessionState.TimeExpired || state == SessionState.Lost) && panel == null)
                {
                    BuildPanel(state);
                }
            }

            private void BuildPanel(SessionState state)
            {
                TimerManager timer = TimerManager.Instance;
                ScoreManager score = ScoreManager.Instance;
                CollectibleRegistry registry = CollectibleRegistry.Instance;

                string timeLine;
                if (timer != null && timer.HasTimer)
                {
                    float used = Mathf.Clamp(timer.TotalSeconds - timer.RemainingSeconds, 0f, timer.TotalSeconds);
                    timeLine = $"Time: {Format(used)} / {Format(timer.TotalSeconds)}";
                }
                else
                {
                    timeLine = "Time: No limit";
                }

                StringBuilder collected = new();
                if (registry != null)
                {
                    foreach (CollectibleStatus status in registry.CollectibleStatuses)
                    {
                        if (status.IsFound)
                        {
                            collected.AppendLine($"- {status.DisplayName}");
                        }
                    }
                }
                if (collected.Length == 0)
                {
                    collected.Append("None");
                }

                string title = state switch
                {
                    SessionState.Won => "Level Complete!",
                    SessionState.Lost => "You Died!",
                    _ => "Time's Up!"
                };
                int scoreValue = score != null ? score.FinalScore : 0;
                int found = registry != null ? registry.CollectedCount : 0;
                int total = registry != null ? registry.TotalCount : 0;

                Camera cam = Camera.main;
                if (cam == null)
                {
                    gameSession.SetState(SessionState.Error);
                    Debug.LogError("ResultsScreen requires an active main camera.", this);
                    return;
                }

                panel = new GameObject("ResultsCanvas", typeof(RectTransform));
                Canvas canvas = panel.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                canvas.overrideSorting = true;
                canvas.sortingOrder = int.MaxValue;

                panel.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
                panel.AddComponent<GraphicRaycaster>();
                panel.AddComponent<TrackedDeviceGraphicRaycaster>();

                RectTransform rect = panel.GetComponent<RectTransform>();
                rect.SetParent(cam.transform, false);
                rect.localPosition = new Vector3(0f, 0f, PanelDistance);
                rect.localRotation = Quaternion.identity;
                rect.sizeDelta = new Vector2(800f, 900f);
                rect.localScale = PanelScale;

                Image background = new GameObject("Background", typeof(RectTransform)).AddComponent<Image>();
                background.transform.SetParent(panel.transform, false);
                background.color = new Color(0.05f, 0.07f, 0.12f, 0.92f);
                Stretch(background.rectTransform);

                CreateText("Title", title, 64, FontStyles.Bold, new Vector2(0f, 380f), new Vector2(760f, 100f));
                CreateText("Time", timeLine, 44, FontStyles.Normal, new Vector2(0f, 290f), new Vector2(760f, 70f));
                CreateText("Score", $"Score: {scoreValue:N0}", 44, FontStyles.Normal, new Vector2(0f, 220f), new Vector2(760f, 70f));
                CreateText("CollectedHeader", $"Collected ({found} / {total})", 40, FontStyles.Bold, new Vector2(0f, 140f), new Vector2(760f, 60f));
                TMP_Text list = CreateText("CollectedList", collected.ToString(), 32, FontStyles.Normal, new Vector2(0f, -50f), new Vector2(700f, 320f));
                list.alignment = TextAlignmentOptions.Top;
                list.enableAutoSizing = true;
                list.fontSizeMin = 18f;
                list.fontSizeMax = 32f;

                CreateMenuButton(new Vector2(0f, -360f));
            }

            private void CreateMenuButton(Vector2 position)
            {
                GameObject buttonObject = new("MenuButton", typeof(RectTransform));
                buttonObject.transform.SetParent(panel.transform, false);
                Image image = buttonObject.AddComponent<Image>();
                image.color = new Color(0.2f, 0.5f, 0.9f, 1f);
                Button button = buttonObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(ReturnToMenu);

                RectTransform rt = buttonObject.GetComponent<RectTransform>();
                rt.anchoredPosition = position;
                rt.sizeDelta = new Vector2(420f, 110f);

                TMP_Text label = CreateText("Label", "Return to Menu", 44, FontStyles.Bold, Vector2.zero, rt.sizeDelta);
                label.transform.SetParent(buttonObject.transform, false);
                label.raycastTarget = false;
            }

            private void ReturnToMenu()
            {
                if (gameSession != null)
                {
                    gameSession.ReturnToMainMenu(MainMenuSceneName);
                }
                else
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(MainMenuSceneName);
                }
            }

            private TMP_Text CreateText(string name, string content, float size, FontStyles style, Vector2 position, Vector2 dimensions)
            {
                GameObject go = new(name, typeof(RectTransform));
                go.transform.SetParent(panel.transform, false);
                TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
                text.text = content;
                text.fontSize = size;
                text.fontStyle = style;
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.white;
                text.raycastTarget = false;
                RectTransform rt = text.rectTransform;
                rt.anchoredPosition = position;
                rt.sizeDelta = dimensions;
                return text;
            }

            private static void Stretch(RectTransform rt)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            private static string Format(float seconds)
            {
                TimeSpan t = TimeSpan.FromSeconds(Mathf.CeilToInt(seconds));
                return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
            }
        }
    }
}
