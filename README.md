# logistics-pathfinder

A multi-modal trade routing engine for freight forwarders and customs brokers.
Given a network of ports, customs posts, and inland hubs, it computes optimal
shipment paths across sea, rail, road, air, and inland legs while accounting
for transit times, per-leg cost, daily capacity, and customs clearance
overhead at border crossings.

## Domain model

A shipment network is a directed graph:

- **Nodes** represent physical handling points: sea ports, dry ports, border
  posts, and inland hubs. Each node carries an ISO country code and a
  geographic coordinate so that a real-earth heuristic is available to the
  search.
- **Edges** represent transport legs. Every leg is tagged with a mode
  (`Sea`, `Rail`, `Road`, `Air`, `Inland`), a transit time in hours, a
  cost in abstract USD units, and a daily capacity expressed in TEU or
  tonnes depending on mode.
- Crossing a border attaches a clearance overhead (declared on the
  destination node); the solver folds this overhead into the effective
  arrival time so that route comparison stays honest.

## Algorithms

Three pathfinding strategies are exposed, each living in its own module:

1. **Dijkstra** — deterministic shortest-path on a non-negative weight
   graph, backed by a `System.Collections.Generic.PriorityQueue`. Used as
   the baseline when no good heuristic is available or when the cost
   function is not obviously metric.
2. **A\*** — same frontier model as Dijkstra but with an admissible
   heuristic derived from great-circle (haversine) distance converted to
   a lower-bound travel time at a configurable reference speed. The cost
   function is pluggable, so the same search can minimise time, money, or
   a blended score.
3. **Yen's k-shortest-paths** — built on top of Dijkstra to produce k
   ranked loopless alternatives. This is what a freight planner actually
   wants: not just the one best route, but three or five reasonable ones
   so that capacity, political risk, and carrier availability can be
   considered side-by-side.

Each returned `Path` carries the ordered sequence of edges, the total
transit hours (including customs), the total cost, and a count of
customs crossings along the way.

## Why F#

F# is a natural fit for graph-search code of this kind. Discriminated
unions model `Mode` and `NodeKind` precisely and make illegal states
unrepresentable. Records give immutable domain objects without
boilerplate. Pattern matching keeps the search kernels short and
readable. The standard library's `PriorityQueue` is directly usable from
F#, so Dijkstra and A\* are small and unsurprising. Immutability also
means that Yen's algorithm — which repeatedly removes edges and re-runs
Dijkstra on temporary sub-graphs — can be written without fear of
aliasing bugs.

## Project layout

```
LogisticsPathfinder.sln
src/
  LogisticsPathfinder.Core/    class library, the algorithms
  LogisticsPathfinder.Cli/     console demo on a sample corridor
tests/
  LogisticsPathfinder.Tests/   xUnit test suite
```

## Build

Requires the .NET 8 SDK.

```
dotnet restore
dotnet build
dotnet test
```

## CLI usage

```
dotnet run --project src/LogisticsPathfinder.Cli -- \
    --from BAK --to HAM --k 3
```

`--from` and `--to` are node ids in the sample network. `--k` controls
how many alternative routes to rank. If arguments are omitted the
program runs a default Baku to Hamburg request and prints the top three
routes.

Each printed route shows the mode sequence, total transit hours, total
cost, and the number of customs crossings, so that a planner can scan
the trade-offs quickly.

## Sample network

The bundled network sketches a Middle Corridor / TITR scenario with
alternatives via the Caspian (Alat, Aktau), the Black Sea (Poti), and
northern rail routings. It is intentionally small — roughly twenty nodes
— so that the test suite can assert known-answer behaviour without
becoming brittle.

## Extending

Adding a new corridor is a matter of appending entries to
`SampleNetwork.fs` or constructing a `Network` at runtime via
`Network.addNode` and `Network.addEdge`. The algorithms do not know
anything about the sample data and will work on any network that
validates.
