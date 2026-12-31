# Physics: the model, checked against measurements

29 December 2026, with a second round on 31 December (own section below). "Sim" is the first version, written from general knowledge; "new" is the version after this comparison with published measurements, and it is what the game uses. The five changes in the first table and the small mistakes at the end have been adopted; all 162 checks of `tests/fly` pass with them.

## The model in short
- One rigid body, 1 ms steps. Four propellers at (+-80, +-80, 22) mm, each with its own shaft speed, own airflow (body speed, turn rate, wind) and own downwash.
- Propeller: `thrust = Lift*w*(w*Pitch - inflow)`, limited by stall. Torque = thrust times inflow (downwash counted 1.37 times) plus blade friction `Friction*w^2`.
- Downwash: momentum theory climbing and in forward flight, Leishman's fitted curve while sinking. Noise on the thrust in the vortex ring region. Ground effect lowers the downwash.
- Motor: back-EMF, one resistance for winding and speed controller, constant no-load current, braking allowed. Battery: open-circuit curve, fast and slow resistance.
- Body: quadratic drag with three areas, linear drag of the blades in side wind, gyroscopic torque, motor reaction, impulse contacts.

## What was changed, most noticeable first
| # | Deviation | Change | Effect measured |
|---|---|---|---|
| 1 | Shaking in the own wash starts too early and is about twice too strong; the mean thrust does not drop | `dirty = Smooth(-0.3, -1.2, x)*(1 - Smooth(-1.3, -2.0, x))*...`; `0.26*dirty` -> `0.16*dirty`; `want *= 1 + 0.15*dirty` before `down[i] +=` | table "Sinking". Test "sinking at 7 m/s" 27.5 -> 14.1 % |
| 2 | Propeller pulls too hard at speed, gives 20 % too much thrust and takes 34-52 % too much power at the same rpm | `Lift 1.40e-4, Pitch 0.0173, Friction 5.0e-9, Waste 1.37, Rm 0.11, Idle 1.15`; in Fc.Mix `0.0138` -> `0.0128` | table "Propeller". Top speed 162 -> 150 km/h, thrust to weight 10.9 -> 9.7, full throttle standing 156 -> 138 A |
| 3 | Downwash follows in 35 ms; theory says about 2 ms. Every throttle step gets 18 % extra thrust that fades | `dt/0.035` -> `dt/Math.Max(0.003, 0.212*PropR/Math.Max(1, Math.Abs(vi)))`; with it D gain `0.75` -> `0.95` | motor reaction 25 -> 28 ms alone, 30 with no. 2; roll 600 deg/s overshoot 2 -> 6 %, all changes with new D 5 % |
| 4 | Hover current low | `load = 0.8` -> `1.5` (speed controllers' own use) | with no. 2: 5.7 -> 6.7 A, hover time 11.7 -> 9.9 min |
| 5 | Angle on its back pushes with twice the hover thrust, downwards | factor `Math.Clamp(1 + 3*upright, 0.1, 1)/Math.Max(0.5, upright)` | height lost from upside down 12.0 -> 9.5 m, from 90 degrees unchanged (1.7 m) |

No. 2 without no. 1 leaves "sinking at 7 m/s" as it is; the changes are independent of each other.

### Sinking (one propeller at fixed rpm, V/vh = sinking speed over hover downwash, vh = 7.3 m/s)
| V/vh | 0.24 | 0.46 | 0.75 | 1.0-1.1 | 1.3-1.4 | 1.55 | 1.8 |
|---|---|---|---|---|---|---|---|
| shake measured, sigma in % of thrust [1] | 2.5 | 5 | 6-8 | 10-13 | 11-19 | 5-9 | 4 |
| sim | 0 | 2 | 19 | 26 | 26 | 26 | 26 |
| new | 0 | 1 | 8 | 14-15 | 15-16 | 13 | 9 |

- Measured values are read by eye from the graphs in [1] (10 inch, two blades, pitch/diameter 0.5 to 1.0; ours is 0.84) and converted by me. No measurement of a 5 inch three-blade was found.
- Mean thrust at the worst point: measured -16 % (low pitch) to about -3 % (high pitch); sim +5 to +8 %; new -4 to -6 %.
- A second source calls the region "10 % fluctuation or more" and saw a small quadrotor enter at about 0.4 vh [2].
- Answered on 31 December, see below. Then: with the measured shake the flight controller holds the drone very still (7 deg/s rms instead of 13). A real one has filter and speed controller delay, ours has none. 4 ms of gyro delay raises it only to 7.2-7.6. If it feels too tame, that is a matter of taste, not of measured thrust.

### Propeller and motor on the bench
| | measured | sim | new |
|---|---|---|---|
| thrust at 18761 / 24649 / 31106 rpm, T5143S [3] | 547 / 944 / 1508 g | 655 / 1131 / 1801 | 575 / 993 / 1581 |
| electrical power there [3] | 139 / 344 / 746 W | 211 / 485 / 1002 | 177 / 402 / 823 |
| 100 % throttle at 22.5 V [3] | 1508 g, 33 A, 31100 rpm | 1860 g, 47 A, 31600 | 1655 g, 39 A, 31800 |
| thrust at 11946 / 20431 / 28491 rpm, HQ 5x4.3x3 (5.0 inch) [4] | 209 / 621 / 1198 g | 266 / 777 / 1511 | 233 / 682 / 1326 |
| electrical power there [4] | 69 / 199 / 466 W | 56 / 273 / 761 | 49 / 228 / 627 |
| zero thrust at advance ratio J = V/(nD) | 0.69-0.79 [5] | 1.05 | 0.86 |
| torque/thrust | 0.0157 m (5148) [6]; 0.013 (UIUC 5x4x3) [5] | 0.0137 | 0.0128 |

- The 5146 of the same maker gives 1637 g at full throttle [3], so today's thrust fits a stronger propeller than the 5.1x4.3 the comment names. The advance ratio is wrong for all of them.
- `new` still takes 10-28 % more power than [3] and 15-45 % more than [4] in the middle and at the top. The two benches disagree with each other; I stayed on the cautious side.
- At low rpm [4] shows much more power than the model (34 W at 6200 rpm, model 10 W). Part of it is the bench's own electronics; how much is not known.
- [5] was measured at 6000-9500 rpm, a quarter to a third of flight speed. More speed usually raises J a little, therefore 0.86 and not 0.80.

## Numbers that are right as they are
| Number | Measured, source | Sim |
|---|---|---|
| hover throttle | about 19 % at 698 g, 1960 KV [7] | 19 % (new 21 %) |
| hover current | 11 min with 1400 mAh at 697 g, maker's figure [8] = 6.5-7.6 A; 8 min "easy" at 662 g [9] = about 8 A | 5.7 A (new 6.7) |
| top speed | about 165 [7], 153 (GPS) [10], "about 150" [11] km/h | 162 (new 150) |
| inertia | 2.5, 2.1, 4.3 g m2 at 0.75 kg [6] | 2.7, 3.1, 4.8 |
| motor time constant | 33 ms [12], 39 ms [13] (heavier 4S sets) | 25 ms (new 30) |
| drag in level flight | 0.26-0.28 kg/s at 0.75 kg [6]; 0.24-0.54 1/s at 0.61 kg, 6 inch [14] | 0.17 kg/s at 5 m/s, 0.22 at 15 m/s; 0.25-0.33 1/s |
| extra thrust flying sideways, 5 / 10 / 15 m/s | +3 / 14 / 31 % (from kh = 0.01 kg/m) [6] | +2 / 14 / 22 % |
| ground effect, propeller at 0.66 / 1 / 2 / 3 radii | one rotor 1.24 / 1.06 / 1.015 / 1.00 [15]; formula for four 1.29 / 1.19 / 1.10 / 1.06, small quadrotor up to 1.20 [16] | 1.16 / 1.14 / 1.08 / 1.05 |
| battery resistance per cell | 1.5-5 mOhm fresh, one user 8 [17] (blogs, no test method) | 4.2 fast + 2.2 slow |
| turn rates | Betaflight default 670 deg/s, freestyle 600-1000 [18] | 600, yaw 360 |

- Drag: the sources give more than the sim, but both drones carry a computer on a wide frame. A blog says 70-100 km/h at 40-45 degrees, the sim does 76 at 45, which would mean less drag. I don't know who is right and would leave `Side` and `CdA` alone.
- Battery under full load: 3.32 V per cell full, 3.06 half, 2.96 at 20 %, all after 2 s (new 3.42 / 3.14 / 3.04). Plausible; no measured log found.

## 31 December 2026: closer to a real drone
Version 1.1 held itself perfectly still and hardly noticed its own wash. "1.1" and "now" are measured with the same manoeuvres.

| Part | What it does | Where the numbers come from |
|---|---|---|
| Flight controller like Betaflight 4.5 | gyro noise 5 deg/s, two gyro filters (250 to 500 Hz, 500 Hz), two D filters (75 to 150 Hz, 150 Hz), less D at much throttle (TPA), stronger P and I when the throttle jumps (anti-gravity), throttle boost at 15 Hz, mixer in duty instead of thrust | structure and corner frequencies from the source code [20]; the size of the noise, the P/I/D gains and the size of anti-gravity and boost are mine, tuned so that the steering stays as it was |
| Shaking in the own wash | eddies of 7 ms instead of 18 ms, and bursts while the ring of air round a propeller forms or falls apart | flight logs show 20 to 60 Hz [21]; **the size is an estimate**, no published deg/s value was found |
| Own wake | the air pushed down stays for up to 2.5 s, drifts with the wind, spreads and slows down like a free jet; the drone meets it again when it flies back through it | shape of the jet [22]; spreading rate and share of eddies (28 %) are estimates |
| Propeller behind a propeller | up to 9.5 % less thrust in level air at 12 m/s | at most about 11 % measured [23] |
| Wind | small gusts are a pattern that drifts along, so each propeller meets its own piece; behind houses and trees the wind is weaker and more restless | lengths of 1.2 to 31 m with the usual 1/3 power; strength and length of the shelter are estimates |
| Close to the ground | the downwash comes back unevenly, 6 % noise on the thrust | estimate |

| Measured in the game | 1.1 | now |
|---|---|---|
| fall without throttle after 1 / 2 / 3 s (free fall 4.9 / 19.6 / 44 m) | 4.3 / 16.1 / 32.9 m | 4.2 / 15.7 / 31.8 m |
| full throttle for half a second, then none: highest point | 28.1 m | 26.3 m |
| catching a fall of 9.7 m/s with much throttle: turning in the own wash, rms / most | 14 / 25 deg/s | 24 / 58 deg/s |
| the same with little throttle | 12 / 40 deg/s | 17 / 44 deg/s |
| hovering in calm air, rms | 0.00 deg/s | 0.6 deg/s |
| 90 % of a full roll without throttle / hovering / at much throttle | 68 / 53 / 46 ms | 68 / 52 / 36 ms |

- Races, lessons and games: all automatic pilots pass, race times differ by at most 0.5 s, so medals and recorded opponents stayed.
- In a turn back, a hard brake and a split S flown by the test the drone does not touch its old wake; it meets it when it sinks. So the wake matters less than the shaking.
- Found on the way: falling flat for more than two seconds, the yaw control wound up to its limit against a drift of 3 deg/s and braked the fall. Now it leaves a slow drift alone there. What a real controller does in that state I could not find.
- Whether it *feels* like a real drone can only be judged by somebody who flies one.

### Other motors, another weight
`Build` in `sim/Drone.cs`. Power is another winding (KV) with the same propeller, chosen so that full throttle gives exactly that share of the thrust; stronger motors also have thicker wire and may draw more current. The turning inertia grows with the weight. The controller knows the drone it flies, as if somebody had tuned it.

| Power, weight | thrust to weight | throttle for hovering | top speed |
|---|---|---|---|
| 100 %, 680 g (standard) | 9.7 | 22 % | 150 km/h |
| 40 %, 680 g | 3.9 | 44 % | 100 km/h |
| 150 %, 680 g | 14.6 | 17 % | 169 km/h |
| 100 %, 1200 g | 5.5 | 32 % | 148 km/h |

### Turtle mode
After a crash upside down two motors may turn backwards, like "flip over after crash" in Betaflight. A propeller running backwards has its blades the wrong way round: it gives a little more than half of its thrust at the same throttle (`Drone.Wrong`), so the motors run at 52 to 75 % duty while the drone tips over the opposite arms. A motor has to stop before it can turn the other way, as a real speed controller does it. The motors stop as soon as the drone falls over by itself. Nothing turns the body directly: whether it gets round depends on the thrust, on the ground under the arms and on the space around it. The size of the loss is an estimate, I found no measurement for a 5 inch propeller. Sources: [Oscar Liang](https://oscarliang.com/setup-turtle-mode-flip-over-after-crash), [ArduPilot](https://ardupilot.org/copter/docs/turtle-mode.html), [uavmodel](https://blog.uavmodel.com/turtle-mode-setup-how-to-flip-over-after-crash-in-betaflight/).

## Equations checked
- Signs: left pair faster rolls right, rear pair faster pitches the nose down, spin +1 motors faster turn the body clockwise. Twist right turns right.
- Gyroscopic term: 58.1 rad/s2, by hand 58.1.
- Energy: battery = electronics + wires + iron + shaft, hover 157 = 20 + 11 + 21 + 105 W. Ideal power of that thrust is 56 W, figure of merit 0.53 (UIUC 0.49-0.53). Over 60 s of random flying the air never gives energy back, apart from single steps of up to 23 W while sinking: the shake is put on the thrust and not on the torque. Harmless.
- Time step: 1 against 0.25 ms, 1.5 s of hard manoeuvres: 2-5 cm and 0.2 m/s apart. 1 ms is enough, also with the quick downwash of no. 3.
- Limits: motors off falls at 23.9 m/s; idle and level 22.6 m/s; upside down at idle 22.9 m/s; no runaway when windmilling, because the motor brakes.
- Angle comes back from every one of 240 random attitudes. It needs 0.46 s from upside down.

## Small mistakes, corrected
- A broken propeller lost thrust but not torque.
- Propeller strike: the push on the drone did not match the spin the rotor loses; now it is `Jr*0.035*w/PropR` at the hub.
- Motors switched off braked at once; now they turn freely, like with many real speed controllers.
- Rear right turns anticlockwise ("props out"). Betaflight's default is the other way; both are flown, so it stays.

## Simplified or not modelled
Propellers don't disturb the frame; no bending or tilting of the blade disc, so no pitching-up in fast flight beyond the blade drag 22 mm above the centre; no ceiling effect; no Reynolds number effect; wind doesn't blow round corners or up walls; battery temperature and age; motor heat; vibration of the frame; radio delay; air at sea level and 15 degrees.

## Not found
A measured hover current or battery log for this class; step response times of tuned 5 inch drones; inertia of the rotating parts (7.5e-6 kg m2 is a fair guess: my estimate is 6e-6); a measured downwash delay for small propellers. For the last one there is only theory (apparent mass 8/3 rho R^3 gives 0.212 R/vi = 1.8 ms) and a wind tunnel study in which a 32 cm rotor in fast gusts answered without noticeable delay [19].

## Sources
[1] [Shetty, Selig 2011](https://m-selig.web.engr.illinois.edu/pubs/ShettySelig-2011-AIAA-2011-1254-LRN-VSR-Props.pdf) · [2] [descent of quadcopters](https://ar5iv.arxiv.org/html/1909.09069) · [3] [T-Motor V2207.5 table](https://www.ligpower.com/product/v2207_5-v2-fpv-motor.html) · [4] [Miniquad Test Bench, F60 Pro II](https://www.miniquadtestbench.com/assets/components/motordata/motorinfo.php?uid=242), "1750 KV", measured 1840 · [5] [UIUC propeller data, volume 2](https://m-selig.ae.illinois.edu/props/volume-2/propDB-volume-2.html): DA4052 5x3.75x3, 5x4x3, GWS 5x4.3, NR640 · [6] [Sun et al., table II](https://arxiv.org/pdf/2109.01365) · [7] [GEPRC Vapor D5 review](https://oscarliang.com/geprc-vapor-d5-o4/) · [8] [iFlight Afterburner](https://shop.iflight.com/Afterburner-5-O3-6S-HD-Pro2139?tag=O3), seen only as a search excerpt, page gone · [9] [IntoFPV thread](https://intofpv.com/archive/index.php/thread-19195.html), search excerpt · [10] [patshead.com](https://blog.patshead.com/2018/12/updating-my-2018-fpv-freestyle-quadcopters-for-2019.html), search excerpt · [11] [Unmanned Tech](https://www.unmannedtechshop.co.uk/blogs/knowledge-base/fpv-drone-top-speed-how-fast-real-world-by-build-class), estimate · [12] [NeuroBEM](https://arxiv.org/pdf/2106.08015) · [13] [Agilicious](https://arxiv.org/pdf/2307.06100) · [14] [Faessler et al.](https://ar5iv.labs.arxiv.org/html/1712.02402) · [15] [Sanchez-Cuevas et al.](https://zenodo.org/record/2621464/files/2017-ROBOT-AerodynamicEffectsModelling.pdf) · [16] [Carter et al.](https://par.nsf.gov/servlets/purl/10267925) · [17] [uavmodel.com](https://blog.uavmodel.com/fpv-lipo-battery-c-rating-explained-internal-resistance-voltage-sag-and-real-world-performance/) and other shops, search excerpts · [18] [Oscar Liang on rates](https://oscarliang.com/rates/), default from search excerpts · [19] [Gardner et al.](https://elib.dlr.de/214248/1/ELIB-Eintrag-2025-GardnerA-214248-PaperPublished.pdf) · [20] [Betaflight 4.5 source code](https://github.com/betaflight/betaflight/tree/4.5-maintenance/src/main/flight) · [21] [Oscar Liang: filters and PID from the black box](https://oscarliang.com/pid-filter-tuning-blackbox/), [prop wash](https://oscarliang.com/propwash/) · [22] [Bauersfeld et al. 2024, the downwash of a quadrotor as a turbulent jet](https://arxiv.org/html/2403.13321v3), [2025](https://arxiv.org/pdf/2507.09463) · [23] [rotors behind each other in forward flight](https://www.jstage.jst.go.jp/article/tjsass/61/1/61_T-17-1/_article)
