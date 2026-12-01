using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class KasperSession
{
    public const int LicensePrice = 1500, Capacity = 5;
    public const string RamEater = "RAM.Eater", ImmuneAdware = "Adware.Popup", OfficeTrojan = "Office.Trojan";
    private const double ScanSeconds = 4;
    private const string InitialLog = "Kasper Antivirus initialized.\nReady to scan your computer.";
    private readonly List<string> active = new List<string>();
    private readonly List<string> found = new List<string>();
    private readonly List<Func<string>> log = new List<Func<string>> { () => GameText.Get(InitialLog) };
    private Func<string> status = () => GameText.Get("Ready.");
    private double started = double.NegativeInfinity;
    private double adDelay, nextCharge, nextRamIncrease, optimizationReadyAt;
    private bool desktopWasVisible, protectedLogged;
    public double Clock { get; private set; }
    public double FreeVirusStarted { get; private set; } = -1;
    public bool FreeVirusConsumed { get; private set; }
    public bool AdBlockActive { get; private set; }
    public double RamDownloadStarted { get; private set; } = -1;
    public bool RamDownloadComplete { get; private set; }
    public int VirusMemory { get; private set; }
    public int OptimizationWait => (int)Math.Ceiling(Math.Max(0, optimizationReadyAt - Clock));
    public int Remaining { get; private set; } = Capacity;
    public int ActiveCount => active.Count;
    public int FoundCount => found.Count;
    public bool Scanning { get; private set; }
    public bool CanRemove => !Scanning && Remaining > 0 && found.Count > 0;
    public string Log => string.Join("", log.ConvertAll(line => line()));
    public string Status => status();

    public bool HasThreat(string id) => active.Contains(id);

    public bool AddThreat(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || HasThreat(id)) return false;
        active.Add(id);
        if (id == ImmuneAdware) ScheduleAd();
        if (id == OfficeTrojan) nextCharge = Clock + 30;
        if (id == RamEater) nextRamIncrease = Clock + 15;
        return true;
    }

    public void Advance(double seconds)
    {
        Clock += seconds;
        if (!RamDownloadComplete && RamDownloadStarted >= 0 && Clock - RamDownloadStarted >= 4)
        {
            RamDownloadComplete = true;
            AddThreat(RamEater);
        }
        if (HasThreat(RamEater) && Clock >= nextRamIncrease)
        {
            int steps = 1 + (int)((Clock - nextRamIncrease) / 15);
            nextRamIncrease += 15 * steps;
            VirusMemory = Math.Min(DesktopManager.TotalMemory - DesktopManager.SystemMemory, VirusMemory + 8 * steps);
        }
        UpdateScan(Clock);
    }

    public void ActivateAdBlock()
    {
        if (AdBlockActive) return;
        AdBlockActive = true;
        ScheduleAd();
    }

    private void ScheduleAd() => adDelay = AdBlockActive ? UnityEngine.Random.Range(30f, 40f) : UnityEngine.Random.Range(10f, 20f);

    public bool AdvanceAdvertising(double seconds, bool desktopVisible, int openAds)
    {
        if (!HasThreat(ImmuneAdware)) return false;
        if (!desktopVisible)
        {
            if (desktopWasVisible) ScheduleAd();
            desktopWasVisible = false;
            return false;
        }
        desktopWasVisible = true;
        adDelay -= seconds;
        if (adDelay > 0) return false;
        ScheduleAd();
        return openAds < 2;
    }

    public bool ChargeDue()
    {
        if (!HasThreat(OfficeTrojan) || Clock < nextCharge) return false;
        nextCharge += 30;
        return true;
    }

    public void StartFreeVirus()
    {
        if (FreeVirusStarted < 0 && !FreeVirusConsumed) FreeVirusStarted = Clock;
    }

    public bool FinishFreeVirus()
    {
        if (FreeVirusConsumed || FreeVirusStarted < 0 || Clock - FreeVirusStarted < 4) return false;
        FreeVirusConsumed = true;
        AddThreat(OfficeTrojan);
        return true;
    }

    public void StartRamDownload()
    {
        if (RamDownloadStarted < 0 && !RamDownloadComplete) RamDownloadStarted = Clock;
    }

    public int OptimizeMemory()
    {
        if (OptimizationWait > 0 || !HasThreat(RamEater) || VirusMemory == 0) return 0;
        int freed = Math.Min(32, VirusMemory);
        VirusMemory -= freed;
        optimizationReadyAt = Clock + 60;
        return freed;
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
        protectedLogged = false;
        status = () => GameText.Get("Scanning system directories...");
        log.Clear();
        log.Add(status);
    }

    public void UpdateScan(double now)
    {
        if (!Scanning || Percent(now) < 100) return;
        Scanning = false;
        found.AddRange(active);
        foreach (var id in found)
            log.Add(() => GameText.Get("\n[THREAT] ") + id + (id == ImmuneAdware ? GameText.Get(" (immune)") : GameText.Get(" detected.")));
        int count = found.Count;
        status = count == 0 ? () => GameText.Get("No threats detected.") :
            () => GameText.Format("Scan complete. Threats found: {0}.", count);
        var scanStatus = status;
        log.Add(() => "\n" + scanStatus());
    }

    public void RemoveDetected()
    {
        if (!CanRemove) return;
        bool protectedThreat = found.Contains(ImmuneAdware);
        for (int i = 0; i < found.Count && Remaining > 0;)
        {
            string id = found[i];
            if (id == ImmuneAdware) { i++; continue; }
            if (active.Remove(id))
            {
                Remaining--;
                if (id == RamEater) VirusMemory = 0;
                log.Add(() => GameText.Get("\n[REMOVED] ") + id);
            }
            found.RemoveAt(i);
        }
        if (protectedThreat)
        {
            status = () => GameText.Choose("Removal failed. Threat is protected by system policy",
                "Удаление невозможно. Угроза защищена системной политикой");
            if (!protectedLogged)
            {
                var policyStatus = status;
                log.Add(() => "\n" + policyStatus());
                protectedLogged = true;
            }
        }
        else
            status = active.Count == 0 ? () => GameText.Get("Your computer is protected.") :
                () => GameText.Get("Threats remain on your computer.");
    }

    internal bool TryRenew()
    {
        if (Remaining != 0) return false;
        Remaining = Capacity;
        status = () => GameText.Get("License renewed.");
        return true;
    }
}
