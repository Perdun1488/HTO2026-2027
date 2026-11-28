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
    public string Log { get; private set; } = "Kasper Antivirus initialized.\nReady to scan your computer.";
    public string Status { get; private set; } = "Ready.";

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
        Status = "Scanning system directories...";
        Log = Status;
    }

    public void UpdateScan(double now)
    {
        if (!Scanning || Percent(now) < 100) return;
        Scanning = false;
        found.AddRange(active);
        foreach (var id in found) Log += "\n[THREAT] " + id + (id == ImmuneAdware ? " (immune)" : " detected.");
        Status = found.Count == 0 ? "No threats detected." : $"Scan complete. Threats found: {found.Count}.";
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
                Log += "\n[REMOVED] " + id;
            }
            found.RemoveAt(i);
        }
        Status = active.Count == 0 ? "Your computer is protected." : "Threats remain on your computer.";
    }

    internal bool TryRenew()
    {
        if (Remaining != 0) return false;
        Remaining = Capacity;
        Status = "License renewed.";
        return true;
    }
}