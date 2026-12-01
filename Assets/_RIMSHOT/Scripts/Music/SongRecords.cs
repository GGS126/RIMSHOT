using System;
using UnityEngine;

namespace Rimshot
{
    public static class SongRecords
    {
        [Serializable]
        public struct Record
        {
            public bool Played;
            public int Score;
            public float Accuracy;
            public string Rank;
            public int Combo;
        }

        private static string Key(SongData song) => "Rimshot.SongBest.v1." + song.RecordId + (song.PresentationAssist ? ".assist.v1" : "");

        public static Record Read(SongData song)
        {
            if (song == null || string.IsNullOrWhiteSpace(song.RecordId)) return default;
            var json = PlayerPrefs.GetString(Key(song), "");
            if (json.Length == 0) return default;
            try { return JsonUtility.FromJson<Record>(json); }
            catch (ArgumentException) { return default; }
        }

        public static bool SaveBest(SongData song, StageScore score)
        {
            if (song == null || string.IsNullOrWhiteSpace(song.RecordId)) return false;
            var record = Read(song);
            var accuracy = score.Accuracy ?? -1f;
            var improved = !record.Played || score.Score > record.Score || accuracy > record.Accuracy ||
                score.MaxCombo > record.Combo;
            if (!improved) return false;
            if (!record.Played || accuracy > record.Accuracy)
            {
                record.Accuracy = accuracy;
                record.Rank = score.Rank;
            }
            record.Played = true;
            record.Score = Mathf.Max(record.Score, score.Score);
            record.Combo = Mathf.Max(record.Combo, score.MaxCombo);
            PlayerPrefs.SetString(Key(song), JsonUtility.ToJson(record));
            PlayerPrefs.Save();
            return true;
        }
    }
}
