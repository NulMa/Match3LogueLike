namespace Match3.Board
{
    public class ComboTracker
    {
        public const int FEVER_THRESHOLD = 5;

        public int ComboCount { get; private set; }
        public bool IsFever => ComboCount >= FEVER_THRESHOLD;

        public void OnMatchResolved()
        {
            ComboCount++;
        }

        public void Reset()
        {
            ComboCount = 0;
        }
    }
}
