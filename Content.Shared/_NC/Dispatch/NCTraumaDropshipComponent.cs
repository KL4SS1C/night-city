// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._NC.Dispatch;

/// <summary>
/// The decorative AV of an NPC Trauma Team crew: it only comes down, waits and flies off. The client grows it out
/// of the sky on landing and back into it on departure.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCTraumaDropshipComponent : Component
{
    [DataField, AutoNetworkedField]
    public TimeSpan Landed;

    [DataField, AutoNetworkedField]
    public TimeSpan? Departing;

    /// <summary>How long the descent and the climb take on screen.</summary>
    [DataField]
    public TimeSpan Transition = TimeSpan.FromSeconds(2.5);

    /// <summary>Scale of the hull once it stands on the ground.</summary>
    [DataField]
    public float Scale = 0.7f;

    [DataField]
    public SoundSpecifier? LandSound;

    [DataField]
    public SoundSpecifier? DepartSound;
}
