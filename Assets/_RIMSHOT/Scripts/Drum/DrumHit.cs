namespace Rimshot
{
    public readonly struct DrumHit
    {
        public DrumHit(DrumPad pad, DrumStick stick, float speed, double dspTime)
        {
            Pad = pad;
            Stick = stick;
            Speed = speed;
            DspTime = dspTime;
        }

        public DrumPad Pad { get; }
        public DrumStick Stick { get; }
        public float Speed { get; }
        public double DspTime { get; }
    }
}
