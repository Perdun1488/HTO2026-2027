using UnityEngine;
using UnityEngine.UIElements;

public sealed class HashSolverWindow : DesktopToolkitWindow
{
    private TextField input;
    private Label result, password;
    private Button paste, decode, copy;
    private bool hashAvailable;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/HashSolver", "HashSolver.exe");
        input = window.Q<TextField>("hash-input");
        // The runtime theme draws its own light input background in the player.
        var inputSurface = input.Q(className: TextField.inputUssClassName);
        inputSurface.style.backgroundColor = (Color)new Color32(20, 37, 29, 255);
        inputSurface.style.backgroundImage = StyleKeyword.None;
        result = window.Q<Label>("solver-status");
        password = window.Q<Label>("solver-password");
        password.selection.isSelectable = true;
        paste = window.Q<Button>("paste-hash");
        decode = window.Q<Button>("decode");
        copy = window.Q<Button>("copy-password");
        window.Q<Label>("hash-prompt").text = GameText.Choose("Enter the hash", "Введите хэш");
        paste.text = GameText.Choose("Paste HashCat hash", "Вставить хэш HashCat");
        decode.text = GameText.Choose("Decode", "Расшифровать");
        copy.text = GameText.Choose("Copy password", "Копировать пароль");
        paste.clicked += () =>
        {
            if (!string.IsNullOrEmpty(desktop.EarnedArchiveHash))
                input.value = desktop.EarnedArchiveHash;
        };
        decode.clicked += Decode;
        copy.clicked += () =>
        {
            if (desktop.TryDecodeArchiveHash(input.value, out string key))
                GUIUtility.systemCopyBuffer = key;
        };
        input.RegisterValueChangedCallback(_ => ResetResult());
        hashAvailable = !string.IsNullOrEmpty(desktop.EarnedArchiveHash);
        ResetResult();
        Update();
    }

    private void Update()
    {
        bool earned = !string.IsNullOrEmpty(desktop.EarnedArchiveHash);
        if (earned != hashAvailable)
        {
            hashAvailable = earned;
            ResetResult();
        }
        paste.SetEnabled(earned);
        decode.SetEnabled(earned && !string.IsNullOrWhiteSpace(input.value));
    }

    private void ResetResult()
    {
        result.text = hashAvailable
            ? GameText.Choose("Ready to decode.", "Готово к расшифровке.")
            : GameText.Choose("Waiting for a result from HashCat…", "Ожидание хэша из HashCat…");
        password.text = "";
        copy.style.display = DisplayStyle.None;
    }

    private void Decode()
    {
        if (!desktop.TryDecodeArchiveHash(input.value, out string key))
        {
            ResetResult();
            result.text = GameText.Choose("Hash does not match your HashCat result.", "Хэш не совпадает с результатом HashCat.");
            return;
        }

        result.text = GameText.Choose("Archive password", "Пароль архива");
        password.text = key;
        copy.style.display = DisplayStyle.Flex;
    }
}
