using System;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;

public class LeaderboardContainer : MonoBehaviour
{
    [SerializeField] private string _fileName = "stats.json";

    public string FilePath => Path.Combine(Application.persistentDataPath, _fileName);

    public LeaderboardDto LeaderboardDto { get; private set; }

    private void Awake()
    {
        Load();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            Save();
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            Save();
        }
    }

    public void Save()
    {
        try
        {
            string json = JsonUtility.ToJson(LeaderboardDto);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Cannot save leaderboard: " + e.Message);
        }
    }

    private void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                LeaderboardDto = JsonUtility.FromJson<LeaderboardDto>(json);
            }
            else
            {
                LeaderboardDto = new();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Cannot load leaderboard: " + e.Message);
            LeaderboardDto = new();
        }
    }
}
