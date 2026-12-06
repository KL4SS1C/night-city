// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Buckle.Components;
using Content.Shared.Popups;

namespace Content.Shared._NC.Medical.Autodoc;

/// <summary>Keeps the patient in the autodoc while a treatment runs.</summary>
public abstract partial class SharedNCAutodocSystem : EntitySystem
{
    [Dependency] protected SharedPopupSystem Popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCAutodocComponent, UnstrapAttemptEvent>(OnUnstrapAttempt);
    }

    private void OnUnstrapAttempt(Entity<NCAutodocComponent> ent, ref UnstrapAttemptEvent args)
    {
        if (!ent.Comp.Active)
            return;

        args.Cancelled = true;
        if (args.Popup && args.User is { } user)
            Popup.PopupClient(Loc.GetString("nc-autodoc-locked"), ent, user);
    }
}
