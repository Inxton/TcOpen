# TcoAbbRobotics

## Introduction

**TcoAbbRobotics** is a set of libraries for ABB robot controllers on the [TwinCAT 3](https://www.beckhoff.com/en-en/products/automation/twincat/twincat-3-build-4024/) PLC platform and the [TcOpen](https://github.com/TcOpenGroup/TcOpen#readme) framework. The robot is connected over Profinet.

| Component | Controller | Hardware structure |
|---|---|---|
| `TcoIrc5_v_1_x_x` | IRC5 | `TcoIrc5_IO_v_1_x_x` |
| `TcoOmnicore_v_1_x_x` | OmniCore, RobotWare 7 | `TcoOmnicore_IO_v_1_x_x` |
| `TcoAbbRW_v_8_2_x` | OmniCore, RobotWare 8.2 | `TcoAbbRW_IO_v_8_2_x` |

The package consists of a PLC library providing the control logic and its .NET twin counterpart aimed at the visualization part.

The steps below use `TcoIrc5_v_1_x_x` and `TcoOmnicore_v_1_x_x`. `TcoAbbRW_v_8_2_x` is used the same way; what is different is described in [OmniCore with RobotWare 8.2](#omnicore-with-robotware-82---tcoabbrw_v_8_2_x).

## General TcOpen Prerequisites

**Check general prerequisites for TcOpen [here](https://github.com/TcOpenGroup/TcOpen#prerequisites).**

## TcoAbbRobotics

### PLC environment

---
#### **_Preconditions:_** The **`gsdml`** file of the robot controller is copied into the subfolder `..\Config\Io\Profinet\` of the TwinCAT 3 installation folder before Visual Studio is opened. The files are in `.\src\TcoAbbRobotics\assets\` and `.\src\TcoAbbRobotics\src\TcoAbbRoboticsConnector\ddf\`. The Profinet interface of the robot controller is activated and configured in RobotStudio or on the teach pendant of the robot.
---

#### **_Preconditions:_** The robot program is a part of this repository (`.\src\TcoAbbRobotics\src\Robot\`). Open it in **RobotStudio** and transfer it to the robot.
---

#### Implementation steps

#### 1. Declare the hardware structures in the Global Variable list (GVL).
```csharp
VAR_GLOBAL
	Robot1	:	TcoAbbRobotics.TcoIrc5_IO_v_1_x_x;
	Robot2	:	TcoAbbRobotics.TcoOmnicore_IO_v_1_x_x;
END_VAR
```
#### 2. Build the XAE project.

#### 3. Add the Profinet master device, set its network adapter and network parameters.

#### 4. Scan for new Profinet devices, or use the prepared `xti` files with `Add Existing`. The files are in `.\src\TcoAbbRobotics\src\TcoAbbRoboticsConnector\ddf\`: `robot1.xti` is valid for IRC5 and `robot2.xti` for OmniCore.

#### 5. Link the GVL structures with the hardware. Refer to the Beckhoff documentation for guidance on the mapping.

#### 6. Create a function block that extends the **`TcoCore.TcoContext`** function block.

#### 7. In the declaration part of the function block add an instance of **`TcoAbbRobotics.TcoIrc5_v_1_x_x`** or **`TcoAbbRobotics.TcoOmnicore_v_1_x_x`**.

```csharp
FUNCTION_BLOCK WpfContext EXTENDS TcoCore.TcoContext
VAR
    _serviceModeActive : BOOL;
    {attribute addProperty Name "<#Abb IRC 5#>"}
    _robot1 : TcoAbbRobotics.TcoIrc5_v_1_x_x(THIS^);
    {attribute addProperty Name "<#Abb Omnicore#>"}
    _robot2 : TcoAbbRobotics.TcoOmnicore_v_1_x_x(THIS^);
END_VAR
```

#### 8. Add the **`Main`** method to the function block and call the instances in it with the mapped hardware structure. The call of the method `Service()` allows the control of the component from the visualization (service / manual mode).

```csharp
IF _serviceModeActive THEN
    _robot1.Service();
    _robot2.Service();
END_IF

_robot1(inoData := GVL.Robot1);
_robot2(inoData := GVL.Robot2);
```

#### 9. In the declaration part of the **`MAIN(PRG)`** create an instance of the function block created in the step 6.
```csharp
PROGRAM MAIN
VAR
    _wpfContext : WpfContext;
END_VAR
```

#### 10. In the body of the **`MAIN(PRG)`** call the **`Run()`** method of the instance created in the previous step.

```csharp
_wpfContext.Run();
```

#### 11. Build and save the XAE project.

#### 12. Activate the configuration, load the PLC program and switch the PLC into the run mode.

-------------------------------

### .NET environment

---
#### **_Preconditions:_** All necessary packages are installed, all necessary references are set, the connector to the target PLC is set.
---

#### Implementation steps

#### 1. Run the **`Vortex Builder`**.

#### 2. In the **`MainWindow.xaml`** set the **`DataContext`** to the twin of the PLC (`TcoAbbRoboticsTestsPlc`).
```xml
<Window x:Class="TcoAbbRobotics.Wpf.Sandbox.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:tcopen="clr-namespace:TcoAbbRoboticsTests;assembly=TcoAbbRoboticsTestsConnector"
        xmlns:vortex="http://vortex.mts/xaml"
        Title="MainWindow"
        Width="800"
        Height="450"
        DataContext="{x:Static tcopen:Entry.TcoAbbRoboticsTestsPlc}"
        mc:Ignorable="d">

</Window>
```

The twin is created in `Entry.cs` of the connector project; the AMS ID of the target is read from the environment variable `Tc3Target`.

```csharp
static string TargetAmsId = Environment.GetEnvironmentVariable("Tc3Target");
static int TargetAmsPort = 852;

public static TcoAbbRoboticsTestsTwinController TcoAbbRoboticsTestsPlc { get; }
    = new TcoAbbRoboticsTestsTwinController(Vortex.Adapters.Connector.Tc3.Adapter.Tc3ConnectorAdapter.Create(TargetAmsId, TargetAmsPort, true));
```

#### 3. Insert a **`RenderableContentControl`** into the window and bind its **`DataContext`** to the instance of the component (`_robot1`, `_robot2`), using the **`PresentationType`** of the value **`Service`**.
```xml
<vortex:RenderableContentControl DataContext="{Binding MAIN._wpfContext._robot1}" PresentationType="Service"/>
<vortex:RenderableContentControl DataContext="{Binding MAIN._wpfContext._robot2}" PresentationType="Service"/>
```

#### 4. After starting the application and expanding the view, the final view should look as follows:

Collapsed service view

![](assets/robotCollapsed.png)

Expanded (detailed info) view

![](assets/robotExpanded.png)

Service view reporting an error notification

![](assets/robotEstopActive.png)

### Sandbox

The sandbox application `.\src\TcoAbbRobotics\tests\TcoAbbRobotics.Wpf.Sandbox\` works with the PLC project `TcoAbbRoboticsTests` (`.\src\TcoAbbRobotics\src\XaeTcoAbbRobotics\`). The robots and the example sequences are in the function block `WpfContext`; set `MAIN._wpfContextCall` to `TRUE` to run it.

| Tab | Content |
|---|---|
| Robot IRC5, Robot Omnicore, Robot RW8 | service view of `_robot1`, `_robot2`, `_robot3` |
| SequenceTest Irc5, SequenceTest Omnicore | example sequence (`Sequence1`, `Sequence2`) with the service view of the robot |
| SequenceTest RW8 | example sequence of `TcoAbbRW_v_8_2_x` (`Sequence3`) with the signals of the application, see [Example in the sandbox](#example-in-the-sandbox) |
| Diagnostic | messages of the context |

Only one of the three sequences runs at a time.

### PLC example usage in a sequencer

The example is `Sequence1` of `WpfContext` (`TcoIrc5_v_1_x_x`); `Sequence2` is the same for `TcoOmnicore_v_1_x_x`.

```csharp
seq REF= _sequence1;

seq.Open();
seq.Observer := _observer;

IF (seq.Step(inStepID := 0,
    inEnabled := TRUE,
    inStepDescription := 'READY TO START')) THEN
    //--------------------------------------------------------
	_param.GlobalSpeed :=100;
		_noOfAttmets:=0;

	answer := _dialog
			.Show()
			.WithType(eDialogType.Question)
			.WithCaption('Ready to go?')
			.WithText('Do you really want to start movements? Do we go ahead?')
			.WithYesNo().Answer;
			//

	 IF (answer = TcoCore.eDialogAnswer.Yes) THEN
		seq.CompleteStep();
	 ELSIF(answer = TcoCore.eDialogAnswer.No) THEN
		_sequence1Task.Restore();
	 END_IF;

    //--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 10,
    inEnabled := TRUE,
    inStepDescription := 'RESTORE')) THEN
//--------------------------------------------------------

	_robot1.Restore();
	seq.CompleteStep();

//--------------------------------------------------------
END_IF;
IF (seq.Step(inStepID := 11,
    inEnabled := TRUE,
    inStepDescription := 'STOP MOVEMENTS AND PROGRAM')) THEN
//--------------------------------------------------------

	 	IF _robot1.StopMovementsAndProgram(inStopType:=eTcoRoboticsStopType.Soft).Done  THEN
			seq.CompleteStep();
		END_IF

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 12,
    inEnabled := TRUE,
    inStepDescription := 'START AT MAIN')) THEN
//--------------------------------------------------------

	 	IF _robot1.StartAtMain().Done  THEN
			seq.CompleteStep();
		END_IF;

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 13,
    inEnabled := TRUE,
    inStepDescription := 'START MOTORS AND PROGRAM')) THEN
//--------------------------------------------------------

	 	IF _robot1.StartMotorsAndProgram().Done  THEN
			seq.CompleteStep();
		END_IF;

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 14,
    inEnabled := TRUE,
    inStepDescription := 'START MOVEMENTS')) THEN
//--------------------------------------------------------
	_maxAllowedAttempts:=10;

	seq.CompleteStep();

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 15,
    inEnabled := TRUE,
    inStepDescription := 'START MOVEMENTS')) THEN
//--------------------------------------------------------
	_param.ActionNo:=100;

	IF _robot1.StartMovements(inData:=_param).Done   THEN
		seq.CompleteStep();
		_robot1.Restore();
	END_IF

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 16,
    inEnabled := TRUE,
    inStepDescription := 'START ANOTHER MOVE MOVEMENTS')) THEN
//--------------------------------------------------------
	_param.ActionNo:=1;
	_param.GlobalSpeed:=90;
	IF _robot1.StartMovements(inData:=_param).Done  THEN
		IF _noOfAttmets<_maxAllowedAttempts THEN
			_noOfAttmets:=_noOfAttmets+1;
			seq.RequestStep(14);
			_robot1.Restore();
		ELSE
		seq.CompleteStep();
		end_if;
	END_IF

//--------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 500,
    inEnabled := TRUE,
    inStepDescription := 'EXAMPLE OF MOVMENT ABORTED')) THEN
//    --------------------------------------------------------

	answer := _dialog
			.Show()
			.WithType(eDialogType.Question)
			.WithCaption('Abort movement?')
			.WithText('Do you  want to start movements and abort it?')
			.WithYesNo().Answer;

	 IF (answer = TcoCore.eDialogAnswer.Yes) THEN
		seq.CompleteStep();
	 ELSIF(answer = TcoCore.eDialogAnswer.No) THEN
		_sequence1Task.Restore();
	 END_IF;

//    --------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 525,
    inEnabled := TRUE,
    inStepDescription := 'STOP MOVEMENT  EXAMPLE')) THEN
//    --------------------------------------------------------

		answer := _dialog
			.Show()
			.WithType(eDialogType.Question)
			.WithCaption('Movement running')
			.WithText('Do you  want to abort movement?')
			.WithYesNo().Answer;

		 IF (answer = TcoCore.eDialogAnswer.Yes) THEN
			_robot1.StopMovements(inStopType:=TcoAbstractions.eTcoRoboticsStopType.Quick);
			seq.CompleteStep();
		 ELSIF(answer = TcoCore.eDialogAnswer.No) THEN
			_sequence1Task.Restore();
		 END_IF;

	_param.ActionNo:=100;
	_param.GlobalSpeed :=20;
	IF _robot1.StartMovements(inData:=_param).Done  THEN
		seq.CompleteStep();
	END_IF

//    --------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := 600,
    inEnabled := TRUE,
    inStepDescription := 'ASKING FOR RESTORING')) THEN
//    --------------------------------------------------------

	answer := _dialog
			.Show()
			.WithType(eDialogType.Question)
			.WithCaption('Question?')
			.WithText('Do you want to restore TcoIrc5 component?')
			.WithYesNo().Answer;

	 IF (answer = TcoCore.eDialogAnswer.Yes) THEN
		_robot1.Restore();
		seq.CompleteStep();
	 ELSIF(answer = TcoCore.eDialogAnswer.No) THEN
		_sequence1Task.Restore();
	 END_IF;
//    --------------------------------------------------------
END_IF;

IF (seq.Step(inStepID := seq.RESTORE_STEP_ID,
    inEnabled := TRUE,
    inStepDescription := 'RETURN TO THE START OF THE SEQUENCE')) THEN
    //--------------------------------------------------------
    	seq.CompleteSequence();
    //--------------------------------------------------------
END_IF;

seq.Close();
```

## OmniCore with RobotWare 8.2 - `TcoAbbRW_v_8_2_x`

`TcoAbbRobotics.TcoAbbRW_v_8_2_x` is the component for OmniCore controllers running RobotWare 8.2. It is used the same way as `TcoOmnicore_v_1_x_x` (steps above), with the hardware structure `TcoAbbRobotics.TcoAbbRW_IO_v_8_2_x`:

```csharp
VAR_GLOBAL
	Robot3	:	TcoAbbRobotics.TcoAbbRW_IO_v_8_2_x;
END_VAR

{attribute addProperty Name "<#Abb RW8#>"}
_robot3 : TcoAbbRobotics.TcoAbbRW_v_8_2_x(THIS^);

_robot3(inoData := GVL.Robot3);
```

Device description: `GSDML-V2.46-ABB-Robotics-OmniCore-20260330.xml` (`.\src\TcoAbbRobotics\assets\` and `.\src\TcoAbbRobotics\src\TcoAbbRoboticsConnector\ddf\`). Module configuration: `DI 64 bytes` + `DO 64 bytes`.

### Starting and stopping the program

RobotWare 8 accepts the start commands only from a control station that holds write access. The start tasks take and release write access themselves; the application only calls the task.

Required controller configuration (topic *Controller*, type *Control Station*): *Motion Control* = `Yes`, *Implicit Write Access* = `No`. The system input *Write Access*, the system output *Write Access Status* and the start inputs must belong to the same control station. Remote access must be allowed on the FlexPendant.

`StartProgram()` (continue) and `StartAtMain()` (start from the beginning):

1. release the stop commands (`StopProgram`, `QuickStop`, `SoftStop`, `StopCycle`, `StopInstruction`) - the controller rejects a start while one of them is set
2. wait for `AutoOn`; `StartAtMain` also waits until the program is stopped (`CycleOn` = 0), `StartProgram` is done at once when the program already runs
3. wait for `RemoteAccess` and `WriteAccessAvailable`, set `Control.WriteAccess`, wait for `State.WriteAccess`
4. wait for `MotorOnState`
5. one start pulse of 200 ms (`StartProgram` or `StartAtMain`), wait for `CycleOn`
6. reset `Control.WriteAccess`, wait for `State.WriteAccess` = 0

`StartAtMain` is done when the program runs (`CycleOn`), not when the program pointer has moved (`PpMoved`) as in `TcoOmnicore_v_1_x_x`.

`StartMotors()` does not need write access. It pulses `MotorOn` only when the safety circuit is closed (`SafetyOk`).

`StartMotorsAndProgram()` resets the error and the emergency stop, takes write access, switches the motors on, sends the start pulse and releases write access. `MotorOnAndStart` is not used.

The stop tasks (`StopProgram`, `StopMovements`, `StopMovementsAndProgram`, `StopMotors`) do not need write access. When a stop task starts, it resets the start commands and a write access request left by an interrupted start. Every stop task resets its stop commands when it is done, aborted or restored.

The controller gives no feedback for a rejected command except an event log entry. Each waiting step therefore reports what it is waiting for; set `Config.ErrorTime` to let a task end with an error instead of waiting.

### A stop always wins

A start task (`StartAtMain`, `StartProgram`, `StartMotors`, `StartMotorsAndProgram`, `StartMotorsProgramAndMovements`) still running when a stop begins is aborted (not failed), and no start task starts while a stop task is busy, `StopMovementsWhen` holds its condition or the discard of a movement runs. `StartMovements` is the exception: it sets no start command, and a movement interrupted by a stop stays active in the robot, so the task stays busy and the movement completes once the motors and the program run again. A new `StartMovements` does not start during a stop.

### Stopping the movement on a condition - `StopMovementsWhen`

```csharp
_robot3.StopMovementsWhen(inCondition := NOT _doorClosed, inStopType := eTcoRoboticsStopType.Quick);
_robot3.StopMovementsWhenWithMessage(inCondition := _robot3.CheckZoneViolation(2), inStopType := eTcoRoboticsStopType.Soft,
                                     inMessage := '<#Robot in the zone of the press#>', inLevel := TcoCore.eMessageCategory.Warning);
```

`StopMovementsWhen` raises an info message; `StopMovementsWhenWithMessage` raises the message of the application with the given category (two methods, because TwinCAT does not allow leaving out the inputs of a method).

Call it in every cycle, unconditionally. While the condition is `TRUE` the component sends `QuickStop` or `SoftStop` without a task; with several calls in one cycle a quick stop wins over a soft one. Called before the component it acts in the same cycle, called behind it the next call of the component sends the stop. The stop is added to the frame and is not written into `Control`; `Status.QuickStopSent` and `Status.SoftStopSent` show what the last frame carried and `IsStopMovementsRequested()` tells that the stop is requested. While the condition holds, the start tasks are blocked as during a stop task. The end of the condition starts nothing: the application starts the program and the movement again. The method confirms nothing and has no timeout - read `Status.State.MoveInactive`, or use `StopMovements()` when the stop has to be confirmed. It is not a safety function.

### Zones

The robot reports the zones it is **not** in (`Status.State.ZoneFree[0..31]`, input bytes 44..47) and the PLC sends the permission to enter each zone (`Control.ZoneEntryAllowed[0..31]`, output bytes 44..47). A robot that does not communicate reads as being in every zone.

- `SetZoneEntryAllowed(inZone, inAllowed)` writes the permission; call it every cycle with the conditions of the zone. The value stays as written until the next call; `Restore` and `ResetAllOutputs` do not change it. Returns `FALSE` for a zone outside 0..31.
- `CheckZoneViolation(inZone)` returns `TRUE` and raises a warning while the robot is in a zone that is not allowed. The reaction is up to the application (for example `StopMovementsWhen`).

Both are process interlocks for the robot program, not safety functions.

The service view has a **Zones** button in the header of the component. It opens a separate window with the zone table: one row per zone with the lamps *Entry allowed* (what the PLC sends), *Free* (what the robot reports) and *Violation*. The window is display only and does not block the service view; a second click brings the open window to the front. The view computes the violation itself for every zone (not free and not allowed), so it is shown also when the application does not call `CheckZoneViolation`; while a zone is violated the button is red and lists the numbers of the violated zones. The two arrays are hidden from the generic status and control panels (`RenderIgnore`).

The discard movement and reset all outputs tasks are in the **Additional tasks** group of the service view. The button and the group belong to the view shared by all ABB components; they are collapsed for a component without zones or without these tasks (`TcoIrc5_v_1_x_x`, `TcoOmnicore_v_1_x_x`).

### Change of the master mode - `ResetProgramPointerOnModeChange`, `DiscardMovement`

```csharp
_robot3.ResetProgramPointerOnModeChange(_masterMode);   // every cycle, before the call of the component
_robot3(inoData := GVL.Robot3);
```

The method writes the mode into `Control.MasterMode`. When the mode changes while a movement is unfinished, the discard movement task starts: it aborts the movement task, stops the movement (quick stop) and the program, waits until no stop is active, and starts the program from main (error and emergency stop reset, write access, motors on, `StartAtMain` pulse repeated every second until `CycleOn`, release of write access). The robot therefore never finishes the movement of the previous mode. A movement is unfinished from the start of a movement task until a movement completes or the program is started from main (`IsMovementUnfinished()`); aborting, failing or restoring the movement task does not end it. The method returns the state of the task - wait while it is `Busy`. `DiscardMovement()` starts the same task whatever the mode. It is not a safety function.

### `ResetAllOutputs`

Clears every command in `Control` (system commands, tool signals, `MasterMode`, `Zone`, `InPosition`, movement parameters, coordinates) and sets `ActionNo` to 255, the idle value of the movement handshake. `ZoneEntryAllowed` is left untouched. The task does not start while a start, a movement, a stop or the discard of a movement is running.

### Example in the sandbox

`WpfContext` of the test PLC project shows the component in an application (`_robot3`, tab **SequenceTest RW8** of the sandbox).

The calls made in every cycle are in `Main`, before the call of the component:

```csharp
// the mode of the master sequence; a change with an unfinished movement discards the movement
_robot3.ResetProgramPointerOnModeChange(_rw8MasterMode);
// the permission to enter the zone, written with the conditions of the zone
_robot3.SetZoneEntryAllowed(inZone := 1, inAllowed := _rw8Zone1EntryAllowed);
// stop without a task for as long as the condition holds
_robot3.StopMovementsWhen(inCondition := NOT _rw8DoorClosed, inStopType := eTcoRoboticsStopType.Quick);
_robot3.StopMovementsWhenWithMessage(inCondition := _robot3.CheckZoneViolation(1),
                                     inStopType := eTcoRoboticsStopType.Soft,
                                     inMessage := 'Robot is in zone 1 and the zone is not allowed.',
                                     inLevel := TcoCore.eMessageCategory.Warning);

_robot3(inoData := GVL.Robot3);
```

`_rw8DoorClosed`, `_rw8Zone1EntryAllowed` and `_rw8MasterMode` stand for the signals of the application; they are set in the group *Application signals* of the tab. Because the calls run in every cycle, `Control.MasterMode` and the permission of zone 1 of `_robot3` always follow these signals, also on the tab **Robot RW8**.

The sequence `Sequence3`:

| Step | Description | Call |
|---|---|---|
| 0 | question before the start | - |
| 10 | restore | `Restore()` |
| 20 | stop movements and program | `StopMovementsAndProgram(eTcoRoboticsStopType.Soft)` |
| 30 | reset all outputs | `ResetAllOutputs()` |
| 40 | start motors and program | `StartMotorsAndProgram()` |
| 50, 60 | two movements (action 100 and 1) | `StartMovements(_param)` |
| 500 | question: start a movement and discard it? | - |
| 525 | slow movement (action 100, speed 20) with the question whether to discard it; when the movement finishes first, the sequence goes on to the step 600 | `StartMovements(_param)` |
| 550 | discard of the movement | `DiscardMovement()` |
| 600 | question: restore the component? | `Restore()` |

What to try while the sequence runs:

- Set *Door closed* to `FALSE` during a movement: the robot stops (quick stop) and the movement task stays busy. The movement completes once the door is closed and the motors and the program are started again.
- Set *Zone 1 entry allowed* to `FALSE` while the robot is in zone 1: `CheckZoneViolation(1)` raises the warning, the movement is stopped (soft stop) and the **Zones** button of the service view turns red. A robot that does not communicate reads as being in every zone.
- Change *Master mode* during a movement: the discard movement task starts, as in the step 550.

### Differences against `TcoOmnicore_v_1_x_x` (RobotWare 7)

| Direction | Byte.Bit | RobotWare 7 | RobotWare 8.2 |
|---|---|---|---|
| PLC -> robot | 0.1 | `LoadProg` (di_Load) | `WriteAccess` (di_WriteAccess) |
| robot -> PLC | 1.4 | `SystemInputBusy` | `WriteAccessAvailable` (do_WriteAccessAvailable) |
| robot -> PLC | 1.7 | `BatteryLow` | `WriteAccess` (do_WriteAccess) |
| robot -> PLC | 2.0 | `InArea_1` | `RemoteAccess` (do_RemoteAccess) |
| robot -> PLC | 2.1..2.3 | `InArea_2`..`InArea_4` | reserved, not decoded |
| robot -> PLC | 44..47 | `EventId` | `ZoneFree[0..31]` |
| robot -> PLC | 48..51 | - | `EventId` |
| PLC -> robot | 44..47 | - | `ZoneEntryAllowed[0..31]` |

`LoadProg`, `SystemInputBusy`, `BatteryLow` and `InArea_1`..`InArea_4` do not exist in the RobotWare 8.2 structures; the zones are reported in `ZoneFree`.

> **Breaking change of the process image:** earlier builds of `TcoAbbRW_v_8_2_x` read `EventId` from bytes 44..47 and decoded `ResetState`, `InArea_1` and `InArea_2` in byte 2. `EventId` is now read from bytes 48..51 and the three signals are removed. The signal mapping in the robot controller must match this layout.

### Process image - PLC -> robot (`Out.Outputs`, `TcoAbbRW_Control_v_8_2_x`)

| Byte | Bit 0 | Bit 1 | Bit 2 | Bit 3 | Bit 4 | Bit 5 | Bit 6 | Bit 7 |
|---|---|---|---|---|---|---|---|---|
| 0 | Interupt | WriteAccess | LoadAndStartProg | MotorOff | MotorOn | MotorOnAndStart | ResetEmgStop | ResetError |
| 1 | StartProgram | StartAtMain | StopProgram | QuickStop | SoftStop | StopCycle | StopInstruction | LimitSpeed |
| 2 | Tool_1_Retract | Tool_1_Extend | Tool_2_Retract | Tool_2_Extend | Tool_3_Retract | Tool_3_Extend | Tool_4_Retract | Tool_4_Extend |

| Byte(s) | Member | Encoding |
|---|---|---|
| 3 | MasterMode | BYTE |
| 5 | Zone | BYTE |
| 6 | InPosition | BYTE |
| 7 | ActionNo | BYTE |
| 8 | GlobalSpeed | BYTE |
| 9 | ToolNo | BYTE |
| 10 | WorkobjectNo | BYTE |
| 11 | PointNo | BYTE |
| 12..15 | UserSpecSpeed1 | DINT, little endian |
| 16..19 | UserSpecSpeed2 | DINT, little endian |
| 20..31 | Coordinates X, Y, Z | DINT, little endian, (value + 10000.0) * 10000.0 |
| 32..43 | Coordinates Rx, Ry, Rz | DINT, little endian, (value + 360.0) * 10000.0 |
| 44..47 | ZoneEntryAllowed[0..31] | one bit per zone, zone = bit number, byte 44 first |

### Process image - robot -> PLC (`In.Inputs`, `TcoAbbRW_State_v_8_2_x`)

| Byte | Bit 0 | Bit 1 | Bit 2 | Bit 3 | Bit 4 | Bit 5 | Bit 6 | Bit 7 |
|---|---|---|---|---|---|---|---|---|
| 0 | AutoOn | CycleOn | EmgStop | Error | MoveActive | MoveInactive | MotorOff | MotorOn |
| 1 | MotorOffState | MotorOnState | ProgExecError | SafetyOk | WriteAccessAvailable | PpMoved | MotionSupervision | WriteAccess |
| 2 | RemoteAccess | reserved | reserved | reserved | InPosition_1 | InPosition_2 | InPosition_3 | InPosition_4 |
| 3 | Tool_1_Retract | Tool_1_Extend | Tool_2_Retract | Tool_2_Extend | Tool_3_Retract | Tool_3_Extend | Tool_4_Retract | Tool_4_Extend |
| 4 | AutoStop_1 | AutoStop_2 | EmergencyStop_1 | EmergencyStop_2 | GeneralStop_1 | GeneralStop_2 | Enable_1 | Enable_2 |

| Byte(s) | Member | Encoding |
|---|---|---|
| 5 | Zone | BYTE |
| 6 | InPosition | BYTE |
| 7 | ActionNo | BYTE |
| 8 | GlobalSpeed | BYTE |
| 9 | ToolNo | BYTE |
| 10 | WorkobjectNo | BYTE |
| 11 | PointNo | BYTE |
| 12..15 | UserSpecSpeed1 | DINT, little endian |
| 16..19 | UserSpecSpeed2 | DINT, little endian |
| 20..31 | Coordinates X, Y, Z | DINT, little endian, value / 10000.0 - 10000.0 |
| 32..43 | Coordinates Rx, Ry, Rz | DINT, little endian, value / 10000.0 - 360.0 |
| 44..47 | ZoneFree[0..31] | one bit per zone, zone = bit number, byte 44 first, 1 = the robot is not in the zone |
| 48..51 | EventId | UDINT, little endian |
