# Sushi Airport Manager

2D airport management sim for PC and Steam. The player starts with a budget and grows the airport and its reputation. Time passes continuously, like Cities: Skylines, with pause, 1x, 2x and 4x. Godot 4.8 with C#, net10.0, C# 14. Do not use C# 15 features.

## Design

- The whole game is growing the airport and its reputation. There is no per-day target, goal or pass/fail verdict, and a day is only the unit the simulation produces income and reputation in. Do not propose daily goals.
- The simulation only sees dated flights: one specific arrival and departure on one specific day. A recurring daily timetable is just the first generator of them, so weekly patterns, seasons, one-off flights and airline-driven slots can be added without touching the simulation.
- A `Timetable` of daily `TimetableSlot`s produces dated flights through `TimetableGenerator.Generate(timetable, cursor, horizon)`, and the `GeneratorCursor` records the next day to generate. A flight's id is `day * 1000 + slot` (`FlightNumbering`), so slots are numbered 1 to 999 and a flight's random luck never depends on which other slots exist.
- The player's edits are commands applied at tick boundaries, allowed while paused, and they only affect the future.
- Money and reputation accrue as events happen (a ledger), not at the end of a day.
- Cash lives in one `Treasury` (`Finance/`) owned by `AirportSimulation`, which is built from `FinanceRules` (`NewCeo`, `DecliningAirportHeir`, `FunctioningAirportHeir` differ only in starting funds). Callers read `Cash()` and `Transactions` and change money only by commands such as `TakeLoan`, never through the treasury. Money is integer cents, every change is a signed `Transaction`, and the balance is the starting funds plus the log.
- Landings and takeoffs book fees and a movement cost from the ledger, a game hour boundary books the running cost of the airfield's capacity, and midnight settles loans and counts negative days (`FinanceRules.GraceDays` in a row means bankrupt, and time stops). Hours and midnights are detected by crossing them in `Step`, so they need no saved state. A command is re-checked when it is applied and logged with `Rejected` if it stopped being valid.
- Reputation lives in one `ReputationBook` (`Reputation/`) owned by `AirportSimulation` and built from `FinanceRules.Reputation`, so the three backgrounds differ in starting reputation as well as funds. It is an integer in hundredths of a point (0 to 10,000) and every move is a `ReputationChange` with a reason. Each flight milestone (arrived or departed on time or late, diverted) records one, it falls faster than it recovers, and it never drops below `Floor`. Landing and passenger fees go through `ReputationBook.Adjust` (a cut at low reputation, a bonus at high, none at 50), costs do not. Every weight is a tuning guess.
- The airfield grows through a master plan of `BuildSite`s (`Airfields/`): each is a gate or a taxiway spur on a reserved node with a fixed connection and taxi time, so growth only adds dead ends and no existing route changes. `Airfield.With(site, gateSize)` extends the airfield through the same layout checks and never changes the original. `BuildChecker` decides a build (site, then reputation from `FinanceRules.Unlocks`, then cash, which never goes below zero), `BuildMenu` shows the player that same decision, and the `BuildFacility` command runs it on submit and again on apply. Applying it books a `Construction` transaction, grows the engine (`DaySimulation.GrowTo`, and a flight holding for a gate takes a new gate that fits at once), moves the timetable with `Timetable.WithAirfield` and rebuilds the live view. A `ReplaceTimetable` made for the old airfield is refused with `AirfieldMismatch`. Upkeep rises by itself because running costs read the airfield. Prices and unlock thresholds are tuning guesses.
- The live world is `AirportSimulation` (`Live/`). `Advance(realSeconds)` applies queued commands, then runs whole 1-game-second ticks from a capped `TickAccumulator` (1x is 1 game minute per real second, at most 240 ticks per frame), pulling flights from the timetable a day ahead and discarding finished ones. `Submit(command)` validates and queues an `AirportCommand`. `Ledger` is the append-only money and reputation hook, and `View()` is what the map draws.
- The game runs on `AirportSimulation`. `Main` advances it every frame and the screen is `TimeControls`, `QueuePanel`, `StatsPanel` (rolling 24 game hours from the ledger), `ReputationPanel` (score, fee change and the last 24 hours by reason), `ProblemFeedPanel` (click a problem to ring the aircraft on the map) and `TimetableEditor` (rows are `SlotDraft`s, checked by `TimetableDraftChecker`, sent with Apply as one `ReplaceTimetable`). A Build button swaps the timetable editor for `SitePanel` (`construction/`) and draws the unbuilt sites on the map, and a click on either selects a site. Both read one `BuildMenu` per frame, and `TimetableEditor.Follow` moves the editor's rows onto a grown airfield without losing unsaved edits. A new site needs a node position in `PrototypeLayout`. The one-day code is gone. `DayReplay` survives only in the tests, as the oracle that `LiveViewTests` compare the live view against. Check `gh issue list --milestone "0 - Prototype"` for what is next.

## Layout

- `src/SushiAirportManager.Core`: the simulation. No Godot references, ever.
- `src/SushiAirportManager.Game`: the Godot project. Nodes only render and read state from Core.
- `tests/SushiAirportManager.Core.Tests`: xUnit, references Core only.
- `data/`: reserved for content files, unused so far.

Namespaces follow folders. Plural folder and namespace names when a type shares the singular name (`Airfields` holds `Airfield`).

## Commands

- Test: `dotnet test SushiAirportManager.sln -c Release`
- Format check (CI runs this): `dotnet format SushiAirportManager.sln --verify-no-changes`
- Godot headless build: `godot-mono --headless --path src/SushiAirportManager.Game --build-solutions --quit`
- The SDK is pinned in `global.json` (10.0.405). Builds must stay on .NET 10.

## Code style

- No code comments. Express intent with names, small methods, typed IDs, records, and tests.
- Declarative where it costs nothing: expression-bodied members, switch expressions, LINQ in cold paths.
- In per-tick code use explicit loops over arrays and avoid allocations. Hide them behind well-named methods.
- File-scoped namespaces, Allman braces, 4 spaces, LF endings.
- Private fields `_camelCase`, constants PascalCase, interfaces start with `I`.
- IDs are `readonly record struct` types, never raw ints. Durations use `SimulationTime`.
- Validation returns every issue as a typed record via `Result<TValue, TError>`, not exceptions.
- Exhaustive `switch` over record hierarchies. CS8509 is an error.
- Warnings are errors in Core and tests. Meziantou analyzers are on. Fix the code, and only change `.editorconfig` for rules that are genuinely wrong for this project.
- Determinism: all randomness goes through `SeededRandom`, all time through `SimulationTime`, and real frame time only ever enters through `TickAccumulator`.
- New simulation code must be saveable: scheduled work is an event record (type, owner id, due time, sequence number), never a lambda; each flight has its own keyed random stream; time and money are integers; never enumerate a `Dictionary` in simulation logic; ties are ordered by (time, priority, sequence). Events are sealed records deriving from `SimulationEvent`, scheduled on `EventScheduler`, which returns an `EventId` for `Cancel`. A new event type is handled in one dispatcher switch (`DaySimulation.Dispatch`, `RunwaySimulation.Handle`), and a test fails if an event holds anything but plain data.

## Godot rules

- Godot types are `partial` and the class name matches the file name.
- Use the generated `SignalName.*` and `MethodName.*` constants. Unsubscribe handlers in `_ExitTree`.
- Commit every `.uid` file, including `.cs.uid`.
- Agents are plain data in Core. Do not create one node per simulated agent.
- Do not add third-party packages to Core without asking.
- Build UI in C# code, not hand-written `.tscn`. A scene stays a single root node, because a build cannot check a hand-written scene.
- Whatever decides what the UI shows lives in Core with tests (draft checking, issue and problem text). Game code only wires controls to it.
- A node that builds child controls subscribes in `_Ready` and unsubscribes in `_ExitTree`. Initialise it with an `Initialize` method before `AddChild`, never with constructor arguments.
- Game folders are snake_case and their namespaces must not match a Core type or namespace (`map`, `playback`, `editing`, not `Replay` or `Schedule`).
- To see the game without a person watching, render frames with `godot-mono --path src/SushiAirportManager.Game --write-movie <scratchpad>/x.png --fixed-fps 10 --quit-after N` and read the PNGs. Drive buttons with a throwaway node that calls `Input.ParseInputEvent`, and delete it before committing.

## Workflow

- Work is tracked in GitHub issues and milestones (`gh issue list`). Check them rather than assuming state.
- For a non-trivial issue: plan first, write failing tests, implement, run format and tests, commit, open a pull request, run `/code-review`, and confirm CI is green. Then wait for the user's go-ahead before merging. Merging closes the issue through `Closes #N`.
- Never push to `main` directly. GitHub cannot enforce this on a free private repo, so it is a rule for us to keep.
- One branch per issue, named `<type>/<short-description>` such as `feat/flight-schedule` or `chore/pull-request-workflow`.
- Open the PR with `Closes #N` in the body and the template filled in. Run `/code-review` on it before merging.
- Write `Closes #N` only in the PR that finishes the issue. A PR that is only part of it says `Part of #N`, and its text never uses the words close, closes, fix or resolve next to an issue number, because GitHub would close the issue on merge.
- Squash merge. Merge only when the user says to, and only after CI is green.
- Before asking to merge, outline the PR in chat so the user does not need to open GitHub: title, linked issue, commits, files by area with line counts, what it adds, review findings and how each was handled, CI status, and the squash commit message.
- Commit messages follow Conventional Commits: `type(scope): subject`, with types such as `feat`, `fix`, `test`, `refactor`, `chore`, `docs`, `ci`. The scope names the area, for example `core`, `game`, `airfield`, `ci`, `workflow`, and new scopes are fine. The subject is imperative and starts lowercase, but identifiers and acronyms keep their case.
- A commit body is optional, at most 3 lines, and says why, not what. Keep it concise. The squash merge commit follows the same rules, and its subject ends with the PR number, such as `feat(flights): add wake separation table (#123)`. GitHub's default squash body joins every commit message, so always set the subject and body explicitly with `gh pr merge --squash --subject ... --body-file ...`.
- Commit in groups of related files. Push branches freely, and ask before merging.
- Keep shell commands simple so they do not trigger extra permission prompts. Never pass multi-line text inside quotes: write PR bodies and commit bodies to a temporary file outside the repo (the session scratchpad) and use `--body-file` or `git commit -F`. Never pipe code into an interpreter (`python3 - <<EOF`, `bash -c`, `node -e`): it cannot be inspected, so it prompts. Edit files with the editor tool instead, and run scripts from files.

## Background

Research reports live outside the repo in `/Users/sushi/dev/reports/`: `Airport manager game research.md`, `Godot C# conventions and tooling.md` and `Live airport sim design research.md` (continuous-time architecture, saves, the growth and reputation loop, and real airport economics). Open evidence gaps are tracked as `spike` issues. Every fee, cost and weight in the code is a tuning guess unless the issue that introduced it cites a source.
