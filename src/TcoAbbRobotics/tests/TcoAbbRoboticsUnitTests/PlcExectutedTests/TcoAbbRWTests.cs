using System;
using NUnit.Framework;
using TcoAbbRoboticsTests;

namespace TcoAbbRoboticsUnitTests.PlcExecutedTests
{
    /// <summary>
    /// PLC executed tests of TcoAbbRW_v_8_2_x. Requires the TcoAbbRoboticsTests PLC running on the target set in the 'Tc3Target' environment variable.
    /// </summary>
    public class TcoAbbRWTests
    {
        TcoAbbRWTestContext sut = ConnectorFixture.Connector.MAIN._rwTestContext;

        [SetUp]
        public void TestSetup()
        {
            sut._simulate.Synchron = false;
            sut._simWriteAccessTaken.Synchron = false;
            sut._simStartBlocked.Synchron = false;
            sut._stopType.Synchron = 0;
            sut._simMovementBlocked.Synchron = false;
            sut._stopWhenCondition.Synchron = false;
            sut._stopWhenSecondCondition.Synchron = false;
            sut._stopWhenSecondType.Synchron = 0;
            sut._masterMode.Synchron = 0;
            sut._zone.Synchron = 0;
            sut._zoneAllowed.Synchron = false;
            sut._moveParams.ActionNo.Synchron = 0;
            for (var i = 0; i < 4; i++)
            {
                sut._zoneFreeBytes[i].Synchron = 0;
            }
            for (var i = 0; i < 32; i++)
            {
                sut._sut._control.ZoneEntryAllowed[i].Synchron = false;
            }
            // the component keeps these over Restore by design
            sut._sut._movementIsUnfinished.Synchron = false;
            sut._sut._discardRequested.Synchron = false;
            sut._sut._masterMode.Synchron = 0;
            sut._sut._control.MasterMode.Synchron = 0;
            sut._sut._config.ErrorTime.Synchron = TimeSpan.Zero;
            ResetRobotSide();
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.Restore);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);
        }

        private void ResetRobotSide()
        {
            var s = sut._sim;
            s.AutoOn.Synchron = false;
            s.CycleOn.Synchron = false;
            s.EmgStop.Synchron = false;
            s.Error.Synchron = false;
            s.MoveActive.Synchron = false;
            s.MoveInactive.Synchron = false;
            s.MotorOff.Synchron = false;
            s.MotorOn.Synchron = false;
            s.MotorOffState.Synchron = false;
            s.MotorOnState.Synchron = false;
            s.ProgExecError.Synchron = false;
            s.SafetyOk.Synchron = false;
            s.WriteAccessAvailable.Synchron = false;
            s.PpMoved.Synchron = false;
            s.MotionSupervision.Synchron = false;
            s.WriteAccess.Synchron = false;
            s.RemoteAccess.Synchron = false;
            s.EventId.Synchron = 0;
            s.ActionNo.Synchron = 0;
        }

        /// <summary>
        /// Robot in automatic mode, safety circuit closed, remote access allowed, motors off, program stopped.
        /// </summary>
        private void HealthyRobot()
        {
            var s = sut._sim;
            s.AutoOn.Synchron = true;
            s.SafetyOk.Synchron = true;
            s.RemoteAccess.Synchron = true;
            sut._simulate.Synchron = true;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);
        }

        private void HealthyRobotWithMotorsOn()
        {
            HealthyRobot();
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartMotors);
            Assert.IsTrue(sut._taskDone.Synchron, "arrange: motors on");
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.Restore);
        }

        private void HealthyRobotWithProgramRunning()
        {
            HealthyRobot();
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartMotorsAndProgram);
            Assert.IsTrue(sut._taskDone.Synchron, "arrange: program running");
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.Restore);
        }

        private static bool Bit(byte value, int bit) => (value & (1 << bit)) != 0;

        private byte Out(int index) => sut._io.Out.Outputs[index].Synchron;

        private bool WriteAccessOutput => Bit(Out(0), 1);

        private void AssertNoStartCommandIsSet()
        {
            Assert.IsFalse(WriteAccessOutput, "WriteAccess");
            Assert.IsFalse(Bit(Out(0), 4), "MotorOn");
            Assert.IsFalse(Bit(Out(1), 0), "StartProgram");
            Assert.IsFalse(Bit(Out(1), 1), "StartAtMain");
        }

        private void AssertNoStopCommandIsSet()
        {
            Assert.IsFalse(Bit(Out(0), 3), "MotorOff");
            Assert.IsFalse(Bit(Out(1), 2), "StopProgram");
            Assert.IsFalse(Bit(Out(1), 3), "QuickStop");
            Assert.IsFalse(Bit(Out(1), 4), "SoftStop");
        }

        [Test]
        [Timeout(10000)]
        public void WriteAccessSignalsAreMapped()
        {
            var s = sut._sim;
            s.WriteAccessAvailable.Synchron = true;
            s.WriteAccess.Synchron = true;
            s.RemoteAccess.Synchron = true;
            sut._sut._control.WriteAccess.Synchron = true;

            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            var state = sut._sut._status.State;
            Assert.IsTrue(state.WriteAccessAvailable.Synchron);
            Assert.IsTrue(state.WriteAccess.Synchron);
            Assert.IsTrue(state.RemoteAccess.Synchron);
            Assert.IsTrue(WriteAccessOutput);
        }

        [Test]
        [Timeout(30000)]
        public void StartMotorsDoesNotNeedWriteAccess()
        {
            HealthyRobot();
            sut._simWriteAccessTaken.Synchron = true;

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartMotors);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.MotorOnState.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            AssertNoStartCommandIsSet();
        }


        [Test]
        [Timeout(30000)]
        public void StartMotorsDoesNotPulseMotorOnWithSafetyCircuitOpen()
        {
            HealthyRobot();
            sut._sim.SafetyOk.Synchron = false;

            sut.ExecuteProbeRun(200, (int)eTcoAbbRWTests.StartMotors);

            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsFalse(sut._motorOnSeen.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramTakesWriteAccessAndReleasesItWhenProgramRuns()
        {
            HealthyRobotWithMotorsOn();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.IsTrue(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(1, sut._startProgramPulses.Synchron);
            Assert.AreEqual(0, sut._startAtMainPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartAtMainTakesWriteAccessAndReleasesItWhenProgramRuns()
        {
            HealthyRobotWithMotorsOn();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartAtMain);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.AreEqual(0, sut._startProgramPulses.Synchron);
            Assert.AreEqual(1, sut._startAtMainPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartMotorsAndProgramTakesWriteAccessBeforeMotorsOn()
        {
            HealthyRobot();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartMotorsAndProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.MotorOnState.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.AreEqual(1, sut._startProgramPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramWaitsWhileWriteAccessIsNotAvailable()
        {
            HealthyRobotWithMotorsOn();
            sut._simWriteAccessTaken.Synchron = true;

            sut.ExecuteProbeRun(200, (int)eTcoAbbRWTests.StartProgram);

            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(0, sut._startProgramPulses.Synchron);

            // write access becomes available, the task continues
            sut._simWriteAccessTaken.Synchron = false;
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(1, sut._startProgramPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramDoesNotRequestWriteAccessWithoutRemoteAccess()
        {
            HealthyRobotWithMotorsOn();
            sut._sim.RemoteAccess.Synchron = false;

            sut.ExecuteProbeRun(200, (int)eTcoAbbRWTests.StartProgram);

            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(0, sut._startProgramPulses.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramEndsWithErrorAndReleasesWriteAccessWhenRobotDoesNotStart()
        {
            HealthyRobotWithMotorsOn();
            sut._simStartBlocked.Synchron = true;
            sut._sut._config.ErrorTime.Synchron = TimeSpan.FromSeconds(2);

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);
            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskError.Synchron);
            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsTrue(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(1, sut._startProgramPulses.Synchron, "single start pulse, no retry");
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramReleasesWriteAccessWhenAborted()
        {
            HealthyRobotWithMotorsOn();
            sut._simStartBlocked.Synchron = true;

            sut.ExecuteProbeRun(100, (int)eTcoAbbRWTests.StartProgram);
            Assert.IsTrue(WriteAccessOutput, "write access is held while the task waits for the program");

            sut._sut._startProgramTask._abortRequest.Synchron = true;
            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramReleasesStopCommandsBeforeStart()
        {
            HealthyRobotWithMotorsOn();
            sut._sut._control.StopProgram.Synchron = true;
            sut._sut._control.QuickStop.Synchron = true;
            sut._sut._control.SoftStop.Synchron = true;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron, "start pulse sent while a stop command was set");
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramIsDoneWithoutWriteAccessWhenProgramAlreadyRuns()
        {
            HealthyRobotWithProgramRunning();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(0, sut._startProgramPulses.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StopProgramDoesNotNeedWriteAccess()
        {
            HealthyRobotWithProgramRunning();
            sut._simWriteAccessTaken.Synchron = true;

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopProgram);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsFalse(sut._sut._status.State.CycleOn.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StopMovementsAndProgramReleasesItsStopCommands()
        {
            HealthyRobotWithProgramRunning();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopMovementsAndProgram);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsFalse(sut._sut._status.State.CycleOn.Synchron);
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StopMotorsReleasesMotorOff()
        {
            HealthyRobotWithMotorsOn();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopMotors);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.MotorOffState.Synchron);
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StopProgramReleasesWriteAccessLeftByInterruptedStart()
        {
            HealthyRobotWithMotorsOn();
            sut._simStartBlocked.Synchron = true;
            sut.ExecuteProbeRun(100, (int)eTcoAbbRWTests.StartProgram);
            Assert.IsTrue(WriteAccessOutput, "write access is held while the task waits for the program");

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopProgram);
            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            AssertNoStartCommandIsSet();
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void StartAfterStopIsAccepted()
        {
            HealthyRobotWithProgramRunning();
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopProgram);
            Assert.IsTrue(sut._taskDone.Synchron, "arrange: program stopped");
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.Restore);

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
        }

        private const short SoftStop = 10;
        private const short QuickStop = 20;

        /// <summary>
        /// Program running and a movement the robot never reports as finished: the movement task stays busy.
        /// </summary>
        private void HealthyRobotWithMovementRunning()
        {
            HealthyRobotWithProgramRunning();
            sut._simMovementBlocked.Synchron = true;
            sut._moveParams.ActionNo.Synchron = 5;
            sut.ExecuteProbeRun(50, (int)eTcoAbbRWTests.StartMovements);
            Assert.IsFalse(sut._taskDone.Synchron, "arrange: movement not finished");
            Assert.IsFalse(sut._taskError.Synchron, "arrange: movement task without error");
            Assert.IsTrue(sut._movementUnfinished.Synchron, "arrange: movement unfinished");
        }

        [Test]
        [Timeout(10000)]
        public void ZoneFreeAndEventIdAreMapped()
        {
            sut._zoneFreeBytes[0].Synchron = 0x05;
            sut._zoneFreeBytes[1].Synchron = 0x00;
            sut._zoneFreeBytes[2].Synchron = 0x00;
            sut._zoneFreeBytes[3].Synchron = 0x80;
            sut._sim.EventId.Synchron = 0x01020304;

            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            var state = sut._sut._status.State;
            Assert.IsTrue(state.ZoneFree[0].Synchron);
            Assert.IsFalse(state.ZoneFree[1].Synchron);
            Assert.IsTrue(state.ZoneFree[2].Synchron);
            Assert.IsFalse(state.ZoneFree[8].Synchron);
            Assert.IsFalse(state.ZoneFree[30].Synchron);
            Assert.IsTrue(state.ZoneFree[31].Synchron);
            Assert.AreEqual(0x01020304u, state.EventId.Synchron);
        }

        [Test]
        [Timeout(10000)]
        public void ZoneEntryAllowedIsSentInBytes44To47()
        {
            sut._zone.Synchron = 1;
            sut._zoneAllowed.Synchron = true;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsTrue(sut._zoneSetResult.Synchron);

            sut._zone.Synchron = 31;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsTrue(sut._zoneSetResult.Synchron);

            Assert.AreEqual(0x02, Out(44));
            Assert.AreEqual(0x00, Out(45));
            Assert.AreEqual(0x00, Out(46));
            Assert.AreEqual(0x80, Out(47));
        }

        [Test]
        [Timeout(10000)]
        public void SetZoneEntryAllowedRejectsZoneOutOfRange()
        {
            sut._zoneAllowed.Synchron = true;

            sut._zone.Synchron = 32;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsFalse(sut._zoneSetResult.Synchron);
            Assert.IsFalse(sut._zoneViolation.Synchron);

            sut._zone.Synchron = -1;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsFalse(sut._zoneSetResult.Synchron);
            Assert.IsFalse(sut._zoneViolation.Synchron);

            for (var i = 44; i <= 47; i++)
            {
                Assert.AreEqual(0x00, Out(i));
            }
        }

        [Test]
        [Timeout(10000)]
        public void CheckZoneViolationIsTrueOnlyInZoneThatIsNotAllowed()
        {
            // the robot is in zone 3 (not free), zone 4 is free
            sut._zoneFreeBytes[0].Synchron = 0x10;

            sut._zone.Synchron = 3;
            sut._zoneAllowed.Synchron = false;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsTrue(sut._zoneViolation.Synchron, "in the zone, entry not allowed");

            sut._zoneAllowed.Synchron = true;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsFalse(sut._zoneViolation.Synchron, "in the zone, entry allowed");

            sut._zone.Synchron = 4;
            sut._zoneAllowed.Synchron = false;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Zones);
            Assert.IsFalse(sut._zoneViolation.Synchron, "zone is free");
        }

        [Test]
        [Timeout(30000)]
        public void StopMovementsWhenSendsSoftStopOnlyWhileConditionHolds()
        {
            HealthyRobotWithProgramRunning();
            sut._stopType.Synchron = SoftStop;
            sut._stopWhenCondition.Synchron = true;

            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(Bit(Out(1), 4), "SoftStop");
            Assert.IsFalse(Bit(Out(1), 3), "QuickStop");
            Assert.IsTrue(sut._sut._status.SoftStopSent.Synchron);
            Assert.IsFalse(sut._sut._status.QuickStopSent.Synchron);
            Assert.IsTrue(sut._stopMovementsRequested.Synchron);
            Assert.IsFalse(sut._sut._control.SoftStop.Synchron, "the stop is not written into the control structure");

            sut._stopWhenCondition.Synchron = false;
            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            AssertNoStopCommandIsSet();
            Assert.IsFalse(sut._sut._status.SoftStopSent.Synchron);
            Assert.IsFalse(sut._stopMovementsRequested.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StopMovementsWhenQuickStopWinsOverSoftStop()
        {
            HealthyRobotWithProgramRunning();
            sut._stopType.Synchron = SoftStop;
            sut._stopWhenCondition.Synchron = true;
            sut._stopWhenSecondType.Synchron = QuickStop;
            sut._stopWhenSecondCondition.Synchron = true;

            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(Bit(Out(1), 3), "QuickStop");
            Assert.IsFalse(Bit(Out(1), 4), "SoftStop");
            Assert.IsTrue(sut._sut._status.QuickStopSent.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StopMovementsWhenBlocksStartProgram()
        {
            HealthyRobotWithMotorsOn();
            sut._stopType.Synchron = SoftStop;
            sut._stopWhenCondition.Synchron = true;

            sut.ExecuteProbeRun(100, (int)eTcoAbbRWTests.StartProgram);

            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsFalse(sut._taskError.Synchron);
            Assert.IsFalse(sut._writeAccessSeen.Synchron);
            Assert.AreEqual(0, sut._startProgramPulses.Synchron);

            // the end of the condition starts nothing by itself, a new call of the task does
            sut._stopWhenCondition.Synchron = false;
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StartProgram);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(1, sut._startProgramPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void StartProgramIsAbortedWithoutErrorWhenStopBegins()
        {
            HealthyRobotWithMotorsOn();
            sut._simStartBlocked.Synchron = true;
            sut.ExecuteProbeRun(100, (int)eTcoAbbRWTests.StartProgram);
            Assert.IsTrue(WriteAccessOutput, "arrange: the start task is running");

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.StopProgram);
            sut.ExecuteProbeRun(5, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.IsFalse(sut._startProgramTaskError.Synchron, "the start task is aborted, not failed");
            AssertNoStartCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void RunningMovementSurvivesStopMovementsWhen()
        {
            HealthyRobotWithMovementRunning();
            sut._stopType.Synchron = SoftStop;
            sut._stopWhenCondition.Synchron = true;

            sut.ExecuteProbeRun(20, (int)eTcoAbbRWTests.StartMovements);

            Assert.IsFalse(sut._taskError.Synchron, "the movement task stays busy");
            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsTrue(sut._movementUnfinished.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void ModeChangeWithoutUnfinishedMovementOnlyWritesTheMode()
        {
            HealthyRobotWithProgramRunning();
            sut._masterMode.Synchron = 3;

            sut.ExecuteProbeRun(20, (int)eTcoAbbRWTests.ModeChange);

            Assert.AreEqual(3, Out(3));
            Assert.IsFalse(sut._discardBusy.Synchron);
            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.AreEqual(0, sut._startAtMainPulses.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron, "the program keeps running");
        }

        [Test]
        [Timeout(30000)]
        public void ModeChangeWithUnfinishedMovementRestartsTheProgramFromMain()
        {
            HealthyRobotWithMovementRunning();
            sut._masterMode.Synchron = 3;

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.ModeChange);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.ModeChange);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(1, sut._startAtMainPulses.Synchron);
            Assert.AreEqual(0, sut._startRejected.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.IsFalse(sut._movementUnfinished.Synchron);
            Assert.IsFalse(sut._sut._status.State.WriteAccess.Synchron);
            Assert.AreEqual(255, Out(7), "the action number of the discarded movement is not sent any more");
            AssertNoStartCommandIsSet();
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void DiscardWaitsWithStartAtMainUntilTheStopIsReleased()
        {
            HealthyRobotWithMovementRunning();
            sut._stopType.Synchron = SoftStop;
            sut._stopWhenCondition.Synchron = true;
            sut._masterMode.Synchron = 3;

            sut.ExecuteProbeRun(150, (int)eTcoAbbRWTests.ModeChange);

            Assert.IsTrue(sut._discardBusy.Synchron);
            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.AreEqual(0, sut._startAtMainPulses.Synchron);
            Assert.IsFalse(WriteAccessOutput);

            sut._stopWhenCondition.Synchron = false;
            sut.ExecuteProbeRun((int)eTcoAbbRWTests.ModeChange);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(1, sut._startAtMainPulses.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
        }

        [Test]
        [Timeout(30000)]
        public void DiscardMovementRestartsTheProgramFromMain()
        {
            HealthyRobotWithMovementRunning();

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.DiscardMovement);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(1, sut._startAtMainPulses.Synchron);
            Assert.IsTrue(sut._sut._status.State.CycleOn.Synchron);
            Assert.IsFalse(sut._movementUnfinished.Synchron);
            AssertNoStartCommandIsSet();
            AssertNoStopCommandIsSet();
        }

        [Test]
        [Timeout(30000)]
        public void ResetAllOutputsClearsCommandsAndKeepsZoneEntryAllowed()
        {
            sut._sut._control.Tool_1_Extend.Synchron = true;
            sut._sut._control.LimitSpeed.Synchron = true;
            sut._sut._control.MasterMode.Synchron = 3;
            sut._sut._control.GlobalSpeed.Synchron = 50;
            sut._sut._control.ActionNo.Synchron = 7;
            sut._sut._control.ZoneEntryAllowed[3].Synchron = true;
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);
            Assert.AreEqual(0x02, Out(2), "arrange: tool output is sent");

            sut.ExecuteProbeRun((int)eTcoAbbRWTests.ResetAllOutputs);
            sut.ExecuteProbeRun(2, (int)eTcoAbbRWTests.Run);

            Assert.IsTrue(sut._taskDone.Synchron);
            Assert.AreEqual(0x00, Out(0));
            Assert.AreEqual(0x00, Out(1));
            Assert.AreEqual(0x00, Out(2));
            Assert.AreEqual(0, Out(3));
            Assert.AreEqual(255, Out(7));
            Assert.AreEqual(0, Out(8));
            Assert.AreEqual(0x08, Out(44), "ZoneEntryAllowed is owned by the application");
        }

        [Test]
        [Timeout(30000)]
        public void ResetAllOutputsDoesNotStartWhileStartTaskIsRunning()
        {
            HealthyRobotWithMotorsOn();
            sut._simStartBlocked.Synchron = true;
            sut.ExecuteProbeRun(100, (int)eTcoAbbRWTests.StartProgram);
            Assert.IsTrue(WriteAccessOutput, "arrange: the start task is running");

            sut.ExecuteProbeRun(20, (int)eTcoAbbRWTests.ResetAllOutputs);

            Assert.IsFalse(sut._taskDone.Synchron);
            Assert.IsTrue(WriteAccessOutput, "the start task keeps its write access request");
        }
    }
}
