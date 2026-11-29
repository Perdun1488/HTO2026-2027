using System;
using System.Collections.Generic;
using UnityEngine;

public class ArchivePuzzle
{
    private int secret = UnityEngine.Random.Range(0, 64);
    private float deadline;
    private string pending;
    public bool Busy => pending != null;
    public string Hash { get; private set; }
    public int Attempts { get; private set; }
    public string History { get; private set; } = "";
    public event Action Changed;

    public bool Submit(string guess)
    {
        Resolve();
        if (Busy || Hash != null || guess == null || guess.Length != 6) return false;
        foreach (char bit in guess) if (bit != '0' && bit != '1') return false;
        pending = guess;
        deadline = Time.realtimeSinceStartup + 2f;
        Changed?.Invoke();
        return true;
    }

    public void Resolve()
    {
        if (!Busy || Time.realtimeSinceStartup < deadline) return;
        string code = Convert.ToString(secret, 2).PadLeft(6, '0');
        int match = 0;
        for (int i = 0; i < code.Length; i++) if (pending[i] == code[i]) match++;
        Attempts++;
        History += pending + GameText.Get("   Match: ") + match + "/6\n";
        pending = null;
        if (match == 6) Hash = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        else if (Attempts == 8)
        {
            secret = (secret + UnityEngine.Random.Range(1, 64)) % 64;
            Attempts = 0;
            History = GameText.Get("Match: ") + match + GameText.Get("/6\nNew password generated.\n");
        }
        Changed?.Invoke();
    }
}