// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Medical.Autodoc;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Medical.Autodoc;

public sealed class NCAutodocBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCAutodocWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCAutodocWindow>();
        _window.OnStart += () => SendMessage(new NCAutodocStartMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is NCAutodocUiState autodoc)
            _window?.UpdateState(autodoc);
    }
}
