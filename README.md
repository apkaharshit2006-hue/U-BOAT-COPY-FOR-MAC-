# SUBSIM U-Boat Prototype

Unity 6000.7.1f1, URP, Input System. All physics lives in `Assets/SubSim/Core` (pure C#, no MonoBehaviour), created from `../object mechanics.md`.

## Run
1. Open the project in Unity.
2. Open `Assets/Scenes/SampleScene.unity` (any scene works).
3. Press Play. `SubSimGame` bootstraps itself with `RuntimeInitializeOnLoadMethod`: ocean, player U-boat, target cargo ship (560 m ahead, 16 compartments), torpedo manager, chase camera and HUD.

## Controls
- W / S: throttle up / down
- A / D: rudder
- Up / Down: bow and stern planes (dive / surface)
- V: vent MBTs (dive)
- B: blow MBTs (surface)
- SPACE: flank speed
- SHIFT: crash dive
- Q: diesel on/off (snorkel at periscope depth)
- F: fire tube 1 with a computed gyro solution to the target ship
- T: toggle torpedo type (G7e_T3 / G7a_T1)
- B/C/D/E in the HUD: target telemetry lines; see bottom bar for the full list
- 1 / 2 / 3: sea state, X: periscope depth, C: camera cycle, R: reset

## Tests
Run from a terminal:
```
unity test "/Volumes/MAC SSD/U BOAT /UBoat" --mode EditMode --output "/Volumes/MAC SSD/U BOAT /UBoat/Logs/test-results.xml" --timeout 600
```
39 tests in `Assets/SubSim/Tests/EditMode` cover Sub-Domains 1-6 (`object mechanics.md`): wave/buoyancy, U-boat hydrodynamics, internal systems, instruments/TDC, torpedoes/impacts, ship damage/fracture/acoustics.

## Layout
- `Assets/SubSim/Core`: `WaveSampler`, `Buoyancy`, `SubmarineHydrodynamics`, `InternalSystemsSolver`, `Instruments`, `TorpedoSimulationSolver`, `ShipDamageSolver`, `AcousticsAndCombatSolver`, `MathUtil`
- `Assets/SubSim/Runtime`: `SubSimGame` (bootstrap), `OceanController`, `SubmarineController`, `ShipController`, `TorpedoManager`, `CameraRig`, `HudController`, `Tweak`
- `Screenshots/`: play-mode captures
- `Logs/test-results.xml`: last test run report
