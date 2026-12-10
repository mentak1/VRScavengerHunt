using UnityEngine;

namespace VRScavengerHunt
{
    namespace Gameplay
    {
        [DisallowMultipleComponent]
        [RequireComponent(typeof(BoxCollider))]
        [AddComponentMenu("VRScavengerHunt/Gameplay/Swipecard Lock")]
        public class SwipecardLock : MonoBehaviour
        {
            [Tooltip("Door unlocked by this lock.")]
            [SerializeField] private Door lockedDoor;
            [Tooltip("The specific card that unlocks this door.")]
            [SerializeField] private Swipecard swipeCard;
            [Tooltip("Only accept the card while it is held by the player.")]
            [SerializeField] private bool requireCardHeld = true;
            public bool RequireCardHeld => requireCardHeld;
            public Door LockedDoor => lockedDoor;
            public Swipecard SwipeCard => swipeCard;

            private void Reset()
            {
                GetComponent<BoxCollider>().isTrigger = true;
            }

            private void Awake()
            {
                GetComponent<BoxCollider>().isTrigger = true;

                if (lockedDoor == null || swipeCard == null)
                {
                    Debug.LogError("Swipecard lock requires a door and a swipecard.", this);
                    enabled = false;
                }
            }

            private void OnTriggerEnter(Collider other)
            {
                TryUnlock(other);
            }

            private void OnTriggerStay(Collider other)
            {
                TryUnlock(other);
            }

            private void TryUnlock(Collider other)
            {
                Swipecard card = other.GetComponentInParent<Swipecard>();
                if (card == swipeCard && card != null && card.isActiveAndEnabled &&
                    (!requireCardHeld || card.IsHeld))
                {
                    lockedDoor.Unlock();
                }
            }
        }
    }
}
