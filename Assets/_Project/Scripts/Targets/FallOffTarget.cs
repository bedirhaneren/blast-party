namespace Game.Gameplay
{
    public class FallOffTarget : TargetBase
    {
        public void NotifyFellOff()
        {
            MarkCleared();
        }
    }
}
