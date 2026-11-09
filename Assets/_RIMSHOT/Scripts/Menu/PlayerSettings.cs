using UnityEngine;

namespace Rimshot
{
    public static class PlayerSettings
    {
        public enum Option { Master, Music, Drums, Sfx, Crowd, Timing, Impact, Haptics, Stage }
        private const string Prefix = "Rimshot.Settings.";
        private static readonly float[] Values = new float[9];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Reload()
        {
            for (var i = 0; i < Values.Length; i++)
            {
                var option = (Option)i;
                Values[i] = Validated(option, PlayerPrefs.GetFloat(Prefix + option, Default(option)));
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

        private static float Default(Option option) => option == Option.Timing ? 0f : 1f;

        private static float Validated(Option option, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return Default(option);
            return option == Option.Timing ? Mathf.Clamp(value, -150f, 150f) : Mathf.Clamp01(value);
        }
    }
}
