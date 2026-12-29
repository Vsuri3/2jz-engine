# 2JZ-GTE engine

A twin-turbo Toyota 2JZ-GTE straight six, modelled part by part in SOLIDWORKS 2026 as a tribute to the Supra.

**[Build it, run it and pull it apart in your browser](https://vanshsuri.tech/2jz.html)**

![Running, cut open. Orange is the cylinder that is pushing](images/motion.gif)

60 different parts, 441 pieces.

## How it works

Each cylinder pulls in air and fuel, squeezes it, burns it, and pushes out what is left. That takes four trips of the piston, which is two turns of the crankshaft. The six cylinders take turns in the order 1-5-3-6-2-4, so one of them is always pushing.

A toothed belt turns two camshafts at half the crankshaft's speed. Their egg-shaped lobes push 24 valves open at the right moments. Exhaust gas on its way out spins the two turbos, which push extra air back in.

## The numbers

| | This model | Source |
|---|---|---|
| Bore | 86 mm | Toyota manual |
| Stroke | 86 mm | published 2JZ-GTE size |
| Displacement | 2,997 cc | calculated; matches the published figure |
| Main journals, crank pins, piston pins | 62, 52 and 22 mm | Toyota manual |
| Rod length, piston height above the pin | 142 mm, 34 mm | MAHLE piston data sheet |
| Block height | 219 mm | half the stroke + rod + piston height |
| Compression ratio | 8.5:1 | published; the piston dish is sized to hit it |
| Chamber in the head | 46 cc | MAHLE piston data sheet |
| Valve heads | 33.6 and 29 mm | published |
| Valve stems, lengths, lifters, springs, shims, lobe heights, cam journals | as listed | Toyota manual |
| Lift, intake and exhaust | 8.25 and 8.40 mm | published |
| Valve timing | opens 3° before top, shuts 50° after bottom; opens 52° before bottom, shuts 4° after top | published |
| Angle between the valves | 45° | published |
| Head bolts, cam caps, flywheel bolts, pan bolts | 14, 14, 8, 16 | Toyota manual |
| Cylinder spacing, belt tooth counts, castings, manifolds, turbos | see `source/Parts.cs` | my own |

"Toyota manual" is the 1997 Supra repair manual, RM502U, 2JZ-GTE pages. "Published" means it is listed by several engine reference sites but I did not see Toyota's own page for it.

## Build log

Each part was made and saved on its own first. Pictures of all 60 are in [`images/parts`](images/parts).

### 1. Small assemblies

| Piston | Rings and pin | Rod | Bearing shells | Cap and bolts |
|---|---|---|---|---|
| ![](images/assembly/piston_1.png) | ![](images/assembly/piston_2.png) | ![](images/assembly/rod_1.png) | ![](images/assembly/rod_2.png) | ![](images/assembly/rod_3.png) |

| Valve | Retainer and keepers | Lifter and shim |
|---|---|---|
| ![](images/assembly/valve_1.png) | ![](images/assembly/valve_2.png) | ![](images/assembly/valve_3.png) |

### 2. The engine, bottom to top

| | | |
|---|---|---|
| ![](images/assembly/step_01.png) One piston and rod, six needed | ![](images/assembly/step_02.png) Cylinder block | ![](images/assembly/step_03.png) Main bearings, from below |
| ![](images/assembly/step_04.png) Crankshaft | ![](images/assembly/step_05.png) Main caps | ![](images/assembly/step_06.png) Pistons go in |
| ![](images/assembly/step_07.png) Covers, oil pans, flywheel | ![](images/assembly/step_08.png) Head gasket | ![](images/assembly/step_09.png) Cylinder head with 24 valves |
| ![](images/assembly/step_10.png) Camshafts | ![](images/assembly/step_11.png) Timing belt | ![](images/assembly/step_12.png) Spark plugs and coils |
| ![](images/assembly/step_13.png) Cam covers | ![](images/engine_turbo_side.png) Manifolds and turbos | ![](images/engine_intake_side.png) The other side |

![Pulled apart](images/pulled_apart.png)

### Problems found along the way

- **Piston hitting its own oil ring.** A web inside the piston poked 1.16 mm³ into the ring groove at four corners. The clash check caught it before anything was assembled.
- **Pulley teeth too long.** The corners of the teeth stuck out 0.06 mm too far and dug into the belt.
- **Head bolts touching lifters.** The bolts at the two ends of the head overlapped a valve lifter, so they moved out by 2 mm.
- **Cam lobes slightly fat.** The curve through the lobe overshot by about 0.03 mm where the valve starts to open. More points on the curve fixed it.
- **Valves on the wrong side of the cam.** SOLIDWORKS has a special cam mate, but it put half the valves on the far side of their lobes. Plain tangent mates track all 24 correctly.
- **Gear mates that did nothing.** The 2:1 gear mate between crank and cams reported no error but never turned the cams. The fix is geometry: a line from a fixed point on a circle to a point moving round it turns at exactly half the speed. Two small hidden pegs use that rule and the cams stay parallel to them. Two, because each one has a blind spot once per turn.

## Checks

- **Nothing collides.** No clashes with all 441 pieces in place, and none at 48 crank angles, every 15 degrees through a full two-turn cycle. Results are in [`cad/motion_and_clash_sweep.csv`](cad/motion_and_clash_sweep.csv). One exception is left out on purpose: the springs are drawn at their closed length and can't squash, so a spring overlapping its own opening valve isn't counted.
- **The check works.** Slipping the timing belt by three teeth on purpose made valves hit pistons.
- **The assembly really moves.** Turning only the crankshaft in the saved assembly carries everything else with it. Over a full cycle the worst error was 0.009 mm and 0.000 degrees against the maths, with no clashes at 8 positions.
- **The compression is right.** SOLIDWORKS measured the space in cylinder 1 from the solid parts: 66.96 cc at the top, 566.52 cc at the bottom, so 8.46:1 against a target of 8.5:1.
- **The timing matches Toyota's.** The repair manual lists which valves are slack with cylinder 1 at the top. The modelled cams leave exactly the same 12 slack, and the other 12 one turn later.
- **It balances.** The first- and second-order shaking forces of the six pistons cancel to zero, and the crankshaft assembly's centre of mass is 0.004 mm off its axis.
- **The web page agrees.** The page does its own maths, and it matches the CAD program at 234 test positions.

## Files

- `cad/`: the parts, seven small assemblies and `00_2JZ_Engine.SLDASM`. Keep them in one folder and open the engine. Drag the flywheel to turn it. `Timing_Helper.SLDPRT` is the hidden peg, not an engine part.
- `source/`: the C# that calculates the geometry and builds everything through the SOLIDWORKS API. `Geometry.cs` has the maths.
- `images/`: pictures of every part and every step.
- `web/`: the browser version.

## Limits

This is a design study, not a copy of Toyota's drawings, which aren't public. The castings, manifolds, turbos, belt teeth, bolt lengths and cylinder spacing are my own. It has no oil or water pumps, oil passages, injectors, sensors, throttle or wiring, and the turbos aren't linked to work in sequence like the real ones. The gap between cam and valve is zero, where a real one is about 0.2 mm. My crankshaft is probably heavier than a real one, because every counterweight is full size. Threads aren't modelled, and nothing has been stress-tested.

Not connected to Toyota. Supra and 2JZ are used here only to say what inspired it.
