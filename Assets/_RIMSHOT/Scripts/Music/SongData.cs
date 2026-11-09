using System;
using UnityEngine;

namespace Rimshot
{
    public enum SongEventType { BossAttack, Qte, FeverStart, FeverEnd, SongEnd }
    public enum SongTimeUnit { Seconds, Beats }

    [Serializable]
    public struct SongEvent
    {
        [SerializeField] private SongEventType type;
        [SerializeField] private SongTimeUnit unit;
        [SerializeField, Min(0f)] private float position;

        public SongEventType Type => type;

        public double Seconds(float bpm, double firstBeatOffset) => unit == SongTimeUnit.Beats
            ? firstBeatOffset + position * (60d / bpm)
            : position;
    }

    [CreateAssetMenu(menuName = "RIMSHOT/Song Data")]
    public sealed class SongData : ScriptableObject
    {
        [SerializeField] private string title = "Untitled";
        [SerializeField] private AudioClip clip;
        [SerializeField, Min(1f)] private float bpm = 120f;
        [SerializeField, Min(0f)] private float firstBeatOffset;
        [SerializeField] private SongEvent[] timeline;

        public string Title => title;
        public AudioClip Clip => clip;
        public float Bpm => Mathf.Max(1f, bpm);
        public double FirstBeatOffset => firstBeatOffset;
        public System.Collections.Generic.IReadOnlyList<SongEvent> Timeline => timeline ?? Array.Empty<SongEvent>();
    }
}
