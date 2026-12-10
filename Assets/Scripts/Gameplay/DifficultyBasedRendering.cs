#pragma warning disable IDE0047
#pragma warning disable IDE0048
using System;
using UnityEngine;
using UnityEngine.XR;

namespace VRScavengerHunt
{   
    /// <summary>
    /// Contains gameplay-related classes for the VRScavengerHunt namespace.
    /// </summary>
    namespace Gameplay
    {
        /// <summary>
        /// Controls the rendering of a GameObject based on the current game difficulty.
        /// Disables or enables the GameObject according to the specified difficulty settings.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Gameplay/Difficulty Based Rendering")]
        [DisallowMultipleComponent]
        public class DifficultyBasedRendering : MonoBehaviour 
        {
            [Header("Options")]
            [Tooltip("List of difficulties for which this GameObject should be disabled.")]
            [SerializeField] private DifficultyValue[] disabledDifficulties =
            {
                DifficultyValue.Medium,
                DifficultyValue.Hard
            };

            [Header("References")]
            [Tooltip("Reference to the current game session.")]
            [SerializeField] private GameSession gameSession = null; 

            private void TryConfigureRendering()
            {
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                    if (gameSession == null)
                    {
                        Debug.LogError("DifficultyBasedRendering requires an active GameSession.", this);
                        return;
                    }
                }

                if (disabledDifficulties == null || disabledDifficulties.Length == 0)
                {
                    Debug.Log($"No difficulties are defined for this {gameObject.name}. Leaving as is.", this);
                    return;
                }
                else if (Array.Exists(disabledDifficulties, difficulty => difficulty == Difficulty.All) == true)
                {
                    gameObject.SetActive(false);
                    Debug.Log($"Difficulty.All is defined for this {gameObject.name}, disabling it.", this);
                    return;
                }
                else if (Array.Exists(disabledDifficulties, difficulty => difficulty == Difficulty.None) == true)
                {
                    gameObject.SetActive(true);
                    Debug.Log($"Difficulty.None is defined for this {gameObject.name}, enabling it.", this);
                    return;
                }
                else if (Array.Exists(disabledDifficulties, difficulty => difficulty == gameSession.CurrentDifficulty) == true)
                {
                    gameObject.SetActive(false);
                    Debug.Log($"Current difficulty {gameSession.CurrentDifficulty} is defined for this {gameObject.name}, disabling it.", this);
                    return;
                }
                else if (Array.Exists(disabledDifficulties, difficulty => difficulty == Difficulty.Error) == true)
                {
                    gameObject.SetActive(false);
                    Debug.Log($"Difficulty.Error is defined for this {gameObject.name} for some reason, disabling it to be safe.", this);
                    return;
                }
                else
                {
                    Debug.Log($"Current difficulty {gameSession.CurrentDifficulty} is not explicitly defined for this {gameObject.name}, leaving it as is.", this);
                    return;
                }
            }
            private void Start()
            {
                TryConfigureRendering();
            }

            private void Awake()
            {
                TryConfigureRendering();
            }
        }
    }
} 
