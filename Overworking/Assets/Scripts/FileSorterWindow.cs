using UnityEngine;
using UnityEngine.UIElements;

public class FileSorterWindow : DesktopToolkitWindow
{
    private SortingSession session;
    private VisualElement files, folders;
    private Label ghost;
    private Button copy;
    private int pointer = -1, dragged, round;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/FileSorter", "FileSorter.exe");
        session = owner.Sorter;
        files = window.Q("files");
        folders = window.Q("folders");
        ghost = window.Q<Label>("ghost");
        copy = AddReportCopy(window, () => session.Code);
        ghost.pickingMode = PickingMode.Ignore;
        window.RegisterCallback<PointerMoveEvent>(e => {
            if (e.pointerId == pointer) PositionGhost(e.position);
        });
        window.RegisterCallback<PointerCaptureOutEvent>(e => {
            if (e.pointerId == pointer) EndDrag();
        });
        window.RegisterCallback<PointerUpEvent>(e => {
            if (e.pointerId != pointer) return;
            int target = -1;
            for (int i = 0; i < folders.childCount; i++)
                if (folders[i].worldBound.Contains(e.position)) target = i;
            EndDrag();
            session.Drop(round, dragged, target);
        });
        session.Changed += Render;
        Render();
    }

    private void PositionGhost(Vector2 position)
    {
        var local = window.WorldToLocal(position);
        ghost.style.left = local.x + 4;
        ghost.style.top = local.y + 4;
    }

    private void EndDrag()
    {
        int previous = pointer;
        pointer = -1;
        ghost.style.display = DisplayStyle.None;
        if (previous >= 0 && window.HasPointerCapture(previous)) window.ReleasePointer(previous);
    }

    private void Render()
    {
        EndDrag();
        files.Clear();
        folders.Clear();
        var status = window.Q<Label>("status");
        status.text = session.Code == null ? GameText.Format("Round {0}/3     Sorted: {1}/6", session.Round, session.Count) :
            GameText.Get("Confirmation code: ") + session.Code;
        status.selection.isSelectable = true;
        window.Q<Label>("notice").text = session.Code == null ? session.Message : GameText.Get("All files sorted. Send the code to HR.");
        window.Q<Label>("rules").text = session.Round == 3 && session.Code == null ?
            GameText.Get("PRIVATE_ → Confidential     .exe / .scr / .bat → Quarantine") : "";
        window.Q("rules").style.display = session.Round == 3 && session.Code == null ? DisplayStyle.Flex : DisplayStyle.None;
        copy.style.display = session.Code == null ? DisplayStyle.None : DisplayStyle.Flex;
        if (session.Code != null) return;
        for (int i = 0; i < 6; i++)
        {
            if (session.Assigned[i] >= 0) continue;
            int index = i;
            var card = new Label(GameText.Get(session.Files[i]));
            card.AddToClassList("file-card");
            files.Add(card);
            card.RegisterCallback<PointerDownEvent>(e => {
                if (pointer >= 0 || e.button != 0) return;
                dragged = index;
                round = session.Round;
                pointer = e.pointerId;
                window.CapturePointer(pointer);
                ghost.text = GameText.Get(session.Files[index]);
                ghost.style.display = DisplayStyle.Flex;
                PositionGhost(e.position);
            });
        }
        for (int i = 0; i < session.FolderCount; i++)
        {
            int count = System.Array.FindAll(session.Assigned, f => f == i).Length;
            var folder = new Label(GameText.Get(SortingSession.Folders[i]) + " (" + count + ")");
            folder.AddToClassList("sort-folder");
            folders.Add(folder);
        }
    }

    protected override void OnDestroy()
    {
        if (session != null) session.Changed -= Render;
        base.OnDestroy();
    }
}