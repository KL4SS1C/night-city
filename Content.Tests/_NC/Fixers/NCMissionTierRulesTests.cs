// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
using System.Collections.Generic;
using Content.Shared._NC.Fixers;
using NUnit.Framework;

#pragma warning disable RA0039 // Unit tests build data objects directly, without loading a server.
namespace Content.Tests._NC.Fixers;

[TestFixture]
public sealed class NCMissionTierRulesTests
{
    private static NCMissionTierPrototype Moderate()
    {
        return new NCMissionTierPrototype
        {
            Reward = new NCMissionTierRange { Min = 2000, Max = 3500 },
            MinimumReputation = new NCMissionTierRange { Min = 10, Max = 25 },
            ReputationGain = new NCMissionTierRange { Min = 4, Max = 5 },
            ReputationLoss = new NCMissionTierRange { Min = 3, Max = 6 },
            Defenders = new NCMissionTierRange { Min = 2, Max = 4 },
        };
    }

    private static NCFixerMissionPrototype Mission()
    {
        return new NCFixerMissionPrototype
        {
            Reward = 2500,
            MinimumReputation = 10,
            ReputationGain = 4,
            ReputationLoss = 3,
        };
    }

    private static NCFixerEncounterPrototype Encounter(params (int Min, int Max)[] entries)
    {
        var encounter = new NCFixerEncounterPrototype { Entries = new List<NCFixerEncounterEntry>() };
        foreach (var (min, max) in entries)
            encounter.Entries.Add(new NCFixerEncounterEntry { Min = min, Max = max });

        return encounter;
    }

    [Test]
    public void MissionInsideCorridorPasses()
    {
        var problems = NCMissionTierRules.Check(Mission(), Moderate(), null, Encounter((2, 3), (0, 1)));
        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void EveryValueOutsideCorridorIsReported()
    {
        var mission = Mission();
        mission.Reward = 4000;
        mission.MinimumReputation = 0;
        mission.ReputationGain = 2;
        mission.ReputationLoss = 8;

        var problems = NCMissionTierRules.Check(mission, Moderate(), null, Encounter((2, 3), (1, 2), (1, 1)));
        Assert.That(problems, Has.Count.EqualTo(5));
    }

    [Test]
    public void MissionWithoutEncounterSkipsDefenders()
    {
        Assert.That(NCMissionTierRules.Check(Mission(), Moderate(), null, null), Is.Empty);
    }

    [Test]
    public void ZeroDefenderTierForbidsAnyGuard()
    {
        var tier = Moderate();
        tier.Defenders = new NCMissionTierRange { Min = 0, Max = 0 };
        Assert.That(NCMissionTierRules.Check(Mission(), tier, null, Encounter((0, 1))), Has.Count.EqualTo(1));
    }

    [Test]
    public void StoryMissionsAreNotChecked()
    {
        var mission = Mission();
        mission.Weight = 0;
        mission.Reward = 1;
        Assert.That(NCMissionTierRules.Check(mission, Moderate(), null, null), Is.Empty);
    }

    [Test]
    public void EmployerBoardChecksOnlyPayAndGuard()
    {
        var mission = Mission();
        mission.MinimumReputation = 0;
        mission.ReputationGain = 0;
        mission.ReputationLoss = 0;
        var fixer = new NCFixerPrototype { Payment = NCFixerPayment.Employer };

        Assert.That(NCMissionTierRules.Check(mission, Moderate(), fixer, null), Is.Empty);

        mission.Reward = 9000;
        Assert.That(NCMissionTierRules.Check(mission, Moderate(), fixer, null), Has.Count.EqualTo(1));
    }
}
