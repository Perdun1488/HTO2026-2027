using System;
using System.Collections.Generic;

public sealed class KasperSession
{
    public const int LicensePrice = 1500, Capacity = 5;
    public const string RamEater = "RAM.Eater", ImmuneAdware = "Adware.Popup";
    private const double ScanSeconds = 4;
    private readonly List<string> active = new List<string>();
    private readonly List<string> found = new List<string>();
    private double started = double.NegativeInfinity;
    public int Remaining { get; private set; } = Capacity;
    public int ActiveCount => active.Count;
    public int FoundCount => found.Count;
    public bool Scanning { get; private set; }
    public bool CanRemove => !Scanning && Remaining > 0 && found.Exists(id => id != ImmuneAdware);
    public string Log { get; private set; } = GameText.Get("Kasper Antivirus initialized.\nReady to scan your computer.");
    public string Status { get; private set; } = GameText.Get("Ready.");

    public bool HasThreat(string id) => active.Contains(id);
    public void AddThreat(string id)
    {
        if (!string.IsNullOrWhiteSpace(id) && !HasThreat(id)) active.Add(id);
    }

    public int WaitSeconds(double now) => Remaining > 0 ? 0 : (int)Math.Ceiling(Math.Max(0, started + 60 - now));
    public int Percent(double now) => double.IsNegativeInfinity(started) ? 0 :
        (int)Math.Min(100, Math.Max(0, (now - started) * 100 / ScanSeconds));

    public void StartScan(double now)
    {
        if (Scanning || WaitSeconds(now) > 0) return;
        started = now;
        Scanning = true;
        found.Clear();
        Status = GameText.Get("Scanning system directories...");
        Log = Status;
    }

    public void UpdateScan(double now)
    {
        if (!Scanning || Percent(now) < 100) return;
        Scanning = false;
        found.AddRange(active);
        foreach (var id in found) Log += GameText.Get("\n[THREAT] ") + id + (id == ImmuneAdware ? GameText.Get(" (immune)") : GameText.Get(" detected."));
        Status = found.Count == 0 ? GameText.Get("No threats detected.") : GameText.Format("Scan complete. Threats found: {0}.", found.Count);
        Log += "\n" + Status;
    }

    public void RemoveDetected()
    {
        if (!CanRemove) return;
        for (int i = 0; i < found.Count && Remaining > 0;)
        {
            string id = found[i];
            if (id == ImmuneAdware) { i++; continue; }
            if (active.Remove(id))
            {
                Remaining--;
                Log += GameText.Get("\n[REMOVED] ") + id;
            }
            found.RemoveAt(i);
        }
        Status = active.Count == 0 ? GameText.Get("Your computer is protected.") : GameText.Get("Threats remain on your computer.");
    }

    internal bool TryRenew()
    {
        if (Remaining != 0) return false;
        Remaining = Capacity;
        Status = GameText.Get("License renewed.");
        return true;
    }
}