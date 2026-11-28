using System;

public class RequestSession
{
    public enum Kind { Purchase, Leave, Expense }

    public sealed class Request
    {
        public readonly Kind Type;
        public readonly string Employee, Department, Description;
        public readonly int Amount;
        public readonly bool Electronics, Director;

        public Request(Kind type, string employee, string department, string description,
            int amount, bool electronics = false, bool director = false)
        {
            Type = type;
            Employee = employee;
            Department = department;
            Description = description;
            Amount = amount;
            Electronics = electronics;
            Director = director;
        }

        public string Violation(int limit)
        {
            if (Director) return null;
            if (Type == Kind.Purchase && Amount > limit) return "Стоимость покупки превышает лимит.";
            if (Type == Kind.Purchase && Electronics && Department != "IT") return "Электронику может покупать только IT.";
            if (Type == Kind.Leave && Amount > 14) return "Отпуск превышает 14 дней.";
            if (Type == Kind.Expense && Amount > 5000) return "Компенсация превышает 5 000 ₽.";
            return null;
        }
    }

    private readonly Request[] queue = {
        new Request(Kind.Purchase, "Александр", "IT", "Оперативная память 32 ГБ", 12000, true),
        new Request(Kind.Purchase, "Ирина", "Маркетинг", "Планшет для презентаций", 18000, true),
        new Request(Kind.Leave, "Михаил", "Логистика", "Ежегодный отпуск", 15),
        new Request(Kind.Purchase, "Анна", "Закупки", "Шкафы для архива", 50000),
        new Request(Kind.Purchase, "Виктор · директор", "Дирекция", "Массажное кресло с подогревом", 500000, director: true),
        new Request(Kind.Purchase, "Олег", "IT", "Монитор", 35000, true),
        new Request(Kind.Expense, "Дарья", "Продажи", "Билеты в командировку", 5000),
        new Request(Kind.Leave, "Елена", "HR", "Летний отпуск", 14),
        new Request(Kind.Expense, "Илья", "Бухгалтерия", "Такси после квартального отчёта", 5200),
        new Request(Kind.Purchase, "Сергей", "IT", "Сетевой коммутатор", 25001, true)
    };

    public int Total => queue.Length;
    public int Index { get; private set; }
    public int Processed { get; private set; }
    public int Errors { get; private set; }
    public int Reward => 1000 - Errors * 100;
    public int Limit => Processed >= 5 ? 25000 : 50000;
    public Request Current => queue[Index];
    public string Feedback { get; private set; }
    public string Code { get; private set; }
    public event Action Changed;

    public bool Decide(int index, bool approve)
    {
        if (index != Index || Feedback != null || Code != null) return false;
        string violation = Current.Violation(Limit);
        bool correct = approve == (violation == null);
        if (!correct) Errors++;
        Feedback = (correct ? "Верное решение. " : "Ошибка. ") +
            (violation ?? (Current.Director ? "Директор освобождён от ограничений." : "Все применимые правила соблюдены."));
        Processed++;
        if (Processed == Total) Code = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        Changed?.Invoke();
        return true;
    }

    public void Next()
    {
        if (Feedback == null || Code != null) return;
        Index++;
        Feedback = null;
        Changed?.Invoke();
    }
}