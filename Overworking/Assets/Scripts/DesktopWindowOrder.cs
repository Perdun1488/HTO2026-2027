using UnityEngine;

// Both UI renderers follow the desktop hierarchy when windows are raised.
public class DesktopWindowOrder : MonoBehaviour
{
    private Canvas canvasComponent;
    private DesktopToolkitWindow window;
    private int lastIndex = -1;

    private void Awake()
    {
        canvasComponent = GetComponent<Canvas>();
        window = GetComponent<DesktopToolkitWindow>();
        LateUpdate();
    }

    private void LateUpdate()
    {
        int index = transform.GetSiblingIndex();
        if (index == lastIndex) return;
        lastIndex = index;
        int order = index + 1;
        if (window) window.SetOrder(order);
        else if (canvasComponent) canvasComponent.sortingOrder = order;
    }
}
