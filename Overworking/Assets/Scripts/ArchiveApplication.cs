using UnityEngine;
using UnityEngine.UIElements;

public class ArchiveApplication : DesktopToolkitWindow
{
    [SerializeField] private bool isConsole;
    private VisualElement digits;
    private Label result;
    private Label status;
    private string guess = "";

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, isConsole ? "RetroMail/HashCat" : "RetroMail/ArchiveApplication",
            isConsole ? "HashCat.exe" : "Secret_Archive.zip");
        result = window.Q<Label>("result");
        if (!isConsole)
        {
            var input = window.Q<TextField>("input");
            input.isPasswordField = true;
            input.RegisterCallback<KeyDownEvent>(e => {
                if (!IsEnter(e.keyCode)) return;
                result.text = GameText.Get("Incorrect password.");
                e.StopPropagation();
                e.PreventDefault();
            }, TrickleDown.TrickleDown);
            input.Focus();
            return;
        }

        digits = window.Q("digits");
        status = window.Q<Label>("status");
        result.selection.isSelectable = true;
        status.selection.isSelectable = true;
        digits.RegisterCallback<PointerDownEvent>(e => digits.Focus());
        digits.RegisterCallback<KeyDownEvent>(OnKey);
        owner.Archive.Changed += Refresh;
        Refresh();
        digits.Focus();
    }

    private static bool IsEnter(KeyCode key) => key == KeyCode.Return || key == KeyCode.KeypadEnter;

    private void OnKey(KeyDownEvent e)
    {
        var puzzle = desktop.Archive;
        if (puzzle.Busy || puzzle.Hash != null || e.ctrlKey || e.altKey || e.commandKey) return;
        var key = e.keyCode;
        if (IsEnter(key))
        {
            if (guess.Length == 6)
            {
                string submitted = guess;
                guess = "";
                puzzle.Submit(submitted);
            }
            else status.text = GameText.Get("Enter all six digits.");
        }
        else if (key == KeyCode.Backspace)
        {
            if (guess.Length > 0) guess = guess.Substring(0, guess.Length - 1);
        }
        else if (key == KeyCode.Alpha0 || key == KeyCode.Keypad0 || key == KeyCode.Alpha1 || key == KeyCode.Keypad1)
        {
            if (guess.Length < 6) guess += key == KeyCode.Alpha0 || key == KeyCode.Keypad0 ? "0" : "1";
        }
        else return;

        DrawDigits();
        e.StopPropagation();
        e.PreventDefault();
    }

    private void DrawDigits()
    {
        for (int i = 0; i < digits.childCount; i++)
        {
            var cell = (Label)digits[i];
            cell.text = i < guess.Length ? guess[i].ToString() : "";
            cell.EnableInClassList("next", i == guess.Length);
        }
    }

    private void Refresh()
    {
        var puzzle = desktop.Archive;
        window.Q<Label>("remaining").text = GameText.Get("Current guesses remaining: ") + (8 - puzzle.Attempts);
        result.text = puzzle.History.TrimEnd();
        status.text = puzzle.Hash != null ? GameText.Get("Hash: ") + puzzle.Hash : puzzle.Busy ? GameText.Get("Processing...") : "";
        DrawDigits();
        window.Q<ScrollView>("log").schedule.Execute(() => window.Q<ScrollView>("log").ScrollTo(result));
    }

    private void Update() { if (isConsole && desktop) desktop.Archive.Resolve(); }

    protected override void OnDestroy()
    {
        if (desktop && isConsole) desktop.Archive.Changed -= Refresh;
        base.OnDestroy();
    }
}