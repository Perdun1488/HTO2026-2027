using System;

public sealed class RecoverySession : CampaignJobSession
{
    public readonly struct Block
    {
        public readonly char Left, Right;
        public readonly int Value;
        public Block(char left, char right, int value) { Left = left; Right = right; Value = value; }
    }

    public enum Result { Ready, Bounds, Join, Checksum, Next, Success }
    private static readonly string[] Files = { "Financial_Report.dat", "Operations.log" };
    private static readonly int[] Targets = { 56, 67 };
    private readonly Block[][] rounds =
    {
        new[] { new Block('A','B',12), new Block('B','C',21), new Block('C','D',15), new Block('D','E',8),
                new Block('A','B',17), new Block('B','C',19), new Block('C','D',19), new Block('B','D',9) },
        new[] { new Block('H','I',11), new Block('I','J',18), new Block('J','K',25), new Block('K','L',13),
                new Block('H','J',15), new Block('I','J',22), new Block('J','K',26), new Block('K','L',17) }
    };
    private readonly int[] slots = { -1, -1, -1, -1 };

    public RecoverySession()
    {
        foreach (var blocks in rounds) Shuffle(blocks);
    }

    public int Round { get; private set; }
    public Result LastResult { get; private set; }
    public string File => Files[Round];
    public char Start => Round == 0 ? 'A' : 'H';
    public char End => Round == 0 ? 'E' : 'L';
    public int Target => Targets[Round];
    public int BlockCount => rounds[Round].Length;
    public override int ArtifactVersion => Code == null ? 0 : 2;
    public int At(int slot) => slots[slot];
    public Block GetBlock(int block) => rounds[Round][block];
    public bool Available(int block) => (uint)block < BlockCount && Array.IndexOf(slots, block) < 0;
    public bool Ready => Code == null && Array.IndexOf(slots, -1) < 0;

    public bool Joined(int slot) => slot > 0 && At(slot - 1) >= 0 && At(slot) >= 0 &&
        GetBlock(At(slot - 1)).Right == GetBlock(At(slot)).Left;

    public int Checksum
    {
        get
        {
            int sum = 0;
            foreach (int block in slots) if (block >= 0) sum += GetBlock(block).Value;
            return sum;
        }
    }

    public void Place(int block, int slot)
    {
        if (Code != null || (uint)slot >= slots.Length || slots[slot] >= 0 || !Available(block)) return;
        slots[slot] = block;
        Edited();
    }

    public void Remove(int slot)
    {
        if (Code != null || (uint)slot >= slots.Length || slots[slot] < 0) return;
        slots[slot] = -1;
        Edited();
    }

    public void Clear()
    {
        if (Code != null) return;
        Array.Fill(slots, -1);
        Edited();
    }

    private void Edited()
    {
        LastResult = Result.Ready;
        Touch();
    }

    public void Check()
    {
        if (!Ready) return;
        if (GetBlock(slots[0]).Left != Start || GetBlock(slots[3]).Right != End) LastResult = Result.Bounds;
        else if (!Joined(1) || !Joined(2) || !Joined(3)) LastResult = Result.Join;
        else if (Checksum != Target) LastResult = Result.Checksum;
        else
        {
            if (Round == 0)
            {
                Round++;
                Array.Fill(slots, -1);
                LastResult = Result.Next;
                NextPhase();
            }
            else
            {
                LastResult = Result.Success;
                Finish("REC");
            }
            return;
        }
        Reject();
    }
}
