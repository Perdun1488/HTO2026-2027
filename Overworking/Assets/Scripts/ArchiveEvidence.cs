using System.Collections.Generic;

public sealed class ArchiveEvidence
{
    internal const string PressAddress = "press@outside.example";
    private static readonly string[] filenames =
    {
        "Employee_Statistics.txt", "Financial_Report.txt", "Internal_Order_07.txt", "READ_ME.txt"
    };
    private static readonly string[] english =
    {
        "Average shift length: 19 hours.\nShare of employees who left the company: 87%.\nOfficial reason for departure: voluntary resignation.",
        "Revenue from selling software to employees exceeded payroll costs.\nContinue distributing free software with malicious components.",
        "Employees must not be told what causes system failures.\nNetwork outages are part of the employee evaluation program.",
        "If you are reading this, you got the archive open.\nThey create problems on purpose and make us pay to fix them.\nSend these documents to an outside address: " + PressAddress + "\nDo not trust HR."
    };
    private static readonly string[] russian =
    {
        "Средняя продолжительность смены: 19 часов.\nДоля сотрудников, покинувших компанию: 87%.\nОфициальная причина увольнения: по собственному желанию.",
        "Доход от продажи программ сотрудникам превысил расходы на их заработную плату.\nПродолжить распространение бесплатных программ с вредоносными компонентами.",
        "Запрещено сообщать сотрудникам о происхождении системных сбоев.\nСетевые аварии являются частью программы оценки персонала.",
        "Если ты читаешь это, значит, тебе удалось открыть архив.\nОни специально создают проблемы, за устранение которых заставляют нас платить.\nОтправь эти документы на внешний адрес: " + PressAddress + "\nНе доверяй отделу кадров."
    };

    private readonly HashSet<int> found = new HashSet<int>();
    public static int Count => filenames.Length;
    public bool Unlocked { get; private set; }
    public IReadOnlyCollection<int> Found => found;
    public static string Filename(int id) => filenames[id];

    public static string KeyFromHash(string hash)
    {
        if (string.IsNullOrEmpty(hash)) return null;
        var chars = hash.ToCharArray();
        System.Array.Reverse(chars);
        return new string(chars);
    }

    public bool Unlock(string hash, string entered)
    {
        string key = KeyFromHash(hash);
        if (key != null && string.Equals(key, entered?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            Unlocked = true;
        return Unlocked;
    }

    public string Read(int id)
    {
        if (!Unlocked || (uint)id >= Count) return null;
        found.Add(id);
        return GameText.Choose(english[id], russian[id]);
    }

    public static bool IsPress(string address) =>
        string.Equals(address?.Trim(), PressAddress, System.StringComparison.OrdinalIgnoreCase);

    public bool CanSend(IReadOnlyCollection<int> attachments)
    {
        if (!Unlocked || found.Count != Count || attachments == null || attachments.Count != Count) return false;
        var distinct = new HashSet<int>(attachments);
        return distinct.SetEquals(found);
    }
}
