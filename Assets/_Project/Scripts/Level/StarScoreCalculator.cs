namespace Game.Gameplay
{
    public static class StarScoreCalculator
    {
        public static int Calculate(int remainingShots, int[] starThresholds)
        {
            if (starThresholds == null) return 0;

            int stars = 0;
            for (int i = 0; i < starThresholds.Length; i++)
            {
                if (remainingShots >= starThresholds[i])
                    stars = i + 1;
            }
            return stars;
        }
    }
}
