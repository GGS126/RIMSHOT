using UnityEngine;

namespace Rimshot
{
    public readonly struct DrumHit
    {
        public DrumHit(DrumPad pad, DrumStick stick, float speed, double dspTime,
            Vector3? position = null, DrumHand buttonHand = DrumHand.None)
        {
            Pad = pad;
            Instrument = pad != null ? pad.Instrument : DrumType.Unassigned;
            Stick = stick;
            Speed = speed;
            DspTime = dspTime;
            Position = position ?? (pad != null ? pad.transform.position : Vector3.zero);
            Hand = stick != null ? stick.Hand : buttonHand;
        }

        public DrumPad Pad { get; }
        public DrumType Instrument { get; }
        public DrumStick Stick { get; }
        public float Speed { get; }
        public float Strength => Pad != null ? Pad.StrikeStrength(Speed, Stick == null) : 0f;
        public double DspTime { get; }
        public Vector3 Position { get; }
        public DrumHand Hand { get; }
    }
}
