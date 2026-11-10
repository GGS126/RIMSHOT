using UnityEngine;

namespace Rimshot
{
    public enum DrumType { Unassigned, HiHat, Snare, Tom1, Tom2, Crash, Kick, LeftCrash }

    public static class DrumPresentation
    {
        public static string Label(DrumType type) => type switch
        {
            DrumType.HiHat => "HI-HAT",
            DrumType.Snare => "SNARE",
            DrumType.Tom1 => "TOM 1",
            DrumType.Tom2 => "TOM 2",
            DrumType.Crash => "RIGHT CRASH",
            DrumType.LeftCrash => "LEFT CRASH",
            DrumType.Kick => "KICK",
            _ => type.ToString()
        };

        public static Color ColorFor(DrumType type) => type switch
        {
            DrumType.HiHat => new Color32(255, 212, 100, 255),
            DrumType.Snare => new Color32(255, 132, 122, 255),
            DrumType.Tom1 => new Color32(104, 222, 255, 255),
            DrumType.Tom2 => new Color32(184, 155, 255, 255),
            DrumType.Crash => new Color32(119, 236, 175, 255),
            DrumType.LeftCrash => new Color32(255, 184, 94, 255),
            DrumType.Kick => new Color32(255, 162, 97, 255),
            _ => Color.white
        };
    }
}
