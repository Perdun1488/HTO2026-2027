using System;

public sealed class RedactionSession : CampaignJobSession
{
    public enum Category { Public, Internal, Personal, Secret, Finance }
    private enum Rule { Standard, Required, DirectorSalary, ServerAddress }
    public sealed class Field
    {
        public string Name { get; }
        public string RussianName { get; }
        public string Value { get; }
        public string RussianValue { get; }
        public Category Category { get; }
        public bool Required => policy == Rule.Required;
        private readonly Rule policy;

        private Field(Category category, Rule rule, string name, string ru, string value, string valueRu)
        {
            Category = category;
            policy = rule;
            Name = name;
            RussianName = ru;
            Value = value;
            RussianValue = valueRu ?? value;
        }

        internal static Field Standard(Category tag, string name, string ru, string value, string valueRu = null) =>
            new Field(tag, Rule.Standard, name, ru, value, valueRu);
        internal static Field Project() => new Field(Category.Internal, Rule.Required, "Project name", "Название проекта", "Paper Lantern", "Бумажный фонарь");
        internal static Field Contract() => new Field(Category.Finance, Rule.Required, "Final contract value", "Итоговая стоимость договора", "48 000 ₽", null);
        internal static Field Salary() => new Field(Category.Finance, Rule.DirectorSalary, "Director's salary", "Зарплата директора", "480 000 ₽", null);
        internal static Field Server() => new Field(Category.Internal, Rule.ServerAddress, "Internal server address", "Адрес внутреннего сервера", "atlas.office.invalid", null);

        public bool MustHide(bool partner)
        {
            if (Category == Category.Personal || Category == Category.Secret || policy == Rule.DirectorSalary) return true;
            if (Required) return false;
            if (policy == Rule.ServerAddress && partner) return true;
            return !partner && Category != Category.Public;
        }
    }

    private readonly Field[][] documents =
    {
        new[] { Field.Standard(Category.Public, "Company", "Компания", "Paper Orbit Ltd.", "ООО «Бумажная орбита»"),
            Field.Project(), Field.Standard(Category.Personal, "Employee's name", "Имя сотрудника", "Alex Reed", "Алекс Рид"),
            Field.Standard(Category.Secret, "Password", "Пароль", "MUG-047"), Field.Standard(Category.Public, "Department", "Отдел", "Distribution", "Снабжение"),
            Field.Standard(Category.Personal, "Personal ID", "Личный идентификатор", "PO-041-17"), Field.Contract(),
            Field.Salary(), Field.Standard(Category.Internal, "Internal server ID", "Внутренний номер сервера", "SRV-007") },
        new[] { Field.Standard(Category.Public, "Delivery quarter", "Квартал поставки", "Q4", "IV квартал"),
            Field.Project(), Field.Contract(), Field.Salary(),
            Field.Standard(Category.Internal, "Support queue", "Очередь поддержки", "PRIORITY-2"),
            Field.Standard(Category.Finance, "Delivery estimate", "Оценка доставки", "8 000 ₽"),
            Field.Standard(Category.Secret, "Access key", "Ключ доступа", "DUMMY-082"), Field.Server(),
            Field.Standard(Category.Personal, "Home phone", "Домашний телефон", "555-0104") }
    };
    private readonly bool[] hidden = new bool[9];
    public int Document { get; private set; }
    public bool Partner => Document == 1;
    public int Count => documents[Document].Length;
    public int Exposed { get; private set; }
    public int UnnecessarilyHidden { get; private set; }
    public override int ArtifactVersion => Code == null ? 0 : 2;
    public Field At(int i) => documents[Document][i];
    public bool IsHidden(int i) => hidden[i];

    public RedactionSession()
    {
        foreach (var document in documents) Shuffle(document);
    }

    public void Toggle(int index)
    {
        if (Code != null || (uint)index >= Count) return;
        hidden[index] = !hidden[index];
        Touch();
    }

    public void Clear()
    {
        if (Code != null) return;
        Array.Clear(hidden, 0, hidden.Length);
        Touch();
    }

    public int FirstIncorrect
    {
        get
        {
            for (int i = 0; i < Count; i++) if (hidden[i] != At(i).MustHide(Partner)) return i;
            return -1;
        }
    }

    public void Check()
    {
        if (Code != null) return;
        Exposed = UnnecessarilyHidden = 0;
        for (int i = 0; i < Count; i++)
        {
            bool mustHide = At(i).MustHide(Partner);
            if (mustHide && !hidden[i]) Exposed++;
            if (!mustHide && hidden[i]) UnnecessarilyHidden++;
        }
        if (Exposed + UnnecessarilyHidden > 0) Reject();
        else if (Partner) Finish("DOC");
        else
        {
            Document++;
            Array.Clear(hidden, 0, hidden.Length);
            NextPhase();
        }
    }
}
