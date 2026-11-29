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
            if (Type == Kind.Purchase && Amount > limit) return GameText.Get("The purchase exceeds the spending limit.");
            if (Type == Kind.Purchase && Electronics && Department != "IT") return GameText.Get("Only IT can purchase electronic equipment.");
            if (Type == Kind.Leave && Amount > 14) return GameText.Get("Leave exceeds the 14-day limit.");
            if (Type == Kind.Expense && Amount > 5000) return GameText.Get("Reimbursement exceeds the 5,000 ₽ limit.");
            return null;
        }
    }

    private readonly Request[] queue = {
        new Request(Kind.Purchase, "Alexander", "IT", "32 GB of RAM", 12000, true),
        new Request(Kind.Purchase, "Irina", "Marketing", "Presentation tablet", 18000, true),
        new Request(Kind.Leave, "Mikhail", "Logistics", "Annual leave", 15),
        new Request(Kind.Purchase, "Anna", "Procurement", "Filing cabinets", 50000),
        new Request(Kind.Purchase, "Viktor · Director", "Executive Office", "Heated massage chair", 500000, director: true),
        new Request(Kind.Purchase, "Oleg", "IT", "Monitor", 35000, true),
        new Request(Kind.Expense, "Daria", "Sales", "Business trip tickets", 5000),
        new Request(Kind.Leave, "Elena", "HR", "Summer leave", 14),
        new Request(Kind.Expense, "Ilya", "Accounting", "Taxi home after quarterly reporting", 5200),
        new Request(Kind.Purchase, "Sergey", "IT", "Network switch", 25001, true)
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
        Feedback = (correct ? GameText.Get("Correct decision. ") : GameText.Get("Incorrect decision. ")) +
            (violation ?? (Current.Director ? GameText.Get("The director is exempt from these restrictions.") : GameText.Get("The request meets all applicable rules.")));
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