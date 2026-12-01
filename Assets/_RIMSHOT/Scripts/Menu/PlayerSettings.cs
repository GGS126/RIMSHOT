using UnityEngine;

namespace Rimshot
{
    public static class PlayerSettings
    {
        public enum Option { Master, Music, Drums, Sfx, Crowd, Timing, Impact, Haptics, Stage, HudScale, HudBrightness, HudJudgment, HudCombo, StrikeSensitivity, StrikeThreshold, StrikeDynamics, TileRing, TileMix, TileStatusHud, VisualTiming, NoteSpeed, DemoAssist }
        private const string Prefix = "Rimshot.Settings.";
        private static readonly float[] Values = new float[(int)Option.DemoAssist + 1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Reload()
        {
            bool migrateVisual = !PlayerPrefs.HasKey(Prefix + Option.VisualTiming);
            for (var i = 0; i < Values.Length; i++)
            {
                var option = (Option)i;
                var fallback = option == Option.VisualTiming ? Values[(int)Option.Timing] : Default(option);
                Values[i] = Validated(option, PlayerPrefs.GetFloat(Prefix + option, fallback));
            }
            if (migrateVisual)
            {
                PlayerPrefs.SetFloat(Prefix + Option.VisualTiming, Get(Option.VisualTiming));
                PlayerPrefs.Save();
            }
            AudioListener.volume = Get(Option.Master);
        }

        public static float Get(Option option) => Values[(int)option];

        public static void Set(Option option, float value)
        {
            value = Validated(option, value);
            Values[(int)option] = value;
            PlayerPrefs.SetFloat(Prefix + option, value);
            PlayerPrefs.Save();
            if (option == Option.Master)
                AudioListener.volume = value;
        }

        private static float Default(Option option) => option is Option.Timing or Option.VisualTiming or Option.TileMix ? 0f : 1f;

        private static float Validated(Option option, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return Default(option);
            return option switch
            {
                Option.Timing or Option.VisualTiming => Mathf.Clamp(value, -150f, 150f),
                Option.NoteSpeed => Mathf.Clamp(value, .5f, 2f),
                Option.HudScale => Mathf.Clamp(value, .8f, 1.2f),
                Option.StrikeSensitivity or Option.StrikeThreshold => Mathf.Clamp(value, .65f, 1.45f),
                Option.HudBrightness => Mathf.Clamp(value, .55f, 1f),
                Option.HudJudgment or Option.HudCombo or Option.DemoAssist => value >= .5f ? 1f : 0f,
                _ => Mathf.Clamp01(value)
            };
        }
    }
}
