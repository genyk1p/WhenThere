# When There

Point at any orbit line on the map and see when the ship or the planet will be there. Click it, and put the camera of the map at that very place, as if a planet were there.

## What you see

Open the map (or the tracking station) and put the mouse on a line. A label beside it says who flies there, in how much time, and the date. Nothing to press.

- **Your ship:** the path as it is, and the path after the planned maneuver. Where the two part, the label says which is which: «if you do the maneuver», «if you do not».
- **Planets and moons.**
- **Other ships, asteroids and debris** — every one whose line is on the map now.
- **Several lines under the mouse** — up to four, your ship first, then the nearest to the mouse. Point where two lines cross, and you see who comes first: «the ship in 120 days, the
  planet in 135».

**A target is chosen?** On the path of your ship the label has one more line: how far the target will be at that very moment, or, on the piece of the path around the target itself, the height above it. The game's own
«closest approach» may speak of one of the next turns; this line speaks of the nearest pass.

A small point shows the place the time is told for. On the path of your ship the game often draws its own, and then the label tells the time of that one: a click there opens the game's
menu with the same time.

The label does not lie on the words the game shows at its icons (an approach, a node, the apoapsis): it moves to a free place beside the mouse.

The label is not there while the mouse is over a window, a button or an icon, while the menu of the map is open, while you turn the camera or pull a maneuver by its handles, on pause, and
when the interface is hidden (F2). Some mods hold the map locked after a click in their window: click on the empty map. The label takes no clicks: the maneuver, the target and the double click
work as before.

## Focus on a point of an orbit

In flight, click an orbit line on the map. The game's menu has one more line at the bottom: **Focus on this point**. The camera goes there and stands as it does at a planet: turn it, zoom. A
small ring marks the place.

- **The place does not move.** Change the maneuver, and the line moves while the camera stays: tune a path far away from the ship and from all planets. The place keeps to the body its piece of the
  path goes around: a point of a path past the Mun goes with the Mun.
- **Any line:** your path as it is and as planned, planets, moons, other ships. Where the game opens no menu of its own (long arcs seen aslant, a path you have no mission control for), the mod opens one
  with this line alone.
- **To leave it:** a double click on a planet, the key ` under Esc (back to the ship: the game's own «reset the camera»), Tab, «Focus» of anything else. The place is then forgotten; there is one at a time, and it is not saved.
- While the camera is there, the path of your ship is drawn finer than usual, so that it passes through the ring when you come near.

## Orbits near by

The game draws the orbit of a planet or of another ship as 180 straight lines, two degrees each. Near by they pass aside from the orbit itself, at a far planet by more than ten thousand kilometres: the line misses the planet, and
a click on it opens nothing. While the camera is so near that it can be seen, the mod draws the line exactly, with as many points as before. Far away nothing changes. Each such line costs less than 0.1 ms a frame.

## Setting

Difficulty settings, page «Time on orbits»: **Always** (as installed), **While I hold Alt** (the game's «Modifier key», if you have changed it), **Never**.

## What it does not know

- A ship that is neither yours nor your target is told by its present orbit: a planet it will meet on the way is not counted. The game does not count it for such ships either. Set it
  as the target, and the label follows the pieces of its path.
- What you have not discovered or are not tracking has no line, and no label.
- An orbit seen exactly from its edge is one line on the picture; the label means the half nearer to you.
- There is no focus on a point in the tracking station: no maneuvers are planned there.

## Install

- **CKAN:** search for "When There" (once it is indexed).
- **By hand:** download the zip from [Releases](https://github.com/genyk1p/WhenThere/releases) and copy `GameData/WhenThere` into the game's `GameData` folder.

KSP 1.12, nothing else is needed. Safe to add to and to remove from a save.

## Similar mods

- **ABookCase Orbital Reference System** (ABCORS) — a label under the mouse for your ship and for the one chosen target; not in the tracking station.
- **Orbital Forecast** — where the planets will be on a date you choose. The two go well together.
- **Precise Maneuver**, **Better Maneuvering** and others put the camera at the maneuver or at an encounter, not at a place you choose.

## Build

`dotnet build src -c Release` (the game's path: `KSPDIR`); tests without the game: `dotnet test tests/WhenThere.Tests`.

With `-p:DefineConstants=SELFCHECK` the DLL (in `src/bin/SelfCheck`, not in `GameData`) also holds `SelfCheck`: it puts the mouse, in thought, on places of the lines whose time the game itself tells, and compares.

## AI disclosure

This mod was written in collaboration with Claude Code (Anthropic), model Claude Opus 5.6. The code and documentation were generated by the AI; the author defined the idea and
requirements, reviewed the design and tested it in game.

## License

MIT, see `LICENSE`. Author: Geny.
