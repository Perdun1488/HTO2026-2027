using System;
using UnityEngine;

public abstract class CampaignJobSession
{
    public int Mistakes { get; private set; }
    public int HintsUsed { get; private set; }
    public int Revision { get; private set; }
    public string Code { get; private set; }
    public bool HintVisible { get; private set; }
    public bool CanHint => Code == null && Mistakes >= 2 && !HintVisible;
    public abstract int ArtifactVersion { get; }

    public void RevealHint()
    {
        if (!CanHint) return;
        HintsUsed++;
        HintVisible = true;
        Touch();
    }

    protected void Touch() => Revision++;

    protected void Reject()
    {
        Mistakes++;
        HintVisible = false;
        Touch();
    }

    protected void NextPhase()
    {
        HintVisible = false;
        Touch();
    }

    protected void Finish(string prefix)
    {
        if (Code != null) return;
        Code = prefix + "-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        NextPhase();
    }

    protected static void Shuffle<T>(T[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
