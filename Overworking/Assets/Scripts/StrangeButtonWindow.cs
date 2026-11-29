using UnityEngine;
using UnityEngine.UIElements;

public class StrangeButtonWindow : DesktopToolkitWindow
{
    private VisualElement arena;
    private Button confirm;
    private bool trapped;
    private bool pointerInside;
    private Vector2 pointer;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/StrangeButton", "StrangeButton.exe");
        arena = window.Q("arena");
        confirm = window.Q<Button>("confirm");
        confirm.focusable = false;
        arena.RegisterCallback<PointerMoveEvent>(e => {
            pointer = arena.WorldToLocal(e.position);
            pointerInside = true;
        });
        arena.RegisterCallback<PointerLeaveEvent>(e => pointerInside = false);
        confirm.clicked += () => { if (trapped && AtCorner(confirm.layout.position, arena.layout.size - confirm.layout.size)) Catch(); };
        window.Q<Button>("ok").clicked += () => Destroy(gameObject);
        if (owner.ButtonPassword != null) ShowPassword();
    }

    private void Update()
    {
        if (!pointerInside || confirm == null || confirm.style.display == DisplayStyle.None) return;
        var rect = confirm.layout;
        if (trapped && AtCorner(rect.position, arena.layout.size - rect.size)) return;
        trapped = false;
        Vector2 away = rect.center - pointer;
        if (away.sqrMagnitude > 35f * 35f) return;
        if (away.sqrMagnitude < 0.01f) away = Vector2.right;
        Vector2 limit = Vector2.Max(Vector2.zero, arena.layout.size - rect.size);
        if (rect.width <= 0 || rect.height <= 0 || limit.x <= 0 || limit.y <= 0) return;
        Vector2 next = rect.position + away.normalized * (450f * Mathf.Min(Time.unscaledDeltaTime, 0.04f));
        next.x = Mathf.Clamp(next.x, 0, limit.x);
        next.y = Mathf.Clamp(next.y, 0, limit.y);
        confirm.style.left = next.x;
        confirm.style.top = next.y;
        trapped = AtCorner(next, limit);
    }

    private static bool AtCorner(Vector2 position, Vector2 limit)
    {
        return limit.x > 0 && limit.y > 0 &&
            (Mathf.Abs(position.x) < 0.5f || Mathf.Abs(limit.x - position.x) < 0.5f) &&
            (Mathf.Abs(position.y) < 0.5f || Mathf.Abs(limit.y - position.y) < 0.5f);
    }

    private void Catch()
    {
        if (desktop.RegisterButtonCatch() != null) { ShowPassword(); return; }
        trapped = false;
        pointerInside = false;
        Vector2 center = (arena.layout.size - confirm.layout.size) * 0.5f;
        confirm.style.left = center.x;
        confirm.style.top = center.y;
        window.Q<Label>("title").text = "StrangeButton.exe  " + desktop.ButtonCatches + "/3";
    }

    private void ShowPassword()
    {
        trapped = true;
        confirm.style.display = DisplayStyle.None;
        var label = window.Q<Label>("password");
        label.text = GameText.Get("Password: ") + desktop.ButtonPassword;
        label.selection.isSelectable = true;
        window.Q("dialog").style.display = DisplayStyle.Flex;
    }
}