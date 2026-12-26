using System;
using System.IO;
using UnityEngine;

// all saved data of a run
[Serializable]
public class RunSave
{
    private const int CurrentVersion = 1;

    [Serializable]
    public struct Stack
    {
        public ResourceType type;
        public int count;
    }

    // one object in the world
    [Serializable]
    public class Thing
    {
        public string prefab;
        public float x;
        public float z;
        public float turn;
        public bool isGone; // used up, can grow back
        public int amount;
        public string[] guards; // names of monsters in the den
        public bool wasSeen;
    }

    [Serializable]
    public struct Piece
    {
        public PieceKind kind;
        public Vector2Int cell;
        public float health; // from 0 to 1
    }

    // item on the ground
    [Serializable]
    public struct Drop
    {
        public ResourceType type;
        public int count;
        public Vector3 position;
        public bool isPulled; // flies to the player
    }

    public int version = CurrentVersion;
    public int day;
    public float time;
    public int nights;
    public bool isNewBest;
    public Vector3 player;
    public float health;
    public float hunger;
    public Stack[] slots;
    public ResourceType[] tools;
    public float fuel;
    public bool hasFireSaved;
    public Thing[] things;
    public Piece[] pieces;
    public Drop[] drops;
    public Drop[] loot; // dropped by a boss

    // next game loads the save
    public static bool IsContinuing { get; set; }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "run.json");

    public static bool TryRead(out RunSave save)
    {
        save = null;
        try
        {
            if (File.Exists(FilePath))
            {
                save = JsonUtility.FromJson<RunSave>(File.ReadAllText(FilePath));
            }
        }
        catch (Exception error)
        {
            Debug.LogWarning($"The saved game cannot be read: {error.Message}");
        }
        if (save != null && save.version != CurrentVersion)
        {
            save = null;
        }
        return save != null;
    }

    // write to a new file first
    public bool Write()
    {
        try
        {
            string newPath = FilePath + ".new";
            File.WriteAllText(newPath, JsonUtility.ToJson(this));
            if (File.Exists(FilePath))
            {
                File.Replace(newPath, FilePath, null);
            }
            else
            {
                File.Move(newPath, FilePath);
            }
            return true;
        }
        catch (Exception error)
        {
            Debug.LogWarning($"The game cannot be saved: {error.Message}");
            return false;
        }
    }

    public static void Delete()
    {
        try
        {
            File.Delete(FilePath);
        }
        catch (Exception error)
        {
            Debug.LogWarning($"The saved game cannot be deleted: {error.Message}");
        }
    }
}
