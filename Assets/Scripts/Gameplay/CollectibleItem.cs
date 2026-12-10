#pragma warning disable IDE0047
#pragma warning disable IDE0048
using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VRScavengerHunt
{
    namespace Gameplay
    {
        /// <summary>
        /// A grabbable scene object that registers with the collectible system.
        /// </summary>
        [AddComponentMenu("VRScavengerHunt/Gameplay/Collectible Item")]
        [RequireComponent(typeof(Rigidbody))]
        [RequireComponent(typeof(Collider))]
        [RequireComponent(typeof(XRGrabInteractable))]
        [DisallowMultipleComponent]
        public class CollectibleItem : MonoBehaviour
        {
            [Header("Identity")]
            [Tooltip("Unique identifier for this collectible item.")]
            [SerializeField] private string collectibleId = "collectible_01";
            [Tooltip("Display name for this collectible item.")]
            [SerializeField] private string displayName = "Collectible";
            [Tooltip("Point value awarded for collecting this item.")]
            [SerializeField] [Min(0)] private int pointValue = 100;

            [Header("Difficulty")]
            [Tooltip("The item is excluded from the registry on these difficulties.")]
            [SerializeField] private DifficultyValue[] disabledOnDifficulties = Array.Empty<DifficultyValue>();
            [Tooltip("Deactivate this GameObject when disabled. When false, only this component and its map icon are disabled.")]
            [SerializeField] private bool hideOnDisable = true;
                    
            [Header("References")]
            [Tooltip("Reference to the current level game session.")]
            [SerializeField] private GameSession gameSession;

            [Header("Map Icon")]
            [Tooltip("Map icon shown when map hints are enabled.")]
            [SerializeField] private GameObject mapIconModel;
            [Tooltip("Select one Unity layer for map icons. Defaults to layer 6 (MapMarkers).")]
            [SerializeField] private LayerMask mapIconLayer = 1 << 6;

            [Header("Proximity Audio")]
            [SerializeField] private AudioClip proximitySound;
            [Tooltip("Maximum distance at which this item's proximity sound can play. A value of 0 uses the difficulty range.")]
            [SerializeField] [Min(0f)] private float proximityRange = 5f;
            [Tooltip("Seconds to wait before playing the proximity sound again.")]
            [SerializeField] [Min(0f)] private float proximityLoopCooldown = 1f;
            
            [Tooltip("Volume of the proximity sound.")]
            [SerializeField] [Range(0f, 1f)] private float proximityVolume = 0.7f;

            [Header("Collection Feedback")]
            [Tooltip("Sound played when the item is collected.")]
            [SerializeField] private AudioClip collectSound;
            [Tooltip("Volume of the collect sound.")]
            [SerializeField] [Range(0f, 1f)] private float collectVolume = 1f;
            [Tooltip("Seconds to leave the item attached before registering it as collected and removing it.")]
            [SerializeField] [Min(0f)] private float destroyDelay = 0.5f;
            private GameObject collectVisualEffect;

            private Rigidbody body;
            private XRGrabInteractable grabInteractable;
            private Collider[] heldColliders;
            private bool[] heldColliderStates;
            private AudioSource proximityAudioSource;
            private Transform listenerTransform;
            private float nextProximityPlayTime;
            private bool collected;
            private bool collectionPending;
            private bool bodyWasKinematic;
            private GameObject configuredMapIcon;
            private int configuredMapIconLayer = -1;

            public string CollectibleId => collectibleId; 
            public string DisplayName => displayName;
            public int PointValue => pointValue;
            public bool HintEligible => gameSession != null && gameSession.ProximityHintsEnabled && gameSession.HintsAllowed;
            public bool IsCollected => collected;
            public bool HideOnDisable => hideOnDisable;
            public float ProximityLoopCooldown => proximityLoopCooldown;
            public bool ProximityLoopEnabled => proximityLoopCooldown == 0f;
            public float ProximityRange => proximityRange;
            public float DestroyDelay => destroyDelay;
            public event Action<CollectibleItem> Collected;

            public bool IsDisabledOn(Difficulty difficulty)
            {
                return disabledOnDifficulties != null && Array.IndexOf(disabledOnDifficulties, difficulty) >= 0;
            }

            public bool IsDisabledOn(DifficultyValue difficulty)
            {
                return disabledOnDifficulties != null && Array.IndexOf(disabledOnDifficulties, difficulty) >= 0;
            }

            private bool IsDisabledOnCurrentDifficulty()
            {
                return gameSession != null && IsDisabledOn(gameSession.CurrentDifficulty.DifficultyValue);
            }

            internal bool ConfigureForCurrentDifficulty()
            {
                ResolveGameSession();
                if (!IsDisabledOnCurrentDifficulty())
                {
                    return true;
                }

                DisableMapIconForExcludedItem();
                if (hideOnDisable)
                {
                    gameObject.SetActive(false);
                }
                else
                {
                    enabled = false;
                }

                return false;
            }

            private void DisableMapIconForExcludedItem()
            {
                if (mapIconModel == null)
                {
                    return;
                }

                if (transform == mapIconModel.transform || transform.IsChildOf(mapIconModel.transform))
                {
                    Debug.LogError("The map icon for a disabled collectible must not be its GameObject or an ancestor of it.", this);
                    return;
                }

                mapIconModel.SetActive(false);
            }

            private void Awake()
            {
                body = GetComponent<Rigidbody>();
                bodyWasKinematic = body != null && body.isKinematic;
                grabInteractable = GetComponent<XRGrabInteractable>();
                ConfigureMapIconLayer();
                ValidateSetup();
            }

            private void OnValidate()
            {
                #if UNITY_EDITOR
                // SetLayer sends messages, which is disallowed during OnValidate.
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null)
                    {
                        ConfigureMapIconLayer();
                    }
                };
                #endif
            }

            private void OnEnable()
            {
                if (grabInteractable == null)
                {
                    grabInteractable = GetComponent<XRGrabInteractable>();
                }

                if (grabInteractable != null)
                {
                    grabInteractable.selectEntered.AddListener(OnSelectEntered);
                    grabInteractable.selectExited.AddListener(OnSelectExited);
                }
            }

            private void OnDisable()
            {
                if (collectionPending)
                {
                    CancelPendingCollection();
                }
                else if (!collected)
                {
                    RestoreHeldColliders();
                }

                if (grabInteractable != null)
                {
                    grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                    grabInteractable.selectExited.RemoveListener(OnSelectExited);
                }

                if (proximityAudioSource != null)
                {
                    proximityAudioSource.Stop();
                }
            }

            private void Start()
            {
                ResolveGameSession();
                if (!ConfigureForCurrentDifficulty())
                {
                    return;
                }
                if (proximitySound != null && proximityAudioSource == null)
                {
                    proximityAudioSource = gameObject.AddComponent<AudioSource>();
                    proximityAudioSource.clip = proximitySound;
                    proximityAudioSource.playOnAwake = false;
                    proximityAudioSource.loop = ProximityLoopEnabled;
                    proximityAudioSource.spatialBlend = 1f;
                    proximityAudioSource.rolloffMode = AudioRolloffMode.Linear;
                    proximityAudioSource.minDistance = 1f;
                    proximityAudioSource.maxDistance = GetEffectiveProximityRange();
                    proximityAudioSource.volume = proximityVolume;
                }

                UpdateMapIcon();
            }

            private void Update()
            {
                UpdateMapIcon();
                if (!collected)
                {
                    UpdateProximityAudio();
                }
            }

            private void ResolveGameSession()
            {
                if (gameSession == null)
                {
                    gameSession = GameSession.Instance;
                }
            }

            private void UpdateMapIcon()
            {
                if (mapIconModel != null)
                {
                    ConfigureMapIconLayer(mapIconModel);
                    bool hintsEnabled = gameSession != null && gameSession.MapHintsEnabled && gameSession.HintsAllowed;
                    mapIconModel.SetActive(hintsEnabled);
                }
            }

            private void ConfigureMapIconLayer()
            {
                ConfigureMapIconLayer(mapIconModel);
            }

            private void ConfigureMapIconLayer(GameObject icon)
            {
                if (icon == null)
                {
                    return;
                }

                int layer = GetSelectedMapIconLayer();
                if (configuredMapIcon == icon && configuredMapIconLayer == layer)
                {
                    return;
                }

                SetLayerRecursively(icon.transform, layer);
                configuredMapIcon = icon;
                configuredMapIconLayer = layer;
            }

            private int GetSelectedMapIconLayer()
            {
                int mask = mapIconLayer.value;
                for (int layer = 0; layer < 32; layer++)
                {
                    if ((mask & (1 << layer)) != 0)
                    {
                        return layer;
                    }
                }

                return 6;
            }

            private static void SetLayerRecursively(Transform target, int layer)
            {
                target.gameObject.layer = layer;
                for (int i = 0; i < target.childCount; i++)
                {
                    SetLayerRecursively(target.GetChild(i), layer);
                }
            }

            private void UpdateProximityAudio()
            {
                if (proximityAudioSource == null)
                {
                    return;
                }

                proximityAudioSource.loop = ProximityLoopEnabled;

                if (!HintEligible)
                {
                    if (proximityAudioSource.isPlaying) proximityAudioSource.Stop();
                    return;
                }

                if (listenerTransform == null && Camera.main != null)
                {
                    listenerTransform = Camera.main.transform;
                }

                if (listenerTransform == null)
                {
                    return;
                }

                float range = GetEffectiveProximityRange();
                bool inRange = (listenerTransform.position - transform.position).sqrMagnitude <= range * range;
                if (inRange && !proximityAudioSource.isPlaying && Time.time >= nextProximityPlayTime)
                {
                    proximityAudioSource.maxDistance = range;
                    proximityAudioSource.Play();
                    nextProximityPlayTime = Time.time + Mathf.Max(0f, proximityLoopCooldown);
                }
                else if (!inRange && proximityAudioSource.isPlaying)
                {
                    proximityAudioSource.Stop();
                }
            }

            private float GetEffectiveProximityRange()
            {
                if (gameSession == null)
                {
                    return Mathf.Max(0f, proximityRange);
                }

                float difficultyRange = Mathf.Max(0f, gameSession.GetHintProximityRange());
                float itemRange = Mathf.Max(0f, proximityRange);
                return itemRange > 0f ? Mathf.Min(itemRange, difficultyRange) : difficultyRange;
            }

            private void OnSelectEntered(SelectEnterEventArgs args)
            {
                if (!isActiveAndEnabled || !ConfigureForCurrentDifficulty() || collected)
                {
                    return;
                }

                DisableHeldColliders();

                if (gameSession == null || gameSession.State != SessionState.Active)
                {
                    IXRSelectInteractor interactor = args.interactorObject;
                    if (grabInteractable.interactionManager != null)
                    {
                        grabInteractable.interactionManager.SelectExit(interactor, grabInteractable);
                    }
                    else
                    {
                        RestoreHeldColliders();
                    }
                    return;
                }

                collected = true;
                if (body != null)
                {
                    #if UNITY_6000_0_OR_NEWER
                    body.linearVelocity = Vector3.zero;
                    #else
                    body.velocity = Vector3.zero;
                    #endif
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }

                if (proximityAudioSource != null) proximityAudioSource.Stop();

                collectionPending = true;
                Invoke(nameof(CompleteCollection), Mathf.Max(0f, destroyDelay));
            }

            private void CompleteCollection()
            {
                if (!collected)
                {
                    return;
                }

                if (collectionPending && (grabInteractable == null || !grabInteractable.isSelected))
                {
                    CancelPendingCollection();
                    return;
                }

                if (grabInteractable != null && grabInteractable.isSelected)
                {
                    if (grabInteractable.interactionManager == null)
                    {
                        Debug.LogError("Cannot complete collection while the selected item has no interaction manager.", this);
                        CancelPendingCollection();
                        return;
                    }

                    collectionPending = false;
                    grabInteractable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grabInteractable);
                }

                collectionPending = false;
                if (grabInteractable != null)
                {
                    grabInteractable.enabled = false;
                }

                if (collectVisualEffect != null)
                {
                    Instantiate(collectVisualEffect, transform.position, transform.rotation);
                }

                if (collectSound != null)
                {
                    AudioSource.PlayClipAtPoint(collectSound, transform.position, collectVolume);
                }

                Collected?.Invoke(this);
                Destroy(gameObject);
            }

            private void OnSelectExited(SelectExitEventArgs args)
            {
                if (collectionPending)
                {
                    if (grabInteractable != null && grabInteractable.isSelected)
                    {
                        return;
                    }

                    CancelPendingCollection();
                    return;
                }

                if (!collected)
                {
                    if (grabInteractable == null || !grabInteractable.isSelected)
                    {
                        RestoreHeldColliders();
                    }
                }
            }

            private void CancelPendingCollection()
            {
                CancelInvoke(nameof(CompleteCollection));
                collectionPending = false;
                collected = false;

                if (body != null)
                {
                    body.isKinematic = bodyWasKinematic;
                }

                RestoreHeldColliders();
            }

            private void DisableHeldColliders()
            {
                if (heldColliders != null)
                {
                    return;
                }

                heldColliders = GetComponentsInChildren<Collider>(true);
                heldColliderStates = new bool[heldColliders.Length];
                for (int i = 0; i < heldColliders.Length; i++)
                {
                    heldColliderStates[i] = heldColliders[i].enabled;
                    heldColliders[i].enabled = false;
                }
            }

            private void RestoreHeldColliders()
            {
                if (heldColliders == null)
                {
                    return;
                }

                for (int i = 0; i < heldColliders.Length; i++)
                {
                    if (heldColliders[i] != null)
                    {
                        heldColliders[i].enabled = heldColliderStates[i];
                    }
                }

                heldColliders = null;
                heldColliderStates = null;
            }

            private void ValidateSetup()
            {
                bool hasCollider = false;
                foreach (Collider itemCollider in GetComponentsInChildren<Collider>(true))
                {
                    if (itemCollider.enabled && itemCollider.gameObject.activeInHierarchy)
                    {
                        hasCollider = true;
                        break;
                    }
                }

                if (!hasCollider)
                {
                    Debug.LogError($"Collectible '{name}' requires an enabled Collider on itself or a child.", this);
                }

                bool hasVisibleModel = false;
                foreach (Renderer modelRenderer in GetComponentsInChildren<Renderer>(true))
                {
                    if (modelRenderer.enabled && modelRenderer.sharedMaterials.Length > 0)
                    {
                        hasVisibleModel = true;
                        break;
                    }
                }

                if (!hasVisibleModel)
                {
                    Debug.LogWarning($"Collectible '{name}' has no enabled Renderer with materials. Add a model as a child object.", this);
                }
            }
        }
    }
}
