using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    [Header("save/load")]
    [SerializeField] public KeyCode saveKey = KeyCode.F5;
    [SerializeField] public KeyCode loadKey = KeyCode.F9;

    [SerializeField] private Transform player;

    [System.Serializable]
    public class SaveObject
    {
        public Vector3 playerPosition;
    }

    private static string SavePath => Path.Combine(Application.persistentDataPath, "Overworking", "saveFile.sav");

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(saveKey))
            Save();
        if (Input.GetKeyDown(loadKey))
            Load();
    }

    public void Save()
    {
        string json = JsonUtility.ToJson(new SaveObject
        {
            playerPosition = player.position,
        });
        string path = SavePath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not save player position: " + e.Message);
        }
    }

    public void Load()
    {
        string path = SavePath;
        if (!File.Exists(path)) path = Path.Combine(Application.dataPath, "Saves", "saveFile.sav");
        if (!File.Exists(path)) return;
        var saved = new SaveObject { playerPosition = Vector3.positiveInfinity };
        try
        {
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), saved);
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException || e is System.ArgumentException)
        {
            Debug.LogWarning("Could not read player position: " + e.Message);
            return;
        }
        if (float.IsNaN(saved.playerPosition.sqrMagnitude) || float.IsInfinity(saved.playerPosition.sqrMagnitude)) return;
        CharacterController cc = player.GetComponent<CharacterController>();
        bool restore = cc && cc.enabled;
        if (restore) cc.enabled = false;

        player.position = saved.playerPosition;

        if (restore) cc.enabled = true;
    }
}
