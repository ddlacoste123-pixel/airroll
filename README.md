# Airroll: hauling game (working title)

An incremental game where you drive a car with Rocket League style handling, dig up ores and
liquids, haul them to a processor without spilling them, earn money and buy bigger equipment.

This first step is the car: driving, jumping, boost, and aerial control with air roll, on a
flat test map, with full controller support. Digging, cargo, the processor and the shop
come next.

## Engine

Unity 6 (6000.0 LTS), C#, with desktop builds set to **IL2CPP**. IL2CPP compiles the game's
code to native machine code, which is far harder to decompile than a Mono build or a script
engine. For extra protection add a C# obfuscator before release; nothing is fully rip-proof.

## Getting started

1. Install Unity Hub and Unity **6000.0 LTS** (any 6000.0.x patch is fine; Hub will offer to
   switch if yours differs). Add the **Windows Build Support (IL2CPP)** module.
2. Open this folder in Unity Hub (Add > Add project from disk).
3. When Unity asks whether to enable the new Input System backends, choose **Yes**. Unity
   restarts.
4. The project creates and opens `Assets/Scenes/TestMap.unity` on first load. Press **Play**.

If anything was skipped, run **Airroll > Run Project Setup** from the menu bar. It sets IL2CPP,
a 120 Hz fixed timestep, and creates the test map scene.

## Controls

| Action | Gamepad (Xbox / PlayStation) | Keyboard |
|---|---|---|
| Throttle / reverse | RT / LT (R2 / L2) | W / S |
| Steer, pitch, yaw | Left stick | A / D, W / S |
| Jump (tap again to double jump) | A (Cross) | Space |
| Boost | B (Circle) | Shift |
| Free air roll, powerslide | X (Square) | Ctrl |
| Air roll left / right | LB / RB (L1 / R1) | Q / E |
| Reset car | View (Create) | R |

Stick deadzone defaults to 0.15 per stick (radial), sensitivity 1.0. Settings and remapped
buttons are saved in `PlayerPrefs` (`ControllerSettings`). A remapping screen is still to do.

## Layout

| Path | What |
|---|---|
| `Assets/Scripts/Car/AerialModel.cs` | Air control: torque, damping, 5.5 rad/s cap, 120 Hz (RocketSim port) |
| `Assets/Scripts/Car/CarTuning.cs` | Handling numbers (RocketSim constants in metres). Upgrades will change these. |
| `Assets/Scripts/Car/CarController.cs` | Raycast suspension, driving, jump and double jump, boost, air control |
| `Assets/Scripts/Input/` | Gamepad and keyboard input, deadzones, sensitivity, air roll, presets, bindings |
| `Assets/Scripts/Camera/ChaseCamera.cs` | Car camera (game-style distance, height, 110 FOV) |
| `Assets/Scripts/World/` | Test map builder and debug HUD |
| `Assets/Editor/ProjectSetup.cs` | IL2CPP, timestep and scene setup |
| `Assets/Tests/EditMode/` | Unit tests for the aerial model and input (Window > General > Test Runner) |

Units are metres (1 m = 100 Rocket League units). The car is an original placeholder hauler
built from primitives; no Rocket League models or assets are used.

## Not done yet

- Flips / dodges (second jump with the stick tilted)
- Wall and ceiling driving, boost pads, supersonic
- Controller remapping screen
- Digging, cargo and spilling, processor, money and the upgrade shop

See `THIRD_PARTY_NOTICES.md` for credits.
