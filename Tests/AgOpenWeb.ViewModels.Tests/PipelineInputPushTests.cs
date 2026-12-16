// AgOpenWeb
// Copyright (C) 2024-2026 AgOpenWeb Contributors
// SPDX-License-Identifier: Apache-2.0

using AgOpenWeb.Models;
using AgOpenWeb.Models.Base;
using AgOpenWeb.Models.Sections;
using AgOpenWeb.Models.State;
using AgOpenWeb.Services.Interfaces;
using AgOpenWeb.Services.Logging;
using NSubstitute;

namespace AgOpenWeb.ViewModels.Tests;

/// <summary>
/// The services that used to read the UI-bound mirror (<c>ApplicationState</c>) get their
/// inputs pushed from the ViewModel instead, and the mirror is written only by
/// <c>ApplyGpsCycleResult</c> (CONTRIBUTING, Threading Model).
/// </summary>
[TestFixture]
public class PipelineInputPushTests
{
    [Test, NonParallelizable]
    public void CycleResult_RecordsLatestSteeringFeedback()
    {
        var builder = new MainViewModelBuilder();
        builder.AutoSteerService.LastSteerFeedback.Returns(
            new SteerFeedbackSample(new SteerModuleData(4.5, 0, 0, false, false, false, false, 80),
                Environment.TickCount64));
        var vm = builder.Build();

        vm.ApplyGpsCycleResult(new GpsCycleResult());

        var lines = GpsDataRecorder.Instance.ExportCsv().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var header = lines[0].TrimEnd('\r').Split(',');
        var row = lines[^1].TrimEnd('\r').Split(',');
        Assert.That(row[Array.IndexOf(header, "actual_steer_deg")], Is.EqualTo("4.50"));
        Assert.That(row[Array.IndexOf(header, "pwm_magnitude")], Is.EqualTo("80"));
    }

    [Test]
    public void CycleResult_WritesTheRollMirror()
    {
        var vm = new MainViewModelBuilder().Build();

        vm.ApplyGpsCycleResult(new GpsCycleResult { RollDegrees = 2.5, FixQuality = 4 });

        Assert.That(vm.State.Vehicle.Roll, Is.EqualTo(2.5), "the projector and roll-zero read State.Vehicle.Roll");
    }

    [Test]
    public void CommittedLocalPlane_IsPushedToThePipeline()
    {
        var builder = new MainViewModelBuilder();
        var vm = builder.Build();
        var plane = new LocalPlane(new Wgs84(43.7128, -74.006), new SharedFieldProperties());

        vm.State.Field.LocalPlane = plane;
        builder.GpsPipelineService.Received().SetLocalPlane(plane);

        vm.State.Field.LocalPlane = null; // field closed
        builder.GpsPipelineService.Received().SetLocalPlane(null);
    }

    [Test]
    public void HeadlandToggle_ReachesThePipelineAndSectionControl()
    {
        var builder = new MainViewModelBuilder();
        var vm = builder.Build();
        builder.GpsPipelineService.ClearReceivedCalls();
        builder.SectionControlService.ClearReceivedCalls();

        vm.IsHeadlandOn = true;

        builder.GpsPipelineService.Received().SetHeadlandOn(true);
        builder.SectionControlService.Received().SetFieldContext(Arg.Is<SectionFieldContext>(c => c.IsHeadlandOn));
    }

    [Test]
    public void BoundaryAndHeadlandLine_ReachSectionControlAsOneRecord()
    {
        var builder = new MainViewModelBuilder();
        var vm = builder.Build();
        var poly = new BoundaryPolygon();
        poly.Points.Add(new BoundaryPoint(0, 0, 0));
        poly.Points.Add(new BoundaryPoint(100, 0, 0));
        poly.Points.Add(new BoundaryPoint(100, 100, 0));
        poly.UpdateBounds();
        var boundary = new Boundary { OuterBoundary = poly };
        var headland = new List<Vec3> { new(10, 10, 0), new(90, 10, 0), new(90, 90, 0) };
        builder.SectionControlService.ClearReceivedCalls();

        vm.State.Field.CurrentBoundary = boundary;
        vm.State.Field.HeadlandLine = headland;

        builder.SectionControlService.Received().SetFieldContext(Arg.Is<SectionFieldContext>(c =>
            ReferenceEquals(c.Boundary, boundary) && ReferenceEquals(c.HeadlandLine, headland)));
    }

    [Test]
    public void SimulatorToggle_ReachesThePipeline()
    {
        var builder = new MainViewModelBuilder();
        var vm = builder.Build();
        builder.GpsPipelineService.ClearReceivedCalls();

        vm.IsSimulatorEnabled = !vm.IsSimulatorEnabled;

        builder.GpsPipelineService.Received().SetSimulatorEnabled(vm.IsSimulatorEnabled);
    }
}
