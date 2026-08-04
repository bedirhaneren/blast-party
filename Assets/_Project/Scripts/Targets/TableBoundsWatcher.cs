using UnityEngine;

namespace Game.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public class TableBoundsWatcher : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerExit(Collider other)
        {
            var target = other.GetComponent<FallOffTarget>();
            if (target != null)
                target.NotifyFellOff();
        }
    }
}
