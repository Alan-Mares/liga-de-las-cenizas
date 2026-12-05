using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public List<string> flags = new List<string>();
    public List<string> unlockedPerks = new List<string>();
    public List<string> partyIds = new List<string>();
    public string currentNodeId = "Intro_01";
}

public static class SaveSystem
{
    private static string SavePath => Path.Combine(Application.persistentDataPath, "liga_cenizas_save.json");

    public static void Save(SaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);
    }

    public static SaveData Load()
    {
        if (!File.Exists(SavePath)) return new SaveData();
        string json = File.ReadAllText(SavePath);
        return JsonUtility.FromJson<SaveData>(json);
    }
}
