using System;
using System.Collections.Generic;
using SnowSense.Core;
using UnityEngine;

namespace SnowSense.Gameplay
{
    public static class LocalRanking
    {
        [Serializable] private sealed class Scores { public List<float> values = new List<float>(); }
        private const string Prefix = "SnowSense.Ranking.";

        public static int Record(string trackId, SkiMode mode, SessionResult result)
        {
            if (result == null || !result.completed || result.isPractice) return 0;
            string key = Prefix + trackId + "." + mode;
            Scores scores = JsonUtility.FromJson<Scores>(PlayerPrefs.GetString(key, "{}")) ?? new Scores();
            scores.values ??= new List<float>(); scores.values.Add(result.FinalSeconds); scores.values.Sort();
            if (scores.values.Count > 20) scores.values.RemoveRange(20, scores.values.Count - 20);
            PlayerPrefs.SetString(key, JsonUtility.ToJson(scores)); PlayerPrefs.Save();
            return scores.values.FindIndex(value => Mathf.Approximately(value, result.FinalSeconds)) + 1;
        }
    }
}
