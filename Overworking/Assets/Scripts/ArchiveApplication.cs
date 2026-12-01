using UnityEngine;
using UnityEngine.UIElements;

public class ArchiveApplication : DesktopToolkitWindow
{
    [SerializeField] private bool isConsole;
    private VisualElement digits;
    private Label result;
    private Label status;
    private Button copy;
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
            var paste = window.Q<Button>("paste-key");
            paste.text = GameText.Choose("Paste", "Вставить");
            paste.clicked += () => input.value = GUIUtility.systemCopyBuffer;
            var unlock = window.Q<Button>("unlock");
            unlock.text = GameText.Choose("Open archive", "Открыть архив");
            unlock.clicked += UnlockArchive;
            input.RegisterCallback<KeyDownEvent>(e => {
                if (!IsEnter(e.keyCode)) return;
                UnlockArchive();
                e.StopPropagation();
                e.PreventDefault();
            }, TrickleDown.TrickleDown);
            if (desktop.Evidence.Unlocked) ShowEvidence();
            else input.Focus();
            return;
        }

        digits = window.Q("digits");
        status = window.Q<Label>("status");
        result.selection.isSelectable = true;
        status.selection.isSelectable = true;
        var remaining = window.Q<Label>("remaining");
        copy = AddReportCopy(remaining.parent, () => desktop.EarnedArchiveHash);
        copy.AddToClassList("terminal-button");
        copy.PlaceInFront(remaining);
        window.Q<Label>("input-hint").text = GameText.Choose("Click bits or type. Enter to check.",
            "Клик или ввод цифр. Enter — проверить.");
        for (int i = 0; i < digits.childCount; i++)
        {
            int index = i;
            var cell = digits[i];
            cell.pickingMode = PickingMode.Position;
            cell.RegisterCallback<ClickEvent>(e =>
            {
                if (e.button != 0 || desktop.Archive.Busy || desktop.Archive.Hash != null) return;
                var bits = guess.PadRight(index + 1, '0').ToCharArray();
                if (index < guess.Length) bits[index] = bits[index] == '0' ? '1' : '0';
                guess = new string(bits);
                DrawDigits();
            });
        }
        window.Q<Button>("submit-bits").clicked += SubmitGuess;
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
            SubmitGuess();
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

    private void SubmitGuess()
    {
        var puzzle = desktop.Archive;
        if (puzzle.Busy || puzzle.Hash != null) return;
        if (guess.Length != 6) { status.text = GameText.Get("Enter all six digits."); return; }
        string submitted = guess;
        guess = "";
        puzzle.Submit(submitted);
    }

    private void Refresh()
    {
        var puzzle = desktop.Archive;
        window.Q<Label>("remaining").text = GameText.Get("Current guesses remaining: ") + (8 - puzzle.Attempts);
        result.text = puzzle.History.TrimEnd();
        status.text = puzzle.Hash != null ? GameText.Get("Hash: ") + puzzle.Hash : puzzle.Busy ? GameText.Get("Processing...") : "";
        window.Q<Label>("key-hint").text = puzzle.Hash == null ? "" :
            GameText.Choose("The hash can be decoded using HashSolver", "Хэш можно расшифровать через HashSolver");
        copy.SetEnabled(puzzle.Hash != null);
        var editing = puzzle.Hash == null ? DisplayStyle.Flex : DisplayStyle.None;
        window.Q("bit-hint").style.display = editing;
        window.Q("input-hint").style.display = editing;
        window.Q("submit-bits").style.display = editing;
        window.Q<Button>("submit-bits").SetEnabled(!puzzle.Busy && puzzle.Hash == null);
        copy.style.display = puzzle.Hash == null ? DisplayStyle.None : DisplayStyle.Flex;
        DrawDigits();
        window.Q<ScrollView>("log").schedule.Execute(() => window.Q<ScrollView>("log").ScrollTo(result));
    }

    private void UnlockArchive()
    {
        if (desktop.TryUnlockArchive(window.Q<TextField>("input").value)) ShowEvidence();
        else result.text = GameText.Get("Incorrect password.");
    }

    private void ShowEvidence()
    {
        window.Q("archive-password").style.display = DisplayStyle.None;
        window.AddToClassList("archive-vault");
        var vault = window.Q<ScrollView>("vault");
        vault.style.display = DisplayStyle.Flex;
        var files = window.Q("evidence-files");
        if (files.childCount != 0) return;
        for (int i = 0; i < ArchiveEvidence.Count; i++)
        {
            int id = i;
            var file = new Button(() => desktop.OpenArchiveDocument(id))
            {
                name = $"archive-file-{id}",
                tooltip = ArchiveEvidence.Filename(id)
            };
            file.AddToClassList("archive-file");
            file.Add(DesktopIcons.Element("Document", "archive-file-icon"));
            file.Add(new Label(ArchiveEvidence.Filename(id)) { pickingMode = PickingMode.Ignore });
            files.Add(file);
        }
    }

    private void Update() { if (isConsole && desktop) desktop.Archive.Resolve(); }

    protected override void OnDestroy()
    {
        if (desktop && isConsole) desktop.Archive.Changed -= Refresh;
        base.OnDestroy();
    }
}
