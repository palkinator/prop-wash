# The city

A town of today with old houses in the middle: late summer, early morning light at the same low sun as in the meadow. Plan from above: `docs/city-plan.png` (metres, x to the right = forward from the pad, y up; red: openings to fly through; the darker, the higher). All solid things are in `sim/City.cs`, read it for the numbers.

- Streets run along x and y (`City.SX`, `City.SY`): road 10 m wide, pavements 3 m on each side 0.15 m higher, then the houses' plots begin 8 m from the middle. The ground is flat otherwise. Canal along y = -110: water 16 m wide, 4 m deep below the streets, promenades of 6.5 m on both sides. Railway viaduct along y = 120.
- The pad is at (0, 0) on the town square, looking along +x. The line y = 0 is free from x = -190 to 190: four arches, the square, the market hall (doors 9 x 6 m), the canyon between the glass towers.
- Landmarks: market hall (42..98, -15..15), glass towers 78 m and 62 m with a skybridge at 40 m (126..150), car park with four decks (-108..-62, 52..108), shell of a new building with a lift shaft (50..82, 58..80), tower crane at (92, 94) with a steel frame hanging at (67.6, 85.7, 12), church with an open belfry at (-10, -137, 27.8), chimney (134, -141), scaffold in front of the brick house (46..94, -66..-64.5), narrow alley y = -72, footbridge at x = -10, billboards on two roofs, park with a pavilion (-42..22, 48..112).
- `City.Gaps`: 36 named openings, checked to be free for 3 m on both sides. **Nobody may put anything into them, nor on the line y = 0 below 6 m, nor over the canal.**
- `Blocks`: one entry per house or wing, square to the streets. Decoration up to 0.2 m off the wall needs no collision; whatever sticks out further must be solid as well.
- `Movers`: things that drive (`Vehicles.Make`), solid, can be landed on (`drone.On`).
