using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace VRScavengerHunt
{
    /// <summary>
    /// Keeps the configured startup EventSystem alive and removes duplicates
    /// introduced by subsequently loaded scenes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EventSystemSingleton : MonoBehaviour
    {
        public static EventSystemSingleton Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            RemoveDuplicateEventSystems();
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RemoveDuplicateEventSystems();
        }
 
        private void RemoveDuplicateEventSystems()
        {
            #if UNITY_6000_3_OR_NEWER
            EventSystem[] systems = FindObjectsByType<EventSystem>();
            #else
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            #endif
            foreach (EventSystem system in systems)
            {
                if (system != null && system.gameObject != gameObject)
                {
                    Destroy(system.gameObject);
                }
            }
        }
    }
}
