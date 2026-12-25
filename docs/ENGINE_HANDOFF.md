# Engine handoff

For the next agent or developer who works on `Assets/com/ethnicthv/chemlab/engine`. State of 2026-12-25, engine commit `6ccf8dd`.
The code wins if it says something else than this page.

## Decisions of the project owner

- Reaction speeds are fully realistic, from published measurements, even if a reaction takes a day. The player makes the clock faster instead (`TickClock.Speed`: 1, 60 or 3600). Do not shorten slow reactions.
- A value without a checked source is labelled as an estimate in its comment. Never call it measured or published.
- No rewinding of experiments.
- Substances may be added freely. The gameplay side finds room for them in the storeroom, so do not remove any to make `LabRoomTests` pass.
- New kinds of reactions go through the generic system, not into the core of `Mixture`.
- The engine judges and calculates. Rooms, how gas spreads, harm and effects belong to the game (`client`).

## How it works

- `Mixture` is one liquid with its gases and solids. Contents are in moles per liter; the volume is kept by the caller. `_states` is the gas part of a molecule (0 to 1), solids are in `_solidMolecules`.
- The class is split into `engine/mixture/Mixture.*.cs`, one topic for each file.
- A normal tick is 0.05 s. `TickClock.GetSteps` tells how many steps of how many seconds to do when the clock runs faster.
- `ChemicalTickerHandler` ticks many vessels in parallel. Buffers that are shared by mixtures must be `[ThreadStatic]`, and a tick must not touch Unity objects.
- A mixture at equilibrium is not calculated again. After changing its content from outside, call `DisturbEquilibrium()`.

What the game does with a vessel each tick (`BottleBehaviour`; the shortest example is `engine/Editor/Tests/Bottle.cs`):

1. Set `Stirring` (0 to 1) and `Pressure` (atmospheres).
2. `Tick(out shouldUpdate, seconds)`.
3. If something changed, `ReleaseGas(ref volume, out gasVolume)`.

### Where to add things

| What | Where |
|---|---|
| Substance | `molecule/Molecules.cs`; salts in `SaltCatalog.cs`, solubilities in `MeasuredSolubilities.cs`, energies in `FormationEnergies.cs` |
| Reaction in water that can go both ways | an `IWaterReactionSource` in `reaction/generic`, registered in `WaterReactions.cs`. The order matters |
| Organic reaction of a functional group | `reaction/generic`, registered in `OrganicReactions.cs` or `AromaticReactions.cs`. Implement `IContentReaction`, or every mixture is checked on the main thread |
| Reaction of hot solids | `solid/HeatReactions.cs`, `solid/OxideReductions.cs` |
| Acid that fumes or holds its water | a table in `mixture/AcidFumes.cs` |
| How a liquid mixes with water when it boils | `molecule/Attraction.cs` |

## What was done last

The commits after `6a14889`, oldest first by topic:

- Charcoal, hydrogen and carbon monoxide on hot oxides, silver and copper complexes, Fehling solution, nitrogen oxides, nitrite.
- Sour metal ions (Fe3+, Al3+, Cr3+), diazonium salts, azo dyes, Sandmeyer reaction, brown ring.
- Stirring, pressure, measured latent heats.
- Vapor below the boiling point, data for toxic and burnable gases, spatter, a drop that is not mixed yet.
- Boiling of mixtures: azeotropes, salt water, steam distillation, condensates with dissolved gases, dew point.
- Boiling of strong acids and lye.

| Boiling | Engine | Measured |
|---|---|---|
| Hydrochloric acid, azeotrope | 20.4 %, 111.6 °C | 20.2 %, 108.6 to 110 °C |
| Nitric acid, azeotrope | 66.4 %, 123.2 °C | 68 %, 120.5 °C |
| Hydrobromic acid, azeotrope (fitted, not predicted) | 47.2 %, 124.8 °C | 47.5 to 47.6 %, 124.3 to 126 °C |
| Sulfuric acid, where it ends | 98.7 %, 335 °C | 98 to 98.3 %, 337 to 338 °C |
| 50 % sodium hydroxide | about 147 °C | about 143 °C |

The acid and lye tables are from [Perry's Chemical Engineers' Handbook, chapter 2](https://terpconnect.umd.edu/~nsw/chbe301/chap02.pdf). Other sources stand in the comments next to the values.

## For the gameplay side

Ready in the engine, but not used by `client` as of `6ccf8dd`:

- `UnmixedPart`: a drop that reacts where it falls before it mixes.
- `ElectricCell`: batteries, electrolysis, plating and corrosion.
- `GasDanger` with `Mixture.GetVapor()`: how toxic or burnable the air is.
- `Spatter.FindSteam`: how much steam a dangerous pour makes.

`Mixture.GetDewPoint(pressure)` is used by the thermometer of the still since `7fd0a8e`. What the game plans to do with the others is in `docs/handoff-gameplay.md`.

Changed behavior that quests may notice:

- Lye no longer dries at 177 °C, it has to be much hotter.
- Gas made in hot water carries steam, so its volume is larger until it is cooled.
- The brown ring appears after about 15 s, and the liquid above it gets a bit brown.
- `SetTemperature` boils away only what cannot stay at that temperature.

## Known limits

- **Salts hold water back only by their number of particles, at most by a quarter.** Very concentrated CaCl2 and the like boil too early. This is the suggested next step.
- Organic liquids among each other are ideal, so they have no azeotropes without water. The water in an organic layer is known only for ethyl acetate.
- No superheating, and no fractionating column: one distillation is one step.
- Gas that finds no fresh condensate is lost. The vapor pressure of water at 25 °C is about 18 % too high.
- An `Underlayer` has only two liquids and one boundary, and cannot exist together with an `UnmixedPart`.
- `Pressure` is one value for all gases together, not one for each.
- Estimated: potassium hydroxide and other strong bases count as NaOH; the first width of the boundary in `Underlayer` (1.5 mm, chosen so that the brown ring is visible); hydrobromic acid below 32 %; the pressure of pure nitric acid at 100 °C; many speeds of organic and redox reactions (see their comments).
- Iron(III) chloride does not make its brown colloid when boiled, and diazonium salts do not react with cyanide or fluoride.

## Tests

Unity 6000.4.6f1, edit mode, assemblies `Chemlab.Engine.Tests` and `Chemlab.Client.Tests`:

```
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform EditMode -assemblyNames Chemlab.Engine.Tests -testResults <file.xml> -logFile <file.log>
```

- At `6ccf8dd` all 1167 engine tests and 683 client tests passed. The latest boiling work was not tried by hand in the running game.
- One project can only be open in one Unity at a time. Use a separate worktree or copy if the editor is open.
- `TickBenchmark` prints lines with `BENCH` and takes about a minute. Compare before and after changes to code that runs each tick.
- `Bottle` in the tests keeps its temperature only during `Wait`. Mixing strong acids with water heats them and may boil water off; make the acid from its ions if the exact content matters.

Traps that cost time:

- Something with 0 moles must not count as a boiling liquid, or boiling never ends.
- Steam has to go back into the liquid with its own composition, or the azeotrope moves.

## Conventions

- XML summaries in plain English, `//Note:` for surprising code, tests named `Thing_Condition_Result`.
- Commit messages: `commit: {(type) - description ; (type) - description}`.
- One branch for each piece of work, all tests before merging into `master`.
- Several agents work at once. Check `git log master` first, and leave uncommitted files of others alone.
