using System;
using System.Collections.Generic;
using UnityEngine;

// 로컬 영구 저장 리더보드 (PlayerPrefs + JSON). Score 내림차순, 상위 7개 유지.
public static class Leaderboard
{
    const string Key = "leaderboard_v1";
    public const int MaxEntries = 7;

    [Serializable]
    public class ScoreEntry
    {
        public string name;
        public int distance;
        public int score;
    }

    [Serializable]
    class ScoreList
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    public static List<ScoreEntry> Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return new List<ScoreEntry>();
        try
        {
            var list = JsonUtility.FromJson<ScoreList>(json);
            if (list != null && list.entries != null) return list.entries;
        }
        catch (Exception e) { Debug.LogWarning("[Leaderboard] load failed: " + e.Message); }
        return new List<ScoreEntry>();
    }

    static void Save(List<ScoreEntry> entries)
    {
        var list = new ScoreList { entries = entries };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(list));
        PlayerPrefs.Save();
    }

    // 기록 추가 -> Score 내림차순(동점 시 distance) 정렬 -> 상위 N개 유지 -> 저장.
    // 방금 추가한 기록의 순위 인덱스를 반환(상위 N 밖으로 밀리면 -1).
    public static int Add(string name, int distance, int score)
    {
        var entries = Load();
        var entry = new ScoreEntry
        {
            name = string.IsNullOrEmpty(name) ? "Player" : name,
            distance = distance,
            score = score
        };
        entries.Add(entry);
        entries.Sort((a, b) =>
        {
            if (b.score != a.score) return b.score.CompareTo(a.score);
            return b.distance.CompareTo(a.distance);
        });
        if (entries.Count > MaxEntries) entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
        Save(entries);
        for (int i = 0; i < entries.Count; i++)
            if (ReferenceEquals(entries[i], entry)) return i;
        return -1;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
