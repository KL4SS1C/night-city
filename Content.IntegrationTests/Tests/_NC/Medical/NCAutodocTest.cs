// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._NC.Medical.Autodoc;
using Content.Server._NC.Medical.Physiology;
using Content.Shared._NC.ActionResolution;
using Content.Shared._NC.Combat.Targeting;
using Content.Shared._NC.Medical.Anatomy;
using Content.Shared._NC.Medical.Autodoc;
using Content.Shared._NC.Medical.Physiology;
using Content.Shared._NC.Medical.Trauma;
using Content.Shared._NC.Medical.Wounds;
using Content.Shared.Body;
using Content.Shared.Buckle;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Server.Power.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Medical;

[TestFixture]
[TestOf(typeof(NCAutodocSystem))]
public sealed class NCAutodocTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedMapSystem _maps = default!;
    [SidedDependency(Side.Server)] private SharedBuckleSystem _buckle = default!;
    [SidedDependency(Side.Server)] private NCPhysiologySystem _physiology = default!;
    [SidedDependency(Side.Server)] private NCAutodocSystem _autodoc = default!;

    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
    };

    [Test]
    [RunOnSide(Side.Server)]
    public void TreatmentClosesWoundsSetsBonesAndRestoresBlood()
    {
        var (patient, autodoc) = Prepared();
        var woundId = CreateWound(patient, "NCZoneArmLeft", "ArmLeft", "SlashingImpact", 6f);
        var arm = SComp<BodyComponent>(patient).Organs!.ContainedEntities
            .First(organ => SEntMan.HasComponent<NCBoneComponent>(organ));
        SComp<NCBoneComponent>(arm).State = NCBoneState.BrokenStable;
        var nominal = _physiology.GetProfile(patient).NominalBloodVolume;
        SComp<NCCirculationComponent>(patient).BloodVolume = nominal * 0.6f;

        var plan = _autodoc.BuildPlan(autodoc, patient);
        Assert.Multiple(() =>
        {
            Assert.That(plan.Status, Is.EqualTo(NCAutodocPatientStatus.Treatable));
            Assert.That(plan.Lines.Any(line => line.Kind == NCAutodocLineKind.Fracture), Is.True);
            Assert.That(plan.Lines.Any(line => line.Kind == NCAutodocLineKind.Blood), Is.True);
            Assert.That(plan.Total, Is.GreaterThan(0));
        });

        Assert.That(_autodoc.TryStartTreatment(autodoc, patient, null, coverage: 1f), Is.True);
        Assert.That(autodoc.Comp.Active, Is.True);
        Assert.That(_buckle.TryUnbuckle(patient, patient, false), Is.False, "the pod holds the patient while it works");

        autodoc.Comp.Remaining = TimeSpan.Zero;
        _autodoc.Update(0.1f);

        var wounds = SComp<NCWoundContainerComponent>(patient);
        Assert.Multiple(() =>
        {
            Assert.That(autodoc.Comp.Active, Is.False);
            Assert.That(wounds.Wounds, Does.Not.ContainKey(woundId));
            Assert.That(SComp<NCBoneComponent>(arm).State, Is.EqualTo(NCBoneState.Intact));
            Assert.That(SComp<NCCirculationComponent>(patient).BloodVolume, Is.GreaterThanOrEqualTo(nominal * 0.99f));
            Assert.That(_autodoc.BuildPlan(autodoc, patient).Status, Is.EqualTo(NCAutodocPatientStatus.Healthy));
        });
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void IrreversiblyDeadPatientIsRefused()
    {
        var (patient, autodoc) = Prepared();
        SComp<NCPhysiologyComponent>(patient).Irreversible = true;

        Assert.That(_autodoc.BuildPlan(autodoc, patient).Status, Is.EqualTo(NCAutodocPatientStatus.Beyond));
        Assert.That(_autodoc.TryStartTreatment(autodoc, patient, null, coverage: 1f), Is.False);
    }

    private (EntityUid Patient, Entity<NCAutodocComponent> Autodoc) Prepared()
    {
        _maps.CreateMap(out var map);
        var patient = SEntMan.SpawnEntity("MobHuman", new MapCoordinates(Vector2.Zero, map));
        var autodoc = SEntMan.SpawnEntity("NCAutodoc", SComp<TransformComponent>(patient).Coordinates);
        // No grid in a test map: an autodoc without a power receiver counts as powered.
        SEntMan.RemoveComponent<ApcPowerReceiverComponent>(autodoc);
        Assert.That(_buckle.TryBuckle(patient, patient, autodoc), Is.True);
        return (patient, (autodoc, SComp<NCAutodocComponent>(autodoc)));
    }

    private Guid CreateWound(
        EntityUid body,
        ProtoId<NCTargetZonePrototype> zone,
        ProtoId<OrganCategoryPrototype> region,
        ProtoId<NCTraumaProfilePrototype> traumaProfile,
        float postArmorDamage)
    {
        var before = SEntMan.TryGetComponent<NCWoundContainerComponent>(body, out var existing)
            ? existing.Wounds.Keys.ToHashSet()
            : [];
        var request = new NCCombatTraumaRequest(
            NCActionResolutionId.New(),
            1,
            1,
            body,
            null,
            null,
            null,
            zone,
            region,
            traumaProfile,
            new DamageSpecifier(),
            FixedPoint2.New(postArmorDamage),
            FixedPoint2.Zero,
            FixedPoint2.New(postArmorDamage),
            FixedPoint2.Zero,
            Vector2.Zero,
            Vector2.UnitX,
            NCTraumaFlags.ArmorPenetrated,
            0f,
            TimeSpan.Zero);
        var trauma = new NCCombatTraumaRequestedEvent(request);
        SEntMan.EventBus.RaiseLocalEvent(body, ref trauma);
        Assert.That(trauma.Applied, Is.True);
        return SComp<NCWoundContainerComponent>(body).Wounds.Keys.Single(id => !before.Contains(id));
    }
}
