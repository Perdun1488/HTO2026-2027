using UnityEngine;
using UnityEngine.UIElements;

public sealed class PopupAdWindow : DesktopToolkitWindow
{
    internal static int TemplateCount => ads.Length;

    private readonly struct Ad
    {
        public readonly string Name, Skin, Icon, Product;
        public readonly string Headline, HeadlineRu, Copy, CopyRu, Button, ButtonRu, Reply, ReplyRu;

        public Ad(string name, string skin, string icon, string headline, string headlineRu, string copy, string copyRu,
            string button, string buttonRu, string reply = null, string replyRu = null, string product = null)
        {
            Name = name; Skin = skin; Icon = icon; Product = product;
            Headline = headline; HeadlineRu = headlineRu;
            Copy = copy; CopyRu = copyRu; Button = button; ButtonRu = buttonRu; Reply = reply; ReplyRu = replyRu;
        }
    }

    private static readonly Ad[] ads =
    {
        new Ad("RAM Booster 98", "ram", "Ram", "DOWNLOAD 128 MB OF RAM!", "СКАЧАЙТЕ 128 МБ ОПЕРАТИВНОЙ ПАМЯТИ!",
            "Speed up your computer by 900% for free!", "Ускорьте компьютер на 900% совершенно бесплатно!",
            "DOWNLOAD RAM", "СКАЧАТЬ RAM", product: "RAM Downloader"),
        new Ad("Lucky Visitor", "prize", "Prize", "CONGRATULATIONS!", "ПОЗДРАВЛЯЕМ!",
            "You are our millionth visitor!\nYour prize: 100,000 RUB!", "Вы — миллионный посетитель!\nВаш приз: 100 000 ₽!",
            "CLAIM PRIZE", "ПОЛУЧИТЬ ПРИЗ", "Sorry, another user has already claimed the prize.", "Извините, приз уже получен другим пользователем"),
        new Ad("Security Alert", "security", "Security", "47 VIRUSES DETECTED!", "ОБНАРУЖЕНО 47 ВИРУСОВ!",
            "Your computer is at risk", "Ваш компьютер находится под угрозой",
            "PROTECT YOUR PC FOR FREE", "ЗАЩИТИТЬ ПК БЕСПЛАТНО", product: "FreeVirus"),
        new Ad("Overworking Premium", "premium", "Coffee", "TIRED OF WORKING?", "УСТАЛИ РАБОТАТЬ?",
            "Work even more efficiently!\nOverworking Premium — more work, less rest",
            "Работайте ещё эффективнее!\nOverworking Premium — больше работы, меньше отдыха",
            "LEARN MORE", "УЗНАТЬ БОЛЬШЕ", "Service temporarily unavailable. Please continue working.",
            "Услуга временно недоступна. Продолжайте работу"),
        new Ad("CoolOS 99", "upgrade", "Store", "THE FUTURE IS HERE!", "БУДУЩЕЕ УЖЕ НАСТУПИЛО!",
            "CoolOS 99 — new system, new possibilities", "CoolOS 99 — новая система, новые возможности",
            "UPGRADE NOW", "ОБНОВИТЬСЯ", "Upgrade failed: your computer is too modern.",
            "Ошибка обновления: ваш компьютер слишком современный"),
        new Ad("SuperSpeed Internet", "internet", "Internet", "INCREDIBLE SPEED!", "НЕВЕРОЯТНАЯ СКОРОСТЬ!",
            "Internet speeds up to 56 Kbps!", "Интернет до 56 Кбит/с!", "CONNECT NOW", "ПОДКЛЮЧИТЬСЯ",
            "Could not connect. The phone line is busy.", "Не удалось подключиться. Телефонная линия занята")
    };

    internal int Template { get; set; }
    private double unlockAt;
    private Label headline, copy, reply, status;
    private Button action, close, minimize;
    private bool shownReply, russian;
    private int shownSeconds = -1;
    protected override bool CanDismiss => desktop && desktop.Antivirus.Clock >= unlockAt;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        var ad = ads[Template];
        unlockAt = owner.Antivirus.Clock + 3;
        Open(owner, "RetroMail/PopupAd", ad.Name);
        window.AddToClassList("ad-" + ad.Skin);
        var illustration = DesktopIcons.Load(ad.Icon);
        WindowIcon = illustration ? illustration : DesktopIcons.Load("Programs");
        window.Q<Image>("ad-icon").sprite = WindowIcon;
        headline = window.Q<Label>("ad-headline");
        copy = window.Q<Label>("ad-copy");
        reply = window.Q<Label>("ad-reply");
        status = window.Q<Label>("ad-timer");
        action = window.Q<Button>("ad-action");
        close = window.Q<Button>("close");
        minimize = window.Q<Button>("minimize");
        action.clicked += () =>
        {
            if (desktop.ShiftOver) return;
            if (ad.Product != null) desktop.OpenStoreProduct(ad.Product);
            else { shownReply = true; Localize(); }
        };
        PlaceInitially(UnityEngine.Random.value, UnityEngine.Random.value);
        Localize();
        Update();
    }

    private void Localize()
    {
        var ad = ads[Template];
        russian = GameText.Russian;
        headline.text = GameText.Choose(ad.Headline, ad.HeadlineRu);
        copy.text = GameText.Choose(ad.Copy, ad.CopyRu);
        action.text = GameText.Choose(ad.Button, ad.ButtonRu);
        reply.style.display = shownReply ? DisplayStyle.Flex : DisplayStyle.None;
        reply.text = shownReply ? GameText.Choose(ad.Reply, ad.ReplyRu) : "";
        shownSeconds = -1;
    }

    private void Update()
    {
        if (russian != GameText.Russian) Localize();
        int remaining = Mathf.Max(0, Mathf.CeilToInt((float)(unlockAt - desktop.Antivirus.Clock)));
        if (shownSeconds == remaining) return;
        shownSeconds = remaining;
        close.SetEnabled(remaining == 0);
        minimize.SetEnabled(remaining == 0);
        status.text = remaining == 0
            ? GameText.Choose("You can close this advertisement", "Рекламу можно закрыть")
            : GameText.Choose($"You can close this in {remaining} s", $"Закрытие через {remaining} с");
    }
}
