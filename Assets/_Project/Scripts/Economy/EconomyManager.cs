using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class EconomyManager : MonoBehaviour
    {
        [SerializeField] int coinsPerStar = 100;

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

        public bool TrySpend(int amount)
        {
            if (amount < 0) return false;
            var progression = ServiceLocator.Get<ProgressionManager>();
            if (progression.Data.coins < amount) return false;

            progression.Data.coins -= amount;
            progression.Save();
            return true;
        }
    }
}
