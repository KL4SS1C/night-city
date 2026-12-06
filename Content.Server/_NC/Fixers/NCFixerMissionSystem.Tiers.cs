// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

/// <summary>Logs random-pool missions that stray out of their tier's corridor (<see cref="NCMissionTierRules"/>).</summary>
public sealed partial class NCFixerMissionSystem
{
    private bool _tiersValidated;

    private void InitializeTiers()
    {
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnTierPrototypesReloaded);
    }

    private void UpdateTiers()
    {
        if (_tiersValidated)
            return;

        _tiersValidated = true;
        ValidateTiers();
    }

    private void OnTierPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<NCFixerMissionPrototype>() || args.WasModified<NCMissionTierPrototype>() ||
            args.WasModified<NCFixerEncounterPrototype>())
        {
            ValidateTiers();
        }
    }

    private void ValidateTiers()
    {
        foreach (var mission in _prototypes.EnumeratePrototypes<NCFixerMissionPrototype>())
        {
            if (!_prototypes.TryIndex(mission.Tier, out var tier))
                continue;

            _prototypes.TryIndex(mission.Fixer, out var fixer);
            NCFixerEncounterPrototype? encounter = null;
            if (mission.Encounter is { } encounterId)
                _prototypes.TryIndex(encounterId, out encounter);

            foreach (var problem in NCMissionTierRules.Check(mission, tier, fixer, encounter))
                Log.Error($"Mission {mission.ID} ({tier.ID}): {problem}.");
        }
    }
}
