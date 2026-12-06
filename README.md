# Airroll: hauling game (working title)

An incremental game where you drive a car with Rocket League style handling, dig up ores and
liquids, haul them to a processor without spilling them, earn money and buy bigger equipment.

So far: the car (driving, jump, double jump, flips, boost, aerial control with air roll),
a hover mode, and the starter spoon that digs permanent holes in the test map, all with
full controller support. Cargo, the processor and the shop come next.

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
| Dig with the spoon (hold) | Y (Triangle) | F |
| Hover on / off | Right stick click (R3) | H |
| Flip | Jump again in the air with the stick tilted | Jump again with W/A/S/D held |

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
| `Assets/Scripts/Dig/DigTerrain.cs` | Diggable ground: height grid in 8 m chunks; only chunks that change rebuild |
| `Assets/Scripts/Dig/SpoonTool.cs` | The spoon: springy arm, digging, pull-back, rumble, camera shake (`SpoonStats` for upgrades) |
| `Assets/Scripts/Dig/DirtParticles.cs` | Dirt clods that pop up and shrink away (one particle system) |
| `Assets/Scripts/Car/HoverVisuals.cs` | Hover thruster glow |
| `Assets/Scripts/Feel/CameraShake.cs` | Shared camera shake |
| `Assets/Shaders/DigTerrain.shader` | Ground shader: soil darkens the deeper you dig |
| `Assets/Scripts/World/` | Test map builder and debug HUD |
| `Assets/Editor/ProjectSetup.cs` | IL2CPP, timestep and scene setup |
| `Assets/Tests/EditMode/` | Unit tests for the aerial model and input (Window > General > Test Runner) |

Units are metres (1 m = 100 Rocket League units). The car is an original placeholder hauler
built from primitives; no Rocket League models or assets are used.

## Digging, hover and performance

- **Digging.** The middle 128 x 128 m of the test map can be dug, down to 4 m. Hold Dig to
  drop the spoon; it carves a bowl wherever it goes under the surface, faster when moving.
  Holes stay for the whole session and the car drives in and out of them.
- **Hover.** Toggle on to float about 1.1 m above the ground, level and smooth, leaning into
  throttle and banking into turns. It uses hover fuel, which refills on the wheels. Jump to
  drop out of hover with a hop.
- **Performance.** The dig area is 512 x 512 cells split into 256 chunks of 32 x 32. A dig
  touches a handful of cells, and only the one to four chunks around them rebuild their
  mesh and collider. Dirt is a single particle system (one draw call, no per-clod objects),
  capped at 1500 clods and 6 per physics tick.

## Not done yet

- Wall and ceiling driving, boost pads, supersonic
- Controller remapping screen
- Cargo and spilling, processor, money and the upgrade shop
- Sound

See `THIRD_PARTY_NOTICES.md` for credits.
