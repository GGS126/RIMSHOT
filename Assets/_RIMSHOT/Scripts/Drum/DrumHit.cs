namespace Rimshot
{
    public readonly struct DrumHit
    {
        public DrumHit(DrumPad pad, DrumStick stick, float speed, double dspTime)
        {
            Pad = pad;
            Instrument = pad != null ? pad.Instrument : DrumType.Unassigned;
            Stick = stick;
            Speed = speed;
            DspTime = dspTime;
        }

        public DrumPad Pad { get; }
        public DrumType Instrument { get; }
        public DrumStick Stick { get; }
        public float Speed { get; }
        public double DspTime { get; }
    }
}
