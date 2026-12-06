// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Shared._NC.Dispatch;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._NC.Dispatch;

/// <summary>Grows the Trauma AV out of the sky when it lands and back into it when it leaves.</summary>
public sealed partial class NCTraumaDropshipVisualSystem : EntitySystem
{
    /// <summary>How much larger the hull looks at the top of its descent.</summary>
    private const float SkyScale = 1.8f;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NCTraumaDropshipComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var dropship, out var sprite))
        {
            var seconds = (float) Math.Max(0.01, dropship.Transition.TotalSeconds);
            var down = Math.Clamp((float) (now - dropship.Landed).TotalSeconds / seconds, 0f, 1f);
            var up = dropship.Departing is { } departing
                ? Math.Clamp((float) (now - departing).TotalSeconds / seconds, 0f, 1f)
                : 0f;

            // Eased: fast high up, gentle near the ground.
            var height = 1f - EaseOut(down) + EaseIn(up);
            var scale = dropship.Scale * (1f + (SkyScale - 1f) * height);
            _sprite.SetScale((uid, sprite), new Vector2(scale, scale));
            _sprite.SetColor((uid, sprite), Color.White.WithAlpha(Math.Clamp(1f - height, 0f, 1f)));
        }
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    private static float EaseIn(float t) => t * t;
}
