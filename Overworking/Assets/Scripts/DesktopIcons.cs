using UnityEngine;
using UnityEngine.UIElements;

internal static class DesktopIcons
{
    public static Sprite Load(string name) => Resources.Load<Sprite>("RetroMail/Icon" + name);

    public static Image Element(string name, string styleClass)
    {
        var icon = new Image { sprite = Load(name), pickingMode = PickingMode.Ignore };
        icon.AddToClassList(styleClass);
        return icon;
    }
}
