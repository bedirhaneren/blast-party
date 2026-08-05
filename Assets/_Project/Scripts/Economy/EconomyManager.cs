using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class EconomyManager : MonoBehaviour
    {
        [SerializeField] int coinsPerStar = 10;

        void Awake()
        {
            ServiceLocator.Register(this);
        }

        public int Coins => ServiceLocator.Get<ProgressionManager>().Data.coins;

        public int AwardForStars(int stars)
        {
            int amount = stars * coinsPerStar;
            var progression = ServiceLocator.Get<ProgressionManager>();
            progression.Data.coins += amount;
            progression.Save();
            return amount;
        }
    }
}
