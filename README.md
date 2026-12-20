# Sushi Airport Manager

A 2D airport management sim for PC, built with Godot 4.8 and C#.

You start with a budget and grow your airport and its reputation. Time passes continuously, like Cities: Skylines, with pause, 1x, 2x and 4x. There are no daily targets: you win by running a bigger, better-known airport.

## Status

Early prototype. What works today:

- A live airport simulation: flights from a recurring timetable, a runway with wake separation, gates, turnarounds, knock-on delays and diversions.
- A timetable editor you can use while the game runs or is paused.
- A budget with running costs, fees, loans and bankruptcy, and a reputation that scales your fees.
- Build sites for new gates and taxiways in the simulation. The build mode on the map is still being written.

Progress is tracked in the GitHub issues and milestones.

## Run it

You need Godot 4.8 with .NET support and the .NET SDK version pinned in `global.json`.

1. Open `src/SushiAirportManager.Game/project.godot` in Godot.
2. Press Play.

## Test it

```
dotnet test SushiAirportManager.sln -c Release
dotnet format SushiAirportManager.sln --verify-no-changes
```

## Layout

- `src/SushiAirportManager.Core`: the simulation. A plain C# library with no Godot references.
- `src/SushiAirportManager.Game`: the Godot project. Its nodes only draw state and read it from Core.
- `tests/SushiAirportManager.Core.Tests`: xUnit tests for Core.

## Contributing

Issues and pull requests are welcome. Please read `CLAUDE.md` first: it describes the conventions (tests first, conventional commits, no code comments, a deterministic and saveable simulation) and the pull request workflow.

Every fee, cost and weight in the game is a tuning guess unless the issue that introduced it cites a source.

## License

MIT. See `LICENSE`.
