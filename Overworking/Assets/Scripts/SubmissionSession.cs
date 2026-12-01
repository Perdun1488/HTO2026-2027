using System;

public sealed class SubmissionSession
{
    public enum Ending { None, Good, Neutral }
    public enum Version { Missing, Draft, Previous, Current }
    public readonly struct Artifact
    {
        public readonly int CurrentVersion, Mistakes, Hints;
        public Artifact(CampaignJobSession session)
        {
            CurrentVersion = session.ArtifactVersion;
            Mistakes = session.Mistakes;
            Hints = session.HintsUsed;
        }
        public bool NeedsReview => Mistakes > 0 || Hints > 0;
    }

    public const int Count = 4;
    private readonly Artifact[] artifacts;
    private readonly Version[] selections = new Version[Count];
    private readonly bool[] reviewed = new bool[Count];
    public SubmissionSession(CampaignJobSession recovery, CampaignJobSession spreadsheet, CampaignJobSession redaction, CampaignJobSession network)
    {
        artifacts = new[] { new Artifact(recovery), new Artifact(spreadsheet), new Artifact(redaction), new Artifact(network) };
    }

    public int Revision { get; private set; }
    public bool Checked { get; private set; }
    public Ending Result { get; private set; }
    public int Bonus => Result == Ending.Good ? 2000 : Result == Ending.Neutral ? 1000 : 0;
    public Artifact At(int slot) => artifacts[slot];
    public Version Selection(int slot) => selections[slot];
    public bool IsCorrect(int slot) => At(slot).CurrentVersion > 0 && Selection(slot) == Version.Current;
    public bool HasWarning(int slot) => At(slot).NeedsReview && !reviewed[slot];

    public int Warnings => CountMatching(HasWarning);
    public int Issues => CountMatching(slot => !IsCorrect(slot));
    private int CountMatching(Func<int, bool> predicate)
    {
        int count = 0;
        for (int i = 0; i < Count; i++) if (predicate(i)) count++;
        return count;
    }

    public void Select(int slot, Version version)
    {
        if (Result != Ending.None || (uint)slot >= Count || (uint)version > (uint)Version.Current ||
            version == selections[slot] || version == Version.Current && At(slot).CurrentVersion == 0) return;
        selections[slot] = version;
        Checked = false;
        Revision++;
    }

    public bool Review(int slot, Version version)
    {
        if (Result != Ending.None || (uint)slot >= Count || !HasWarning(slot) ||
            version != Version.Current || At(slot).CurrentVersion == 0) return false;
        reviewed[slot] = true;
        Checked = false;
        Revision++;
        return true;
    }

    public void Check()
    {
        if (Result != Ending.None) return;
        Checked = true;
        Revision++;
    }

    internal bool Submit()
    {
        if (!Checked || Result != Ending.None || Issues > 0) return false;
        Result = Warnings > 0 ? Ending.Neutral : Ending.Good;
        Revision++;
        return true;
    }
}
