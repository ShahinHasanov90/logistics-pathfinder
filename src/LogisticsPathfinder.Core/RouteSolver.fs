namespace LogisticsPathfinder.Core

open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network

module RouteSolver =

    let private costFnFor (net: Network) (objective: Objective) : Edge -> float =
        match objective with
        | MinimizeTime -> Dijkstra.effectiveTransit net
        | MinimizeCost -> fun e -> e.CostUsd
        | Blended(tw, cw) ->
            let timeFn = Dijkstra.effectiveTransit net
            fun e -> tw * timeFn e + cw * e.CostUsd

    /// Top-level entry point. Given a network and a `RouteRequest`,
    /// returns up to `K` ranked alternatives (best first). Each returned
    /// `Path` has accurate TotalTransitHours (including customs),
    /// TotalCost in USD, and CustomsCrossings count regardless of which
    /// objective was used to rank.
    let solve (net: Network) (request: RouteRequest) : Path list =
        let k = max 1 request.K
        let costFn = costFnFor net request.Objective
        Yen.kShortestPaths net costFn request.Origin request.Destination k

    /// Single-best route by the requested objective.
    let solveBest (net: Network) (request: RouteRequest) : Path option =
        let costFn = costFnFor net request.Objective
        Dijkstra.search net costFn request.Origin request.Destination

    /// Best route by effective time using the A* haversine heuristic.
    /// Falls back to the Dijkstra result when the heuristic is not
    /// admissible for the chosen objective (e.g. MinimizeCost).
    let solveAStar
            (net: Network)
            (request: RouteRequest)
            : Path option =
        match request.Objective with
        | MinimizeTime ->
            AStar.shortestByTime net request.Origin request.Destination
        | _ ->
            // Heuristic only lower-bounds time; for other objectives fall
            // back to Dijkstra with the right cost function.
            let costFn = costFnFor net request.Objective
            Dijkstra.search net costFn request.Origin request.Destination
