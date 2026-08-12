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
            // Any target, not just the ones that clear by falling: a breakable jar knocked off
            // the table without being struck used to survive on the floor and hold the level open.
            var target = other.GetComponent<TargetBase>();
            if (target != null)
                target.NotifyFellOff();
        }
    }
}
