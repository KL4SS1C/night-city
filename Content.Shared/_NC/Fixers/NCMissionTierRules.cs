// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;

namespace Content.Shared._NC.Fixers;

/// <summary>
/// Checks a random-pool mission against the corridor of its tier, so a tier always means the same pay, the same
/// reputation and the same size of guard whichever fixer gives the job.
/// </summary>
public static class NCMissionTierRules
{
    /// <summary>Average number of defenders an encounter puts at one place, before reputation and crew extras.</summary>
    public static double UsualDefenders(NCFixerEncounterPrototype encounter)
    {
        return encounter.Entries.Sum(entry => (entry.Min + entry.Max) / 2.0);
    }

    /// <summary>
    /// Lists every value of <paramref name="mission"/> outside its tier's corridor. Story missions (weight 0) are not
    /// checked; a corporation's internal board (employer payment) gives no street reputation, so only its pay and
    /// guard are checked.
    /// </summary>
    public static List<string> Check(
        NCFixerMissionPrototype mission,
        NCMissionTierPrototype tier,
        NCFixerPrototype? fixer,
        NCFixerEncounterPrototype? encounter)
    {
        var problems = new List<string>();
        if (mission.Weight <= 0)
            return problems;

        Expect(problems, "reward", mission.Reward, tier.Reward);

        var employerBoard = (mission.Payment ?? fixer?.Payment) == NCFixerPayment.Employer;
        if (!employerBoard)
        {
            Expect(problems, "minimumReputation", mission.MinimumReputation, tier.MinimumReputation);
            Expect(problems, "reputationGain", mission.ReputationGain, tier.ReputationGain);
            Expect(problems, "reputationLoss", mission.ReputationLoss, tier.ReputationLoss);
        }

        if (encounter != null)
            Expect(problems, $"defenders of {encounter.ID}", UsualDefenders(encounter), tier.Defenders);

        return problems;
    }

    private static void Expect(List<string> problems, string what, double value, NCMissionTierRange range)
    {
        if (!range.Contains(value))
            problems.Add($"{what} {value} is outside {range}");
    }
}
