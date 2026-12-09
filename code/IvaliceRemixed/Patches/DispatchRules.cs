namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's Dispatch Missions rules (its tavern's events 0xC7 and 0xDF-0xE9; docs/analysis/dispatch-missions-plan.md),
/// for the native Dispatch view (<see cref="TavernStorage"/>): what a group costs, how long it's away, its odds, and
/// what its report gives and changes. The roster records are the remaster's (0x258 bytes a unit).
/// </summary>
internal static unsafe class DispatchRules
{
    // The remaster's roster record (docs/REMASTER.md, "A roster unit's fields"; the PS1's offsets in brackets).
    internal const int Sprite = 0x00, Empty = 0x01, Job = 0x02, Gender = 0x04, Exp = 0x1C /* 0x15 */,
                       Level = 0x1D /* 0x16 */, Brave = 0x1E /* 0x17 */, Faith = 0x1F /* 0x18 */,
                       RawStats = 0x20 /* 0x19 */, Unlocked = 0x2F, Learned = 0x32, JobLevels = 0x74 /* 0x64 */,
                       JobJp = 0x80 /* 0x6E */, TotalJp = 0xAE /* 0x96 */, UnlockExtra = 0x121;
    internal const int Man = 0x80, Woman = 0x40, Monster = 0x20, MaxJp = 9999, Generic = 0x4A, GenericJobs = 20;
    /// <summary>A job record's growths (the remaster's, 0x31 bytes: the PS1's +0x0D, +0x0F, ... one byte on).</summary>
    internal const int JobGrowths = 0x0E;

    /// <summary>A Proposition (0xC7's SWITCH, 18E02B-18EFCA): its price, its reward (0 none; else a treasure, a wonder
    /// or an item set, 0x71 Eureka's spin), the level, Brave or Faith (bit 7, in the low 7 bits) and the four jobs it
    /// wants (the PS1's ids).</summary>
    internal readonly record struct Mission(int Cost, int Reward, int Level, int BraveFaith, byte[] Jobs);

    /// <summary>The 92 Propositions, mission 1 first.</summary>
    internal static readonly Mission[] Missions =
    [
        new(250, 0x00, 7, 0xBC, [0x4A, 0x4C, 0x57, 0x4D]), // 0x01
        new(250, 0x00, 8, 0x3C, [0x50, 0x4F, 0x4B, 0x51]), // 0x02
        new(600, 0x04, 14, 0xC1, [0x55, 0x4D, 0x56, 0x5C]), // 0x03
        new(600, 0x00, 14, 0x41, [0x55, 0x57, 0x58, 0x4D]), // 0x04
        new(600, 0x06, 15, 0xC1, [0x4E, 0x52, 0x4D, 0x4B]), // 0x05
        new(1500, 0x00, 20, 0x46, [0x54, 0x51, 0x5B, 0x4A]), // 0x06
        new(1500, 0x00, 21, 0xC6, [0x51, 0x52, 0x5B, 0x4D]), // 0x07
        new(1500, 0x00, 22, 0xC6, [0x4F, 0x51, 0x37, 0x4D]), // 0x08
        new(5000, 0x0C, 28, 0xCB, [0x5C, 0x50, 0x52, 0x5B]), // 0x09
        new(5000, 0x00, 29, 0x4B, [0x56, 0x58, 0x53, 0x51]), // 0x0A
        new(5000, 0x11, 30, 0xCB, [0x55, 0x4D, 0x57, 0x4E]), // 0x0B
        new(15000, 0x00, 45, 0xD0, [0x5A, 0x4B, 0x55, 0x4E]), // 0x0C
        new(15000, 0x19, 46, 0xD0, [0x4D, 0x50, 0x37, 0x54]), // 0x0D
        new(15000, 0x12, 47, 0x50, [0x52, 0x5B, 0x58, 0x55]), // 0x0E
        new(15000, 0x17, 48, 0x50, [0x4B, 0x54, 0x59, 0x5C]), // 0x0F
        new(15000, 0x00, 49, 0x50, [0x5B, 0x58, 0x4D, 0x5B]), // 0x10
        new(200, 0x00, 5, 0x3C, [0x4C, 0x4B, 0x50, 0x51]), // 0x11
        new(200, 0x00, 5, 0xBC, [0x4B, 0x51, 0x4D, 0x59]), // 0x12
        new(200, 0x00, 6, 0xBC, [0x55, 0x5C, 0x4B, 0x4A]), // 0x13
        new(500, 0x00, 12, 0xC1, [0x4E, 0x4A, 0x4F, 0x54]), // 0x14
        new(500, 0x0B, 13, 0x41, [0x4B, 0x4D, 0x4A, 0x4E]), // 0x15
        new(3500, 0x00, 25, 0x46, [0x4B, 0x50, 0x5A, 0x56]), // 0x16
        new(3500, 0x1F, 26, 0x46, [0x56, 0x53, 0x4F, 0x50]), // 0x17
        new(3500, 0x18, 27, 0xC6, [0x5B, 0x56, 0x51, 0x4E]), // 0x18
        new(5000, 0x00, 28, 0x4B, [0x37, 0x57, 0x59, 0x4D]), // 0x19
        new(5000, 0x01, 29, 0xCB, [0x58, 0x57, 0x4D, 0x5C]), // 0x1A
        new(5000, 0x00, 30, 0xCB, [0x5B, 0x52, 0x5A, 0x56]), // 0x1B
        new(5000, 0x00, 31, 0x4B, [0x57, 0x4B, 0x4D, 0x52]), // 0x1C
        new(12000, 0x1C, 40, 0xD0, [0x4A, 0x4F, 0x57, 0x59]), // 0x1D
        new(12000, 0x00, 41, 0x50, [0x55, 0x54, 0x56, 0x58]), // 0x1E
        new(12000, 0x07, 42, 0x50, [0x51, 0x5C, 0x5B, 0x4F]), // 0x1F
        new(12000, 0x00, 43, 0xD0, [0x50, 0x57, 0x53, 0x5A]), // 0x20
        new(12000, 0x00, 44, 0xD0, [0x5C, 0x55, 0x4D, 0x5A]), // 0x21
        new(200, 0x3B, 5, 0xBC, [0x50, 0x4B, 0x51, 0x5B]), // 0x22
        new(200, 0x3E, 6, 0x3C, [0x4B, 0x54, 0x58, 0x4F]), // 0x23
        new(700, 0x32, 16, 0x41, [0x4F, 0x50, 0x55, 0x53]), // 0x24
        new(700, 0x33, 17, 0xC1, [0x59, 0x4D, 0x52, 0x4F]), // 0x25
        new(700, 0x3F, 18, 0x41, [0x4F, 0x51, 0x58, 0x53]), // 0x26
        new(1500, 0x37, 20, 0xC6, [0x5B, 0x53, 0x57, 0x54]), // 0x27
        new(1500, 0x3A, 21, 0x46, [0x54, 0x53, 0x5A, 0x5B]), // 0x28
        new(1500, 0x3D, 22, 0xC6, [0x54, 0x53, 0x4A, 0x57]), // 0x29
        new(10000, 0x3C, 35, 0x4B, [0x52, 0x53, 0x4A, 0x57]), // 0x2A
        new(10000, 0x38, 36, 0xCB, [0x53, 0x57, 0x4C, 0x4A]), // 0x2B
        new(10000, 0x39, 236, 0xFB, [0xF2, 0xF3, 0x5F, 0x57]), // 0x2C
        new(10000, 0x36, 38, 0xCB, [0x5A, 0x52, 0x54, 0x51]), // 0x2D
        new(15000, 0x35, 45, 0x50, [0x37, 0x38, 0x58, 0x4D]), // 0x2E
        new(15000, 0x34, 236, 0xFB, [0xF2, 0xF3, 0x5F, 0x57]), // 0x2F
        new(15000, 0x30, 47, 0xD0, [0x53, 0x57, 0x5C, 0x5A]), // 0x30
        new(15000, 0x71, 48, 0xD0, [0x4E, 0x58, 0x56, 0x52]), // 0x31
        new(300, 0x0D, 10, 0x3C, [0x57, 0x58, 0x4B, 0x4C]), // 0x32
        new(300, 0x00, 11, 0xBC, [0x4E, 0x56, 0x4B, 0x53]), // 0x33
        new(600, 0x0E, 14, 0x41, [0x4D, 0x54, 0x4B, 0x4A]), // 0x34
        new(600, 0x00, 15, 0xC1, [0x4E, 0x56, 0x4F, 0x51]), // 0x35
        new(3500, 0x0F, 25, 0x46, [0x5C, 0x5B, 0x53, 0x4B]), // 0x36
        new(3500, 0x00, 26, 0x46, [0x5C, 0x4F, 0x4B, 0x53]), // 0x37
        new(3500, 0x00, 27, 0xC6, [0x54, 0x5B, 0x55, 0x50]), // 0x38
        new(7500, 0x10, 32, 0x4B, [0x55, 0x4B, 0x51, 0x50]), // 0x39
        new(7500, 0x00, 33, 0xCB, [0x54, 0x4D, 0x52, 0x5B]), // 0x3A
        new(7500, 0x00, 33, 0xCB, [0x4D, 0x4A, 0x53, 0x52]), // 0x3B
        new(7500, 0x00, 34, 0xCB, [0x5C, 0x5B, 0x4E, 0x52]), // 0x3C
        new(15000, 0x40, 45, 0x50, [0x59, 0x5B, 0x5A, 0x4B]), // 0x3D
        new(15000, 0x00, 46, 0x50, [0x5B, 0x55, 0x56, 0x4B]), // 0x3E
        new(15000, 0x00, 47, 0xD0, [0x4E, 0x56, 0x4B, 0x59]), // 0x3F
        new(15000, 0x00, 48, 0x50, [0x51, 0x56, 0x55, 0x52]), // 0x40
        new(250, 0x00, 7, 0xBC, [0x4F, 0x37, 0x59, 0x4B]), // 0x41
        new(250, 0x00, 8, 0x3C, [0x55, 0x4A, 0x50, 0x56]), // 0x42
        new(700, 0x00, 16, 0xC1, [0x59, 0x56, 0x55, 0x4F]), // 0x43
        new(700, 0x00, 17, 0x41, [0x4E, 0x4F, 0x50, 0x55]), // 0x44
        new(2500, 0x00, 23, 0xC6, [0x55, 0x38, 0x50, 0x4A]), // 0x45
        new(2500, 0x1B, 24, 0x46, [0x4A, 0x4E, 0x38, 0x59]), // 0x46
        new(7500, 0x15, 32, 0x4B, [0x4E, 0x56, 0x52, 0x5C]), // 0x47
        new(7500, 0x1A, 33, 0xCB, [0x5B, 0x54, 0x53, 0x4A]), // 0x48
        new(12000, 0x00, 40, 0xD0, [0x38, 0x5C, 0x57, 0x53]), // 0x49
        new(12000, 0x00, 41, 0x50, [0x58, 0x5C, 0x59, 0x4C]), // 0x4A
        new(12000, 0x14, 42, 0xD0, [0x5A, 0x57, 0x58, 0x54]), // 0x4B
        new(300, 0x05, 10, 0x3C, [0x51, 0x53, 0x4A, 0x54]), // 0x4C
        new(300, 0x08, 10, 0x3C, [0x59, 0x4D, 0x4B, 0x51]), // 0x4D
        new(300, 0x09, 11, 0xBC, [0x50, 0x4A, 0x52, 0x5B]), // 0x4E
        new(500, 0x00, 12, 0xC1, [0x55, 0x4C, 0x53, 0x51]), // 0x4F
        new(500, 0x03, 12, 0x41, [0x4E, 0x56, 0x58, 0x4F]), // 0x50
        new(500, 0x0A, 13, 0x41, [0x58, 0x4E, 0x5B, 0x4D]), // 0x51
        new(2500, 0x00, 23, 0xC6, [0x4C, 0x37, 0x53, 0x38]), // 0x52
        new(2500, 0x16, 23, 0x46, [0x56, 0x4E, 0x52, 0x37]), // 0x53
        new(2500, 0x1E, 24, 0xC6, [0x59, 0x57, 0x4A, 0x38]), // 0x54
        new(10000, 0x00, 35, 0xCB, [0x50, 0x53, 0x54, 0x5C]), // 0x55
        new(10000, 0x00, 36, 0xCB, [0x4A, 0x5C, 0x4E, 0x52]), // 0x56
        new(10000, 0x02, 37, 0x4B, [0x4F, 0x4D, 0x56, 0x4A]), // 0x57
        new(10000, 0x00, 38, 0xCB, [0x54, 0x4F, 0x5A, 0x50]), // 0x58
        new(12000, 0x1D, 40, 0x50, [0x58, 0x59, 0x5B, 0x50]), // 0x59
        new(12000, 0x00, 41, 0xD0, [0x59, 0x5B, 0x5A, 0x4E]), // 0x5A
        new(12000, 0x00, 42, 0x50, [0x5A, 0x5C, 0x55, 0x59]), // 0x5B
        new(12000, 0x13, 43, 0x50, [0x37, 0x54, 0x5C, 0x4F]), // 0x5C
    ];

    /// <summary>The six kinds (Salvaging, Mining, Exploration, Combat, Investigation, Odd Jobs): each kind's first
    /// mission, and the missions in each of its five sets (0xC7's set table, 18F6F5).</summary>
    internal static readonly int[] KindFirst = [0x01, 0x11, 0x22, 0x32, 0x41, 0x4C, 0x5D];
    internal static readonly int[][] SetSizes =
    [
        [2, 3, 3, 3, 5], [3, 2, 3, 4, 5], [2, 3, 3, 4, 4], [2, 2, 3, 4, 4], [2, 2, 2, 2, 3], [3, 3, 3, 4, 4],
    ];
    internal const int Salvaging = 0, Mining = 1, Exploration = 2, Combat = 3, Investigation = 4, OddJobs = 5;
    /// <summary>ReMixed's group records (0x80057EEC): eight.</summary>
    internal const int MostGroups = 8;
    internal const int FirstStateVariable = 0x35F, Open = 0, Out = 0xA, Done = 0xC;

    internal static int KindOf(int mission)
    {
        for (var k = 0; k < 6; k++)
            if (mission < KindFirst[k + 1])
                return k;
        return -1;
    }

    /// <summary>A kind's missions' states added up (0xC7, 18F13B): 0 open, 0xA out, 0xC done.</summary>
    internal static int StateSum(int kind, Func<int, int> state)
    {
        var sum = 0;
        for (var m = KindFirst[kind]; m < KindFirst[kind + 1]; m++)
            sum += state(FirstStateVariable + m);
        return sum;
    }

    /// <summary>A kind's level (0xC7, 18F206): how many of its sets, from the first, are finished; a set counts as
    /// finished while the states' sum reaches 12 a mission through it (an out mission's 10 doesn't).</summary>
    internal static int KindLevel(int kind, Func<int, int> state)
    {
        var sum = StateSum(kind, state);
        var through = 0;
        for (var s = 0; s < 5; s++)
        {
            through += SetSizes[kind][s];
            if (sum < 12 * through)
                return s;
        }
        return 5;
    }

    /// <summary>A Proposition's kind's level once <paramref name="mission"/> is done (0xE9 LABEL 50: its state 0xC, the
    /// kind's states added up again), when that's higher than with the states as they are; else 0.</summary>
    internal static int LevelAfter(int mission, Func<int, int> state)
    {
        var kind = KindOf(mission);
        if (kind < 0)
            return 0;
        var before = KindLevel(kind, state);
        var after = KindLevel(kind, id => id == FirstStateVariable + mission ? Done : state(id));
        return after > before ? after : 0;
    }

    /// <summary>How many of a kind's sets the story allows (0xC7, 18F4C1, by var 0x6F). Below section 5 Combat's is
    /// left holding its states' sum (0xC7 clears the others but not it), 0 while none of its missions can be taken.</summary>
    internal static int SetCap(int kind, int story, Func<int, int> state)
    {
        var caps = new int[6];
        caps[Combat] = StateSum(Combat, state);
        (int Story, int Kind, int Cap)[] rules =
        [
            (3, Mining, 1), (3, Exploration, 1), (4, Salvaging, 1), (4, Investigation, 1), (5, Combat, 1),
            (5, OddJobs, 1), (6, Mining, 2), (6, OddJobs, 2), (7, Salvaging, 2), (7, Combat, 2), (8, Exploration, 2),
            (8, Investigation, 2), (9, Salvaging, 3), (9, Exploration, 3), (0xA, Investigation, 3), (0xA, OddJobs, 3),
            (0xB, Mining, 3), (0xB, Combat, 3), (0xC, Salvaging, 4), (0xC, Mining, 4), (0xD, Combat, 4),
            (0xD, Investigation, 4), (0xE, Exploration, 4), (0xE, Combat, 4), (0xF, Mining, 5), (0xF, Investigation, 5),
            (0xF, OddJobs, 5), (0x10, Salvaging, 5), (0x10, Exploration, 5), (0x10, Combat, 5),
        ];
        foreach (var rule in rules)
            if (story >= rule.Story)
                caps[rule.Kind] = rule.Cap;
        return caps[kind];
    }

    /// <summary>The set a kind offers (0-based), or -1: the next unfinished one while the story allows it.</summary>
    internal static int OfferedSet(int kind, int story, Func<int, int> state)
    {
        var level = KindLevel(kind, state);
        return level < 5 && level < SetCap(kind, story, state) ? level : -1;
    }

    /// <summary>The first mission of a kind's set and how many it has.</summary>
    internal static (int First, int Count) SetMissions(int kind, int set)
    {
        var first = KindFirst[kind];
        for (var s = 0; s < set; s++)
            first += SetSizes[kind][s];
        return (first, SetSizes[kind][set]);
    }

    /// <summary>A report's base gil by the story section (0xC7, 18F8E7).</summary>
    internal static int BaseGil(int story) => story switch
    {
        3 => 200, 4 => 250, 5 => 300, 6 => 500, 7 => 600, 8 => 700, 9 => 1250, 0xA => 1500, 0xB => 2000,
        0xC => 2500, 0xD => 3000, 0xE => 4000, 0xF => 5000, 0x10 => 5500, _ => 150,
    };

    /// <summary>This sign's contest (0xE5, 1CA5DE: by month × 0x100 + day): 0xA1-0xA6 Aries to Virgo, 0xB1-0xB6 Libra
    /// to Pisces.</summary>
    internal static int ContestOf(int month, int day)
    {
        var date = month * 0x100 + day;
        (int Until, int Contest)[] signs =
        [
            (0x113, 0xB4), (0x212, 0xB5), (0x314, 0xB6), (0x413, 0xA1), (0x514, 0xA2), (0x614, 0xA3), (0x716, 0xA4),
            (0x816, 0xA5), (0x916, 0xA6), (0xA16, 0xB1), (0xB15, 0xB2), (0xC15, 0xB3),
        ];
        foreach (var sign in signs)
            if (date <= sign.Until)
                return sign.Contest;
        return 0xB4;
    }

    /// <summary>What Jobs, Special Training and Contests cost by the story section (0xE5 FUNCTION 30, 1CB1D3); 100
    /// outside sections 3-0x10.</summary>
    internal static int Price(int story) => story switch
    {
        3 => 200, 4 => 250, 5 => 300, 6 => 500, 7 => 600, 8 => 700, 9 => 1500, 0xA => 2500, 0xB => 3500,
        0xC => 5000, 0xD => 7500, 0xE => 10000, 0xF => 12000, 0x10 => 15000, _ => 100,
    };

    /// <summary>A price less 10% a Salvaging level, on every kind (0xE5 1CAE1D and the others).</summary>
    internal static int Discounted(int cost, int salvaging) => cost - cost * salvaging / 10;

    /// <summary>What sending costs: a Proposition its set's price (its missions all have it), anything else the
    /// story section's; then the Salvaging discount.</summary>
    internal static int Cost(string kind, int mission, int story, Func<int, int> state) =>
        Discounted(kind == "Proposition" ? Missions[mission - 1].Cost : Price(story), KindLevel(Salvaging, state));

    /// <summary>Days away: a group starts with the Exploration level's days already out, of 7 (0xE6 1CD24A).</summary>
    internal static int Days(Func<int, int> state) => 7 - KindLevel(Exploration, state);

    /// <summary>The most units a group takes: three, but a Job one before section 5 and two before 9 (0xE5 1CAFA1).</summary>
    internal static int MaxUnits(string kind, int story) => kind == "Job" ? story < 5 ? 1 : story < 9 ? 2 : 3 : 3;

    /// <summary>Propositions, Jobs and Contests need a human in the group (0xE6 1CCF78); Special Training doesn't.</summary>
    internal static bool NeedsHuman(string kind) => kind is "Proposition" or "Job" or "Contest";

    internal static bool IsHuman(byte* unit) => (unit[Gender] & (Man | Woman)) != 0;

    /// <summary>The level a pass-or-fail mission has in place of one (0x2C and 0x2F).</summary>
    internal const int Requirement = 0xEC;

    /// <summary>A unit's job as ReMixed numbers it, for the missions' wanted jobs: the remaster's Dark Knight (0xA0) is
    /// ReMixed's (0x37 and 0x5B, one job to it), its Bard (0x5B) ReMixed's men's Bard (0x38); ReMixed's Dark Knights
    /// are one job (0xD0) when compared (0xE6 1CC53A).</summary>
    internal static int RemixedJob(int job) => job switch { 0xA0 => 0xD0, 0x5B => 0x38, _ => job };

    private static int Wanted(int job) => job is 0x37 or 0x5B ? 0xD0 : job;

    /// <summary>A Proposition's odds (0xE6 FUNCTION 03, 1CC53A): 15 a unit, 20 for each preference any unit meets
    /// (the level, the Brave or Faith, and any of the four jobs together: a special character's own job counts as the
    /// Squire, a monster meets any), 3 an Investigation level; at most 100. A pass-or-fail mission is 100 or 0.</summary>
    internal static int Odds(int mission, ReadOnlySpan<byte> slots, byte* roster, Func<int, int> state)
    {
        var wanted = Missions[mission - 1];
        if (wanted.Level == Requirement)
            return RequirementMet(slots, roster) ? 100 : 0;
        bool level = false, braveFaith = false, job = false;
        var units = 0;
        foreach (var slot in slots)
        {
            if (slot >= UnitTables.RosterSlots)
                continue;
            var unit = roster + slot * UnitTables.RosterSize;
            if (unit[Empty] == 0xFF)
                continue;
            units++;
            var own = RemixedJob(unit[Job]);
            if (own <= 0x49 && own != 0x38)
                own = Generic;
            foreach (var each in wanted.Jobs)
                job |= own == Wanted(each);
            job |= IsMonsterJob(unit[Job]);
            level |= wanted.Level <= unit[Level];
            var faith = (wanted.BraveFaith & 0x80) != 0;
            var stat = unit[faith ? Faith : Brave];
            braveFaith |= stat == 0 || stat >= (wanted.BraveFaith & 0x7F);
        }
        var odds = 15 * units + 20 * ((level ? 1 : 0) + (braveFaith ? 1 : 0) + (job ? 1 : 0))
                   + 3 * KindLevel(Investigation, state);
        return Math.Min(odds, 100);
    }

    /// <summary>A monster's job (ReMixed's: 0x5E on, its Dark Knight's 0xD0 aside; the remaster's Onion Knight, 0xA1,
    /// which ReMixed doesn't have, isn't one).</summary>
    internal static bool IsMonsterJob(int job) => job >= 0x5E && job is not (0xA0 or 0xA1 or 0xD0);

    /// <summary>A pass-or-fail mission (0xE6 1CC1AA): met by a unit in job 0x5F or 0x57, or a human with movement
    /// ability 0x1EC, 0x1FB, 0x1F2 or 0x1F3.</summary>
    internal static bool RequirementMet(ReadOnlySpan<byte> slots, byte* roster)
    {
        foreach (var slot in slots)
        {
            if (slot >= UnitTables.RosterSlots)
                continue;
            var unit = roster + slot * UnitTables.RosterSize;
            if (unit[Empty] == 0xFF)
                continue;
            if (unit[Job] is 0x5F or 0x57)
                return true;
            if (IsHuman(unit) && *(ushort*)(unit + Movement) is 0x1EC or 0x1FB or 0x1F2 or 0x1F3)
                return true;
        }
        return false;
    }

    internal const int Movement = 0x0C;

    /// <summary>The contest ids in the catalog's order (its Effect): 0xA1-0xA6, then 0xB1-0xB6.</summary>
    internal static int ContestIndex(int contest) => contest < 0xB0 ? contest - 0xA1 : contest - 0xB1 + 6;

    /// <summary>A contest's job, a man's and a woman's (0xE5's entry +5 and +6; a monster takes the woman's), in the
    /// remaster's numbers: Aquarius' Battle of the Bands is the men's Bard and the women's Dancer, which ReMixed keeps
    /// in one job slot; Leo's is ReMixed's Dark Knight, the remaster's 0xA0.</summary>
    internal static (int Man, int Woman) ContestJob(int contest) => contest switch
    {
        0xA1 => (0x4D, 0x4D), 0xA2 => (0x4E, 0x4E), 0xA3 => (0x54, 0x54), 0xA4 => (0x4B, 0x4B),
        0xA5 => (0xA0, 0xA0), 0xA6 => (0x51, 0x51), 0xB1 => (0x57, 0x57), 0xB2 => (0x52, 0x52),
        0xB3 => (0x53, 0x53), 0xB4 => (0x55, 0x55), 0xB5 => (0x5B, 0x5C), 0xB6 => (0x58, 0x58),
        _ => (Generic, Generic),
    };

    internal static int JobLevelOf(byte* unit, int index)
    {
        var levels = unit[JobLevels + index / 2];
        return (index & 1) == 0 ? levels >> 4 : levels & 0x0F;
    }

    /// <summary>A contest group's score (0xE6 1CC72A): each unit's job level in the contest's job, added up.</summary>
    internal static int ContestScore(int contest, ReadOnlySpan<byte> slots, byte* roster)
    {
        var (man, woman) = ContestJob(contest);
        var score = 0;
        foreach (var slot in slots)
        {
            if (slot >= UnitTables.RosterSlots)
                continue;
            var unit = roster + slot * UnitTables.RosterSize;
            if (unit[Empty] == 0xFF)
                continue;
            score += JobLevelOf(unit, JobIndex((unit[Gender] & (Man | Woman)) == Man ? man : woman));
        }
        return score;
    }

    /// <summary>What a report gives and changes (0xE8 and 0xE9). The remaster's report shows <see cref="Success"/>,
    /// <see cref="Gil"/>, each unit's <see cref="Jp"/> and the find, and pays the gil and the find; <see cref="Apply"/>
    /// does the rest.</summary>
    internal sealed class Outcome
    {
        internal string Kind = "";
        internal int Effect;
        internal bool Success = true;
        internal int Gil;
        /// <summary>Each unit's JP, as the report shows it: what it gets in all, its share of the others' included.</summary>
        internal readonly int[] Jp = new int[3];
        /// <summary>The JP written: a unit (its place in the group), a job's index, its JP and its total's.</summary>
        internal readonly List<(int Unit, int Index, int Jp, int Total)> Grants = [];
        /// <summary>Training's and Retraining's levels for each unit.</summary>
        internal readonly int[] Levels = new int[3];
        /// <summary>The native payout's find: 1 a treasure (flag 0x321 + id), 2 a wonder (0x350 + id).</summary>
        internal int Found, FoundId;
        internal int Reward;
        internal bool Exp99;
        /// <summary>A contest's placing: 1 first, 2 second, 3 third, 4 none.</summary>
        internal int Placing;
        /// <summary>The party level P the courses go by (0x80066308, the remaster's 0xD405AB).</summary>
        internal int PartyLevel;
        internal int Odds = -1, Roll = -1;
        /// <summary>The kind's new mission level when this Proposition's success raises it (1-5), else 0: ReMixed says
        /// "Well, look at that! You've increased your ... mission level!" then, and only then (0xE9 1D38C0-1D3984:
        /// the level worked out again against the one kept as the tavern opened), so a kind already at 5 never says
        /// it again.</summary>
        internal int LevelUp;

        /// <summary>The remaster's outcome for the report (0 a success, 1 a part success, 2 a failure), which picks its
        /// text (0x1A4188: the row's +0xC, +0x18 or +0x1C, +0x10) and its units' lines: a failed Proposition a failure
        /// (ReMixed's "No good..." in its row's failure text); a contest's first place a success, any other placing a
        /// part success (its text from its placing's row, TavernStorage.ContestPlacingFirst).</summary>
        internal int NativeOutcome => !Success ? 2 : Kind == "Contest" && Placing != 1 ? 1 : 0;

        public override string ToString() =>
            $"{(Success ? "success" : "failure")}{(Odds >= 0 ? $" (odds {Odds}, roll {Roll})" : "")}, {Gil} gil, JP " +
            string.Join("/", Jp) + (Placing > 0 ? $", placing {Placing}" : "") + (Reward != 0 ? $", reward 0x{Reward:X2}" : "") +
            (Found != 0 ? $", find {Found}:{FoundId}" : "") + (Exp99 ? ", EXP 99" : "") +
            (LevelUp != 0 ? $", mission level {LevelUp}" : "");
    }

    /// <summary>What the report needs besides the group: the missions' states, an event variable, the party level's
    /// floor and the roster's units away (for P), whether this Job's JP is whole (two crews came home together).</summary>
    internal readonly record struct Context(Func<int, int> State, Func<int, int> Variable, int Story, bool WholeJobJp,
                                            int PartyFloor, Random Random, int ForcedRoll = -1);

    /// <summary>ReMixed's report of a group (0xE8, 0xE9): <paramref name="kind"/> and <paramref name="effect"/> are the
    /// catalog entry's (a Proposition's mission, a Job's 0-3, a course's 0-6, a contest's 0-11).</summary>
    internal static Outcome Report(string kind, int effect, ReadOnlySpan<byte> slots, byte* roster, Context context)
    {
        var outcome = new Outcome { Kind = kind, Effect = effect, PartyLevel = PartyLevel(roster, context.PartyFloor) };
        var units = slots.Length;
        switch (kind)
        {
            case "Proposition":
            {
                outcome.Odds = Odds(effect, slots, roster, context.State);
                // A roll of 0 is made again from gil, the date and a few variables (0xE8 1D04C9).
                var roll = context.ForcedRoll >= 0 ? context.ForcedRoll % 100 : context.Random.Next(100);
                if (roll == 0)
                    roll = (context.Variable(0x62) + context.Variable(0x61) + context.Variable(0x57) + context.Variable(0x31)
                            + context.Variable(0x2F) + context.Variable(0x2E) + context.Variable(0x2C)) % 100;
                outcome.Roll = roll;
                outcome.Success = roll < outcome.Odds;
                if (!outcome.Success)
                    return outcome;
                outcome.Gil = Gil(context, 2);
                outcome.Reward = Missions[effect - 1].Reward;
                (outcome.Found, outcome.FoundId) = Find(outcome.Reward);
                var rolls = Rolls(slots, roster, 1, context);
                Share(outcome, slots, roster, rolls, context);
                outcome.Exp99 = true;
                outcome.LevelUp = LevelAfter(effect, context.State);
                break;
            }
            case "Job":
            {
                outcome.Gil = Gil(context, 2);
                var rolls = Rolls(slots, roster, 1, context);
                if (!context.WholeJobJp)
                    for (var k = 0; k < 3; k++)
                        rolls[k] /= 2;
                Share(outcome, slots, roster, rolls, context);
                outcome.Exp99 = true;
                break;
            }
            case "Contest":
            {
                var contest = effect < 6 ? 0xA1 + effect : 0xB1 + effect - 6;
                var score = ContestScore(contest, slots, roster);
                outcome.Placing = score < 5 ? 4 : score < 10 ? 3 : score < 15 ? 2 : 1;
                if (outcome.Placing != 4)
                    outcome.Gil = Gil(context, outcome.Placing);
                var bonus = Rolls(slots, roster, 1, context);
                var rolls = Rolls(slots, roster, outcome.Placing switch { 1 => 3, 2 => 2, 3 => 1, _ => 0 }, context);
                Share(outcome, slots, roster, rolls, context);
                outcome.Exp99 = true;
                // The participation bonus: each human's first roll again, whole, in the contest's job (0xE9 LABEL 30).
                var (man, woman) = ContestJob(contest);
                for (var k = 0; k < units; k++)
                {
                    var unit = Unit(roster, slots[k]);
                    if (unit == null || bonus[k] == 0)
                        continue;
                    var gender = unit[Gender] & (Man | Woman);
                    if (gender is not (Man or Woman))
                        continue;
                    Grant(outcome, k, JobIndex(gender == Man ? man : woman), bonus[k], bonus[k]);
                }
                break;
            }
            case "Training":
                // No gil and no EXP. Training's and Retraining's levels and JP are worked out here, so the report shows
                // the JP; their changes, and the other courses', come with Apply (0xE9 1D21E1-1D29FB, 0xE8 1D0D4E).
                if (effect == 4)
                {
                    // Training (0xE9 1D26F0): P raised to the roster's highest level; each unit up to 3 levels toward it.
                    var highest = 0;
                    for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
                        if (roster[slot * UnitTables.RosterSize + Empty] != 0xFF)
                            highest = Math.Max(highest, roster[slot * UnitTables.RosterSize + Level]);
                    outcome.PartyLevel = Math.Max(outcome.PartyLevel, highest);
                }
                for (var k = 0; k < units && effect is 4 or 5; k++)
                {
                    var unit = Unit(roster, slots[k]);
                    if (unit == null)
                        continue;
                    // Retraining (0xE9 1D2366): made again at P, or at its own level if that's higher.
                    var levels = effect == 4
                        ? Math.Min(Math.Max(outcome.PartyLevel - unit[Level], 0), 3)
                        : Math.Max(outcome.PartyLevel, unit[Level]) - unit[Level];
                    outcome.Levels[k] = levels;
                    CourseJp(outcome, k, unit, levels * (effect == 4 ? 50 : 20));
                }
                break;
        }
        return outcome;
    }

    private static byte* Unit(byte* roster, byte slot)
    {
        if (slot >= UnitTables.RosterSlots)
            return null;
        var unit = roster + slot * UnitTables.RosterSize;
        return unit[Empty] == 0xFF ? null : unit;
    }

    /// <summary>The party level P as the tavern's battle setup leaves it (ReMixed's 0x8005CBD0): the highest level of
    /// the roster's units not away, at least the Enemy Level Boost's floor, at most 99.</summary>
    internal static int PartyLevel(byte* roster, int floor)
    {
        var best = 0;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var unit = roster + slot * UnitTables.RosterSize;
            if (unit[Empty] != 0xFF && (unit[Errands.Errand] & 0xF) == 0)
                best = Math.Max(best, unit[Level]);
        }
        return Math.Min(Math.Max(best, floor), 99);
    }

    /// <summary>A report's gil (0xE8 1D0B59): the story section's base, a fifth of it again a Mining level; doubled
    /// for a contest's first place, halved for its third.</summary>
    private static int Gil(Context context, int placing)
    {
        var baseGil = BaseGil(context.Story);
        var gil = baseGil / 5 * KindLevel(Mining, context.State) + baseGil;
        return placing switch { 1 => gil * 2, 3 => gil / 2, _ => gil };
    }

    /// <summary>A reward's find for the native payout: a treasure (0x01-0x2F, flag 0x320 + it) or a wonder (0x30-0x3F;
    /// Eureka, 0x71, is wonder 0x31).</summary>
    internal static (int Found, int Id) Find(int reward) => reward switch
    {
        >= 0x01 and <= 0x2F => (1, reward - 1),
        >= 0x30 and <= 0x3F => (2, reward - 0x30),
        Eureka => (2, 1),
        _ => (0, 0),
    };

    /// <summary>The event flag a find sets (the native payout's: a treasure 0x321 + id, a wonder 0x350 + id), or 0.</summary>
    internal static int FoundFlag(int found, int id) => found switch { 1 => 0x321 + id, 2 => 0x350 + id, _ => 0 };

    internal const int Eureka = 0x71, ItemSet = 0x40, Mime = 0x5D;

    /// <summary>Each unit's JP roll (0xE9 FUNCTION 02, with m): 20 L + 100 and a random part below 10 L + 50, L the Odd
    /// Jobs level, each × m plus m (halved with m 0); none for a monster, a Mime or an empty place.</summary>
    private static int[] Rolls(ReadOnlySpan<byte> slots, byte* roster, int m, Context context)
    {
        var level = KindLevel(OddJobs, context.State);
        var draws = new int[3];
        for (var k = 0; k < 3; k++)
            draws[k] = context.Random.Next(10000);
        var range = m != 0 ? (10 * level + 50) * m + m : (10 * level + 50) / 2;
        var floor = m != 0 ? (20 * level + 100) * m + m : (20 * level + 100) / 2;
        var rolls = new int[3];
        for (var k = 0; k < slots.Length && k < 3; k++)
        {
            var unit = Unit(roster, slots[k]);
            rolls[k] = unit == null || !IsHuman(unit) || unit[Job] == Mime ? 0 : draws[k] % range + floor;
        }
        return rolls;
    }

    /// <summary>The rolls shared out (0xE9 FUNCTION 0A): each human gets its own roll whole in its job, and (the Combat
    /// level + 2) / 20 of each other's in that one's job (a special job's JP in the Squire's place, a performer's in the
    /// receiver's own gender's: the Bard's or the Dancer's); a monster gets none.</summary>
    private static void Share(Outcome outcome, ReadOnlySpan<byte> slots, byte* roster, int[] rolls, Context context)
    {
        var share = KindLevel(Combat, context.State) + 2;
        for (var r = 0; r < slots.Length && r < 3; r++)
        {
            var receiver = Unit(roster, slots[r]);
            if (receiver == null || !IsHuman(receiver))
                continue;
            for (var k = 0; k < slots.Length && k < 3; k++)
            {
                var giver = Unit(roster, slots[k]);
                if (giver == null)
                    continue;
                var amount = k == r ? rolls[k] : rolls[k] * share / 20;
                if (amount == 0)
                    continue;
                int job = giver[Job];
                if (job is 0x5B or 0x5C)
                    job = (receiver[Gender] & Man) != 0 ? 0x5B : 0x5C;
                Grant(outcome, r, JobIndex(job), amount, amount);
            }
        }
    }

    private static void Grant(Outcome outcome, int unit, int index, int jp, int total)
    {
        outcome.Grants.Add((unit, index, jp, total));
        outcome.Jp[unit] += jp;
    }

    /// <summary>The report's lasting changes, after the native payout has paid the gil and the find: the JP, EXP 99,
    /// the item set, Eureka's spin and the Special Training courses. How many changes.</summary>
    internal static int Apply(Outcome outcome, ReadOnlySpan<byte> slots, byte* roster, Func<int, int> flag,
                              Action<int, int> setVariable, byte* inventory, Random random)
    {
        if (!outcome.Success)
            return 0;
        var changed = 0;
        if (outcome.Kind == "Training")
        {
            changed += Course(outcome, slots, roster, flag, inventory, random);
            foreach (var (unit, index, jp, total) in outcome.Grants)
                AddJp(Unit(roster, slots[unit]), index, jp, total);
            return changed;
        }
        foreach (var (unit, index, jp, total) in outcome.Grants)
        {
            AddJp(Unit(roster, slots[unit]), index, jp, total);
            changed++;
        }
        if (outcome.Exp99)
            foreach (var slot in slots)
                if (Unit(roster, slot) is var unit && unit != null)
                    unit[Exp] = 99;
        if (outcome.Reward == ItemSet)
        {
            // Secret Clothes, a Vanish Mantle and a Setiemson; each human learns Sunken State, the Ninja's first
            // reaction, support or movement ability (0xE8 1D0BD8: roster +0x5A |= 0x80, the Ninja's third byte).
            foreach (var item in (ReadOnlySpan<int>)[0xC5, 0xEB, 0xEE])
                if (inventory != null && inventory[item] < OldGuests.MaxOwned)
                    inventory[item]++;
            foreach (var slot in slots)
                if (Unit(roster, slot) is var unit && unit != null && IsHuman(unit))
                    unit[Learned + 3 * (0x59 - Generic) + 2] |= 0x80;
            changed++;
        }
        if (outcome.Reward == Eureka)
        {
            setVariable(0x15, EurekaLoot);
            changed++;
        }
        return changed;
    }

    /// <summary>The Treasure Wheel's loot set for Eureka (0xE8 1D0C56: the tavern's battle entry).</summary>
    internal const int EurekaLoot = 0x1BA;

    /// <summary>A Special Training course on each unit of the group (monsters too).</summary>
    private static int Course(Outcome outcome, ReadOnlySpan<byte> slots, byte* roster, Func<int, int> flag,
                              byte* inventory, Random random)
    {
        var changed = 0;
        switch (outcome.Effect)
        {
            case 0 or 1 or 2 or 3:
            {
                // Valor and Theology raise, Detection and Evolutionary lower (0xE9 FUNCTION 03/04, LABEL 40), twice as
                // much with the course's treasure or wonder: the Fortress of Trials, Tozus Village, the White Materia,
                // the Scriptures (flags 0x358, 0x35D, 0x330, 0x340).
                var raise = outcome.Effect is 0 or 2;
                var at = outcome.Effect < 2 ? Brave : Faith;
                var doubled = flag(outcome.Effect switch { 0 => 0x358, 1 => 0x35D, 2 => 0x330, _ => 0x340 }) != 0;
                foreach (var slot in slots)
                {
                    var unit = Unit(roster, slot);
                    if (unit == null)
                        continue;
                    var before = unit[at];
                    unit[at] = (byte)CourseStat(before, raise, doubled);
                    changed += unit[at] != before ? 1 : 0;
                }
                break;
            }
            case 4:
            {
                // Training (0xE9 1D26F0): P stays raised (to the roster's highest level, Report); each unit its levels
                // up, the growth step a level (0x80150440).
                if (_partyLevel != null && *_partyLevel < outcome.PartyLevel)
                    *_partyLevel = (byte)outcome.PartyLevel;
                for (var k = 0; k < slots.Length && k < 3; k++)
                    if (Unit(roster, slots[k]) is var unit && unit != null && outcome.Levels[k] > 0)
                        changed += ChangeLevel(unit, outcome.Levels[k], false, Growths(unit, twoJobsAlways: false));
                break;
            }
            case 5:
                // Retraining (0xE9 1D2366): made again at its level from Report: new level-1 stats grown in its job to
                // that level, as the unit making with level 100 (P) does (opE0).
                for (var k = 0; k < slots.Length && k < 3; k++)
                    if (Unit(roster, slots[k]) is var unit && unit != null)
                        changed += Remake(unit, unit[Level] + outcome.Levels[k], random) ? 1 : 0;
                break;
            case 6:
                foreach (var slot in slots)
                    if (Unit(roster, slot) is var unit && unit != null && Transition(unit, inventory))
                        changed++;
                break;
        }
        return changed;
    }

    /// <summary>A Brave or Faith course's new value (0xE9 FUNCTION 03 and 04, LABEL 40): raising by 15, 10, 5, 3 or 2
    /// as the value is below 50, 60, 70, 75 or 80, to at most 80; lowering by 15, 16, 5, 3 or 2 as it's above 50, 40,
    /// 30, 25 or 20, to at least 20 (ReMixed's 16, likely meant as 10, kept); 0 and 100 left as they are.</summary>
    internal static int CourseStat(int stat, bool raise, bool doubled)
    {
        int amount;
        if (raise)
            amount = stat == 0 ? 0 : stat < 50 ? 15 : stat < 60 ? 10 : stat < 70 ? 5 : stat < 75 ? 3 : stat < 80 ? 2 : 0;
        else
            amount = stat == 100 ? 0 : stat > 50 ? 15 : stat > 40 ? 16 : stat > 30 ? 5 : stat > 25 ? 3 : stat > 20 ? 2 : 0;
        if (doubled)
            amount *= 2;
        if (raise)
            return stat < 80 ? Math.Min(stat + amount, 80) : stat;
        return stat > 20 ? Math.Max(stat - amount, 20) : stat;
    }

    /// <summary>Training's and Retraining's JP (0xE9 FUNCTION 05, 1D244F), for a human: the amount in its job, and in
    /// its secondary skillset's job (none in the Mime's place, whose total still gets it); a special skillset's in the
    /// Squire's. ReMixed writes a unit with no secondary skillset's (0, or 1-4) into its job levels, so that's left out.</summary>
    private static void CourseJp(Outcome outcome, int k, byte* unit, int amount)
    {
        if (amount <= 0 || !IsHuman(unit))
            return;
        Grant(outcome, k, JobIndex(unit[Job]), amount, amount);
        var secondary = unit[Secondary];
        if (secondary < 5)
            return;
        var owner = SkillsetJob(secondary);
        if (owner < 0)
            Grant(outcome, k, 0, amount, amount);
        else if (owner is 0x5B or 0x5C)
            Grant(outcome, k, JobIndex((unit[Gender] & Man) != 0 ? 0x5B : 0x5C), amount, amount);
        else
            Grant(outcome, k, JobIndex(owner), owner == Mime ? 0 : amount, amount);
    }

    internal const int Secondary = 0x07;

    /// <summary>The job (a generic one, the Dark Knight or the Onion Knight) whose skillset this is, or -1.</summary>
    internal static int SkillsetJob(int skillset)
    {
        if (_jobs == null)
            return (uint)(skillset - 5) < 19 ? skillset + 0x45 : -1;
        for (var job = Generic; job < Generic + GenericJobs; job++)
            if (_jobs[job * UnitTables.JobSize] == skillset)
                return job;
        foreach (var job in (ReadOnlySpan<int>)[0xA0, 0xA1])
            if (_jobs[job * UnitTables.JobSize] == skillset)
                return job;
        return -1;
    }

    /// <summary>The growth constants a course grows a unit with (0xE9 FUNCTION 06): its job's; with ReMixed's two-job
    /// growth (0x1E5, an innate of its job or its support; for Retraining's unit making also the Job Stats setting)
    /// the lower of its job's and its secondary skillset's job's (a special skillset's: the sprite set as a job; ReMixed
    /// counts skillsets below 5 as jobs 0x45-0x49).</summary>
    internal static int[] Growths(byte* unit, bool twoJobsAlways)
    {
        var growths = new int[5];
        var own = JobRecord(unit[Job]);
        for (var s = 0; s < 5; s++)
            growths[s] = own == null ? 1 : own[JobGrowths + 2 * s];
        var twoJobs = twoJobsAlways || *(ushort*)(unit + 0x0A) == TwoJobsAbility;
        for (var i = 0; i < 4 && own != null && !twoJobs; i++)
            twoJobs = *(ushort*)(own + 1 + 2 * i) == TwoJobsAbility;
        if (!twoJobs)
            return growths;
        var secondary = unit[Secondary];
        var other = SkillsetJob(secondary);
        if (other < 0)
            other = secondary >= 0x19 ? unit[Sprite] : secondary - 5 + Generic;
        var second = JobRecord(other);
        for (var s = 0; s < 5 && second != null; s++)
            growths[s] = Math.Min(growths[s], second[JobGrowths + 2 * s]);
        return growths;
    }

    internal const int TwoJobsAbility = 0x1E5;

    private static byte* JobRecord(int job) =>
        _jobs == null || job is < 0 or >= UnitTables.JobCount ? null : _jobs + job * UnitTables.JobSize;

    /// <summary>Retraining's unit making on a roster record (opE0 with level 100): new level-1 stats for its gender
    /// (the remaster's 0x2757B0), grown a level at a time to <paramref name="level"/>.</summary>
    private static bool Remake(byte* unit, int level, Random random)
    {
        if (_baseStats == null)
            return false;
        var gender = unit[Gender];
        var kind = (gender & Man) != 0 ? 0 : (gender & Woman) != 0 ? 1 : 3;
        var stats = stackalloc byte*[5];
        for (var s = 0; s < 5; s++)
            stats[s] = unit + RawStats + 3 * s;
        _baseStats(stats, kind);
        unit[Level] = 1;
        var twoJobs = Options.Current.JobStats == Options.JobStatRule.JobAndSecondary;
        ChangeLevel(unit, level - 1, false, Growths(unit, twoJobs));
        return true;
    }

    /// <summary>Transitioning (0xE8 FUNCTION 07 then 05): a generic's sprite set and the gender byte (all of it) to the
    /// other's, a Bard a Dancer and back; then its secondary skillset, reaction, support and movement taken off and
    /// its equipment into the inventory. A monster keeps its gender but loses its abilities too.</summary>
    internal static bool Transition(byte* unit, byte* inventory)
    {
        unit[Sprite] = unit[Sprite] switch { 0x80 => 0x81, 0x81 => 0x80, var other => other };
        var gender = unit[Gender] & (Man | Woman);
        if (gender == Man)
            unit[Gender] = Woman;
        else if (gender == Woman)
            unit[Gender] = Man;
        unit[Job] = unit[Job] switch { 0x5B => 0x5C, 0x5C => 0x5B, var other => other };
        new Span<byte>(unit + Secondary, 7).Clear();
        for (var k = 0; k < OldGuests.EquipmentSlots; k++)
        {
            var at = (ushort*)(unit + OldGuests.Equipment) + k;
            var item = *at;
            if (item is 0 or 0xFF)
                continue;
            if (inventory != null && item < OldGuests.Items && inventory[item] < OldGuests.MaxOwned)
                inventory[item]++;
            *at = 0xFF;
        }
        return true;
    }

    private static delegate* unmanaged<int, int, byte> _jobLevel;
    private static delegate* unmanaged<byte*, byte, byte*, byte, int> _unlocks;
    private static delegate* unmanaged<byte**, int, void> _baseStats;
    private static byte* _jobs;
    private static byte* _partyLevel;

    /// <summary>The payout's helpers (<see cref="TavernStorage.ReportAt"/>): the job level for a job's total JP
    /// (0x278D5C: ecx the job's index, edx the total) and the unlocked jobs from the job levels (0x348684: the job
    /// levels, the gender byte, the learned abilities, the record's +0x121; three bytes into +0x2F-0x31).</summary>
    internal static void Install(Game game, nint payout)
    {
        _jobs = game.Units.Jobs;
        _jobLevel = (delegate* unmanaged<int, int, byte>)Call(payout + 0x29C);
        _unlocks = (delegate* unmanaged<byte*, byte, byte*, byte, int>)Call(payout + 0x2E0);
        // The level-1 base stats (0x2757B0) and the party level P (0xD405AB), as the level scaling finds them.
        _baseStats = (delegate* unmanaged<byte**, int, void>)GameImage.Rip(
            game.Image.FindUnique("48 8D 83 87 00 00 00 48 89 44 24 40 E8") + 12, 1, 5);
        // The level scaling's patch rewrites P's store, so its pattern is gone once that's installed: take its P then.
        _partyLevel = LevelScaling.PartyLevel != null
            ? LevelScaling.PartyLevel
            : (byte*)GameImage.Rip(game.Image.FindUnique(LevelScaling.PartyPattern) + 20, 2, 6);
    }

    internal static nint BaseStatsAt => (nint)_baseStats;
    internal static nint PartyLevelAt => (nint)_partyLevel;

    private static nint Call(nint at) => *(byte*)at == 0xE8
        ? GameImage.Rip(at, 1, 5)
        : throw new InvalidDataException($"the dispatch payout's call at 0x{at:X} moved");

    /// <summary>A job's place among the 22 the roster keeps JP and levels for (0x2B8F18): the generic jobs 0x4A-0x5D
    /// 0-19, the Dark Knight (0xA0) and Onion Knight (0xA1) 20 and 21; any other job, a special character's own, counts
    /// as the Squire's (0), as ReMixed counts it.</summary>
    internal static int JobIndex(int job) => job switch
    {
        >= Generic and < Generic + GenericJobs => job - Generic,
        0xA0 or 0xA1 => job - 0x8C,
        _ => 0,
    };

    internal static bool IsMonster(byte* unit) => (unit[Gender] & Monster) != 0;

    /// <summary>Whether a roster unit is offered for a group (0xE5's free-unit list, 1CA077): not Ramza (slot 0), not
    /// a guest (+4 &amp; 2, and the guests' slots), not +4 &amp; 4, there and not away.</summary>
    internal static bool CanGo(byte* roster, int slot)
    {
        if (slot is < 1 or >= OldGuests.FirstGuestSlot)
            return false;
        var unit = roster + slot * UnitTables.RosterSize;
        return unit[Empty] != 0xFF && (unit[Gender] & 0x06) == 0 && unit[Errands.Errand] == 0;
    }

    /// <summary>Whether a human who could go is in the roster (0xE5's count of them): without one, Propositions, Jobs
    /// and Contests can't be sent.</summary>
    internal static bool AnyHumanFree(byte* roster)
    {
        for (var slot = 1; slot < OldGuests.FirstGuestSlot; slot++)
            if (CanGo(roster, slot) && IsHuman(roster + slot * UnitTables.RosterSize))
                return true;
        return false;
    }

    /// <summary>JP to one job, as the payout adds it: the job's and its total (ReMixed adds the same to both but in one
    /// case), each at most 9,999; then its job level and the unlocked jobs worked out again.</summary>
    internal static void AddJp(byte* unit, int index, int jp, int totalJp)
    {
        if (unit == null || jp < 0 || totalJp <= 0 || index is < 0 or >= 22)
            return;
        var job = (ushort*)(unit + JobJp) + index;
        var total = (ushort*)(unit + TotalJp) + index;
        *job = (ushort)Math.Min(*job + jp, MaxJp);
        *total = (ushort)Math.Min(*total + totalJp, MaxJp);
        if (_jobLevel == null)
            return;
        var level = _jobLevel(index, *total);
        var levels = unit + JobLevels + index / 2;
        *levels = (index & 1) == 0 ? (byte)(*levels & 0x0F | level << 4) : (byte)(*levels & 0xF0 | level & 0x0F);
        var unlocked = _unlocks(unit + JobLevels, unit[Gender], unit + Learned, unit[UnlockExtra]);
        unit[Unlocked] = (byte)(unlocked >> 16);
        unit[Unlocked + 1] = (byte)(unlocked >> 8);
        unit[Unlocked + 2] = (byte)unlocked;
    }

    /// <summary>ReMixed's level change (BATTLE.BIN 0x80157E00, from its 0x80150440), on a roster record: <paramref
    /// name="count"/> levels down or up, one at a time, stopping at 1 and 99; each level's growth as vanilla's
    /// 0x8005DA10 applies it with the level just reached: each raw stat (HP, MP, Speed, PA, MA) ± raw / (C + level),
    /// C the growth constant (<see cref="Growths"/>; 1 if 0), at most 0xFFFFFF. The stats the remaster shows are worked
    /// out from these when the unit is next built. How many levels it moved.</summary>
    internal static int ChangeLevel(byte* unit, int count, bool down, int[] growths)
    {
        var moved = 0;
        for (var n = 0; n < count; n++)
        {
            var level = unit[Level] + (down ? -1 : 1);
            if (level is <= 0 or >= 100)
                break;
            unit[Level] = (byte)level;
            moved++;
            for (var s = 0; s < 5; s++)
            {
                var at = unit + RawStats + 3 * s;
                var raw = at[0] | at[1] << 8 | at[2] << 16;
                var c = Math.Max(1, growths[s]);
                var step = raw / (c + level);
                raw = Math.Min(down ? raw - step : raw + step, 0xFFFFFF);
                at[0] = (byte)raw;
                at[1] = (byte)(raw >> 8);
                at[2] = (byte)(raw >> 16);
            }
        }
        return moved;
    }
}
