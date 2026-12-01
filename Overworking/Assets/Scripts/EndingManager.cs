using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

public sealed class EndingManager : MonoBehaviour
{
    public enum Outcome { None, Overtime, NotEfficient, LastWorkingDay, Outside }
    [SerializeField] private DesktopManager desktop;
    [SerializeField] private InteractableScreen monitor;
    [SerializeField, Min(0)] private int balanceThreshold = 6500;
    private double started;
    private double elapsedAtEnd;
    private int finalBalance, accepted;
    private PanelSettings panel;
    private bool leaving;

    public int BalanceThreshold => balanceThreshold;
    public Outcome Result { get; private set; }
    public bool Finished => Result != Outcome.None;
    public bool Leaving => leaving || Finished;
    public TimeSpan Elapsed => TimeSpan.FromSeconds(Finished ? elapsedAtEnd : Time.realtimeSinceStartupAsDouble - started);
    public string Clock
    {
        get
        {
            var time = Elapsed;
            return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }
    }

    private void Awake()
    {
        started = Time.realtimeSinceStartupAsDouble;
        desktop.Endings = this;
    }

    private void Update()
    {
        if (!Leaving) desktop.TickSystem(Time.unscaledDeltaTime);
    }

    public void FinishReport()
    {
        if (Leaving || desktop.AcceptedAssignments != 10) return;
        Outcome outcome = desktop.Balance >= balanceThreshold ? Outcome.Overtime : Outcome.NotEfficient;
        desktop.DeliverLetter("Decision on your trial period", "Решение об испытательном сроке",
            Description(outcome, false), Description(outcome, true));
        End(outcome);
    }

    public void ConfirmShutdown()
    {
        if (Leaving) return;
        if (desktop.AcceptedAssignments == 10) FinishReport();
        else End(Outcome.LastWorkingDay);
    }

    internal bool FinishEvidence()
    {
        if (Leaving) return false;
        End(Outcome.Outside);
        return true;
    }

    private void End(Outcome outcome)
    {
        Result = outcome;
        finalBalance = desktop.Balance;
        accepted = desktop.AcceptedAssignments;
        elapsedAtEnd = Time.realtimeSinceStartupAsDouble - started;
        monitor.playerController.FreezeForEnding();
        StartCoroutine(EndSequence());
    }

    private IEnumerator EndSequence()
    {
        monitor.OnEscaping();
        var camera = monitor.CameraAnimator.GetComponent<CameraZooming>();
        while (camera.IsZoomingOut) yield return null;

        panel = Instantiate(Resources.Load<PanelSettings>("RetroMail/MailPanel"));
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1024, 600);
        panel.sortingOrder = 32650;
        var document = gameObject.AddComponent<UIDocument>();
        document.panelSettings = panel;
        var layout = Resources.Load<VisualTreeAsset>("RetroMail/Ending").Instantiate();
        layout.StretchToParentSize();
        document.rootVisualElement.Add(layout);
        var fade = layout.Q("ending");
        var card = layout.Q("ending-card");
        card.style.visibility = Visibility.Hidden;
        fade.style.opacity = 0;
        double fadeStart = Time.realtimeSinceStartupAsDouble;
        while (Time.realtimeSinceStartupAsDouble - fadeStart < 0.65)
        {
            fade.style.opacity = Mathf.SmoothStep(0, 1, (float)((Time.realtimeSinceStartupAsDouble - fadeStart) / 0.65));
            yield return null;
        }
        fade.style.opacity = 1;
        card.style.visibility = Visibility.Visible;
        Render(layout);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Render(VisualElement layout)
    {
        var title = layout.Q<Label>("ending-title");
        title.text = Result switch
        {
            Outcome.Overtime => T("Overtime", "Сверхурочные"),
            Outcome.NotEfficient => T("Not Efficient Enough", "Недостаточно эффективен"),
            Outcome.LastWorkingDay => T("Last Working Day", "Последний рабочий день"),
            _ => T("Outside the System", "За пределами системы")
        };
        title.EnableInClassList("ending-negative", Result == Outcome.NotEfficient || Result == Outcome.LastWorkingDay);
        title.EnableInClassList("ending-secret", Result == Outcome.Outside);
        layout.Q<Label>("ending-number").text = T($"ENDING {(int)Result:00}/04", $"КОНЦОВКА {(int)Result:00}/04");
        layout.Q<Label>("ending-story").text = Description(Result, GameText.Russian);
        AddStat(layout, T("Assignments accepted", "Принято заданий"), $"{accepted}/10");
        AddStat(layout, T("Final balance", "Итоговый баланс"), GameText.Format("{0:N0} ₽", finalBalance));
        AddStat(layout, T("Elapsed time", "Время прохождения"), Clock);
        AddStat(layout, T("Evidence sent", "Компромат отправлен"), Result == Outcome.Outside ? T("Yes", "Да") : T("No", "Нет"));
        var back = layout.Q<Button>("ending-menu");
        back.text = T("Return to Main Menu", "Вернуться в главное меню");
        back.clicked += () => { back.SetEnabled(false); ReturnToMenu(); };
    }

    private static void AddStat(VisualElement layout, string name, string value)
    {
        var row = new VisualElement();
        row.AddToClassList("ending-stat");
        row.Add(new Label(name));
        row.Add(new Label(value));
        layout.Q("ending-stats").Add(row);
    }

    private static string T(string english, string russian) => GameText.Choose(english, russian);

    private static string Description(Outcome outcome, bool russian) => (outcome, russian) switch
    {
        (Outcome.Overtime, true) => "Поздравляем! Вы успешно завершили испытательный срок. Ваши показатели соответствуют требованиям компании. Завтра ждём вас в это же время.",
        (Outcome.Overtime, false) => "Congratulations! You have passed your probation. Your performance meets company requirements. We expect to see you at the same time tomorrow.",
        (Outcome.NotEfficient, true) => "Несмотря на выполнение поставленных задач, ваши финансовые показатели не соответствуют требованиям компании. Ваш трудовой договор расторгнут.",
        (Outcome.NotEfficient, false) => "Although you completed your assignments, your financial results did not meet company requirements. Your employment has been terminated.",
        (Outcome.LastWorkingDay, true) => "Вы покинули рабочее место до завершения смены. Ваше присутствие в компании больше не требуется.",
        (Outcome.LastWorkingDay, false) => "You left your workstation before the end of the shift. The company no longer requires your services.",
        (Outcome.Outside, true) => "Вы нашли доказательства и передали их за пределы корпоративной сети. Теперь они больше не смогут это скрывать.",
        _ => "You found the evidence and sent it outside the corporate network. They can no longer keep it hidden."
    };

    public void ReturnToMenu()
    {
        if (leaving) return;
        leaving = true;
        monitor.playerController.FreezeForEnding();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadSceneAsync("MainMenu");
    }

    private void OnDestroy() { if (panel) Destroy(panel); }
}
