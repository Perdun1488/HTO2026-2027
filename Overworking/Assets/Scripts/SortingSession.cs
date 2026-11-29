using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class SortingSession
{
    public static readonly string[] Folders = { "Documents", "Images", "Audio", "Archives", "Confidential", "Quarantine" };
    private static readonly string[][] Pools = {
        new[] { "Salary_2026_FINAL_FINAL.xlsx", "HowToFireIntern.pdf", "Minutes.docx", "Invoice.xlsx", "LunchPolicy.pdf", "Expenses.docx", "Roster.xlsx", "Report.pdf" },
        new[] { "DefinitelyNotVirus.png", "Cat.png", "Office.jpg", "Parking.jpg", "Logo.png", "Portrait.jpg", "Badge.png" },
        new[] { "BossSinging.mp3", "Meeting.wav", "HoldMusic.ogg", "Memo.mp3", "Printer.wav", "Jingle.ogg" },
        new[] { "Backup.zip", "Invoices.7z", "Photos.rar", "Reports.zip" },
        new[] { "PRIVATE_Bonus.xlsx", "PRIVATE_Contract.pdf", "PRIVATE_Roster.docx" },
        new[] { "Salary.xlsx.exe", "Cat.png.scr", "Update.bat" }
    };
    private static readonly int[][] Plans = {
        new[] {0,0,1,1,2,2}, new[] {0,0,1,2,3,3}, new[] {0,1,2,3,4,5}
    };
    private readonly HashSet<string> used = new HashSet<string>();
    private readonly int[] expected = new int[6];
    public readonly string[] Files = new string[6];
    public readonly int[] Assigned = new int[6];
    public int Round { get; private set; }
    public int FolderCount => Round == 1 ? 3 : Round == 2 ? 4 : 6;
    public int Count => Array.FindAll(Assigned, folder => folder >= 0).Length;
    public string Message { get; private set; }
    public string Code { get; private set; }
    public event Action Changed;

    public SortingSession() { NextRound(); }

    private void NextRound()
    {
        Round++;
        Message = Round == 1 ? GameText.Get("The intern mixed up the files. Sort them by file extension.") :
            Round == 2 ? GameText.Get("Finished already? Great. You're in charge of archives now, too.") :
            GameText.Get("You've been promoted to security specialist. PRIVATE_ → Confidential. .exe, .scr, .bat → Quarantine.");
        Array.Copy(Plans[Round - 1], expected, 6);
        for (int i = 0; i < 6; i++)
        {
            int j = Random.Range(i, 6);
            int temp = expected[i]; expected[i] = expected[j]; expected[j] = temp;
        }
        for (int i = 0; i < 6; i++)
        {
            var choices = Array.FindAll(Pools[expected[i]], name => !used.Contains(name));
            Files[i] = choices[Random.Range(0, choices.Length)];
            used.Add(Files[i]);
            Assigned[i] = -1;
        }
    }

    public void Drop(int round, int file, int folder)
    {
        if (Code != null || round != Round || file < 0 || file >= 6 ||
            folder < 0 || folder >= FolderCount || Assigned[file] >= 0) return;
        Assigned[file] = folder;
        if (Count == 6)
        {
            int errors = 0;
            for (int i = 0; i < 6; i++)
                if (Assigned[i] != expected[i]) { Assigned[i] = -1; errors++; }
            if (errors > 0) Message = GameText.Get("Files returned: ") + errors + GameText.Get(". Check the folders and try again.");
            else if (Round < 3) NextRound();
            else Code = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }
        Changed?.Invoke();
    }
}