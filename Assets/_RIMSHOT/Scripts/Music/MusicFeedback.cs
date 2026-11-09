using UnityEngine;

namespace Rimshot
{
    public sealed class MusicFeedback : MonoBehaviour
    {
        [SerializeField] private MusicManager music;
        [SerializeField] private UnityEngine.UI.Text title;
        [SerializeField] private UnityEngine.UI.Text status;

        private int second = -1;
        private MusicState lastState;

        private void Update()
        {
            if (music == null || music.Song == null || status == null)
                return;

            var elapsed = (int)music.Position;
            if (elapsed == second && music.State == lastState)
                return;
            second = elapsed;
            lastState = music.State;
            if (title != null)
                title.text = $"{music.Song.Title}  /  {music.Song.Bpm:0.#} BPM";
            var state = music.State switch
            {
                MusicState.Scheduled => "READY",
                MusicState.Playing => "PLAYING",
                MusicState.Paused => "PAUSED",
                MusicState.Ended => music.EndReason == SongEndReason.Completed ? "SONG END" : "BATTLE END",
                _ => "IDLE"
            };
            status.text = $"{Format(elapsed)}  /  -{Format((int)System.Math.Ceiling(music.Remaining))}  /  {state}";
        }

        private static string Format(int seconds) => $"{seconds / 60:0}:{seconds % 60:00}";
    }
}
