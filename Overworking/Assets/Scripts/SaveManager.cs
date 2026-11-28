using System.IO;
using UnityEngine;
using static SaveManager;

public class SaveManager : MonoBehaviour
{
    [Header("save/load")]
    [SerializeField] public KeyCode saveKey = KeyCode.F5;
    [SerializeField] public KeyCode loadKey = KeyCode.F9;

    [SerializeField] private Transform player;

    public class SaveObject
    {
        public Vector3 playerPosition;
    }

    private void Awake()
    {

    }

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
        File.WriteAllText(Application.dataPath + "/Saves/saveFile.sav", json);
    }

    public void Load()
    {
        string json = File.ReadAllText(Application.dataPath + "/Saves/saveFile.sav");
        SaveObject saveObject = JsonUtility.FromJson<SaveObject>(json);
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.position = saveObject.playerPosition;

        if (cc != null) cc.enabled = true;
    }
}