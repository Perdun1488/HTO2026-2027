using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewWindow", menuName = "PC/Window Data")]
public class WindowData : ScriptableObject
{
    public string windowTitle = "";
    [TextArea(5, 15)] public string windowContent = "";

    public Sprite windowImage;
}