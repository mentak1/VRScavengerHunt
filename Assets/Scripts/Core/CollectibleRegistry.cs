using System;
using System.Collections.Generic;
using UnityEngine;

using VRScavengerHunt.Gameplay;
namespace VRScavengerHunt
{
    /// <summary>
    /// Represents the status of a collectible item in the registry.
    /// </summary>
    public readonly struct CollectibleStatus
    {
        public string CollectibleId { get; } // The unique identifier for the collectible item.
        public string DisplayName { get; } // The display name of the collectible item.
        public bool IsFound { get; } // Indicates if the collectible has been found.

        // Initializes a new instance of the CollectibleStatus struct with the specified collectible ID, display name, and found status.
        public CollectibleStatus(string collectibleId, string displayName, bool isFound)
        {
            CollectibleId = collectibleId; // The unique identifier for the collectible item.
            DisplayName = displayName; // The display name of the collectible item.
            IsFound = isFound; // Indicates if the collectible has been found.
        }
    }

    /// <summary>
    /// Manages the registry of collectible items in the VR scavenger hunt game.
    /// </summary>
    [AddComponentMenu("VRScavengerHunt/Game Systems/Collectible Registry")]
    [DisallowMultipleComponent]
    public class CollectibleRegistry : MonoBehaviour
    {
        private GameSession gameSession => GameSession.Instance; // Reference to the current game session (auto-found if empty).
        public static CollectibleRegistry Instance { get; private set; }

        private readonly List<CollectibleItem> collectibles = new(); // The list of all registered collectible items.
        private readonly List<CollectibleStatus> collectibleStatuses = new(); // The list of statuses corresponding to the registered collectible items.

        public int TotalCount => collectibles.Count; // The total number of registered collectible items.
        public int CollectedCount { get; private set; } // The number of collectible items that have been collected.
        public int RemainingCount => Mathf.Max(0, TotalCount - CollectedCount); // The number of collectible items that have not yet been collected.
        public IReadOnlyList<CollectibleStatus> CollectibleStatuses => collectibleStatuses; // The list of statuses corresponding to the registered collectible items.

        public event Action<CollectibleItem> CollectibleCollected; // Event triggered when a collectible item is collected.
        public event Action<int, int> CollectionProgressChanged; // Event triggered when the collection progress changes.
        public event Action AllCollectiblesCollected; // Event triggered when all collectible items have been collected.

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            foreach (CollectibleItem item in collectibles)
            {
                if (item != null) 
                {
                    item.Collected -= HandleCollected;
                }
            }
            if (Instance != null && Instance == this)
            {
                Instance = null;
            }
        }

        // Runs in Start so GameSession.Awake has already applied the chosen difficulty.
        private void Start()
        {
            if (gameSession == null)
            {
                Debug.LogError("CollectibleRegistry requires an active GameSession.", this);
                return;
            }

            #if UNITY_6000_0_OR_NEWER
            CollectibleItem[] foundCollectibles = FindObjectsByType<CollectibleItem>(FindObjectsInactive.Exclude);
            #elif UNITY_2023_1_OR_NEWER
            CollectibleItem[] foundCollectibles = FindObjectsByType<CollectibleItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            #else
            CollectibleItem[] foundCollectibles = FindObjectsOfType<CollectibleItem>();
            #endif
            foreach (CollectibleItem item in foundCollectibles)
            {
                if (!item.ConfigureForCurrentDifficulty())
                {
                    continue;
                }
                Register(item);
            }

            // The HUD can run Start before this registry finishes its initial scan.
            // Publish the completed count so it refreshes regardless of Start order.
            CollectionProgressChanged?.Invoke(CollectedCount, TotalCount);
        }

        public void Register(CollectibleItem item)
        {
            if (item == null || collectibles.Contains(item)) 
            {
                return;
            }
            collectibles.Add(item);
            collectibleStatuses.Add(new CollectibleStatus(item.CollectibleId, item.DisplayName, item.IsCollected));
            item.Collected += HandleCollected;
        }

        public IReadOnlyList<CollectibleItem> GetUncollectedHintEligibleItems()
        {
            List<CollectibleItem> items = new();
            foreach (CollectibleItem item in collectibles)
            {
                if (item != null && !item.IsCollected && item.HintEligible) 
                {
                    items.Add(item);
                }
            }
            return items;
        } 
        
        private void HandleCollected(CollectibleItem item)
        {
            CollectedCount++;
            int index = collectibles.IndexOf(item);
            if (index >= 0)
            {
                CollectibleStatus status = collectibleStatuses[index];
                collectibleStatuses[index] = new CollectibleStatus(status.CollectibleId, status.DisplayName, true);
            }

            CollectibleCollected?.Invoke(item);
            CollectionProgressChanged?.Invoke(CollectedCount, TotalCount);
            if (CollectedCount >= TotalCount) 
            {
                AllCollectiblesCollected?.Invoke();
            }
        }
    }
}
