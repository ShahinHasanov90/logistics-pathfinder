namespace LogisticsPathfinder.Core

open System.Collections.Generic
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network

module AStar =

    /// Admissible heuristic based on great-circle distance between the
    /// candidate node and the destination, converted to hours using a
    /// generous reference speed so that the bound never overestimates.
    let haversineHeuristic
            (net: Network)
            (referenceSpeedKmh: float)
            (destination: NodeId)
            : NodeId -> float =
        match Map.tryFind destination net.Nodes with
        | None -> fun _ -> 0.0
        | Some dest ->
            fun nodeId ->
                match Map.tryFind nodeId net.Nodes with
                | None -> 0.0
                | Some n ->
                    let km =
                        Geo.haversineKm n.Latitude n.Longitude dest.Latitude dest.Longitude
                    Geo.timeHoursLowerBound km referenceSpeedKmh

    let private isBorderCrossing (net: Network) (edge: Edge) : bool =
        match Map.tryFind edge.From net.Nodes, Map.tryFind edge.To net.Nodes with
        | Some a, Some b -> a.CountryCode <> b.CountryCode
        | _ -> false

    let private reconstructPath
            (net: Network)
            (prev: Dictionary<NodeId, Edge>)
            (origin: NodeId)
            (destination: NodeId)
            : Path option =
        if origin = destination then
            Some emptyPath
        elif not (prev.ContainsKey destination) then
            None
        else
            let edges = ResizeArray<Edge>()
            let mutable cursor = destination
            let mutable ok = true
            while ok && cursor <> origin do
                match prev.TryGetValue cursor with
                | true, edge ->
                    edges.Add edge
                    cursor <- edge.From
                | false, _ -> ok <- false
            if not ok then None
            else
                edges.Reverse()
                let edgeList = List.ofSeq edges
                let totalTime =
                    edgeList |> List.sumBy (Dijkstra.effectiveTransit net)
                let totalCost =
                    edgeList |> List.sumBy (fun e -> e.CostUsd)
                let crossings =
                    edgeList |> List.filter (isBorderCrossing net) |> List.length
                Some
                    { Edges = edgeList
                      TotalTransitHours = totalTime
                      TotalCost = totalCost
                      CustomsCrossings = crossings }

    /// A* search with a pluggable cost function and a heuristic that
    /// returns an admissible lower bound of the remaining cost to the
    /// destination. When `heuristic` is the constant-zero function, A*
    /// reduces to Dijkstra.
    let search
            (net: Network)
            (costFn: Edge -> float)
            (heuristic: NodeId -> float)
            (origin: NodeId)
            (destination: NodeId)
            : Path option =

        if not (Map.containsKey origin net.Nodes) then
            invalidArg "origin" (sprintf "origin %s not in network" origin)
        if not (Map.containsKey destination net.Nodes) then
            invalidArg "destination" (sprintf "destination %s not in network" destination)

        for edge in allEdges net do
            if costFn edge < 0.0 then
                invalidOp
                    (sprintf "negative edge cost on %s->%s rejected" edge.From edge.To)

        let gScore = Dictionary<NodeId, float>()
        let prev = Dictionary<NodeId, Edge>()
        let closed = HashSet<NodeId>()
        let frontier = PriorityQueue<NodeId, struct(float * NodeId)>()

        gScore.[origin] <- 0.0
        let f0 = heuristic origin
        frontier.Enqueue(origin, struct(f0, origin))

        let mutable found = false
        while not found && frontier.Count > 0 do
            let current = frontier.Dequeue()
            if not (closed.Contains current) then
                closed.Add current |> ignore
                if current = destination then
                    found <- true
                else
                    let g = gScore.[current]
                    for edge in outgoing current net do
                        if not (closed.Contains edge.To) then
                            let w = costFn edge
                            let tentative = g + w
                            let better =
                                match gScore.TryGetValue edge.To with
                                | true, v -> tentative < v
                                | false, _ -> true
                            if better then
                                gScore.[edge.To] <- tentative
                                prev.[edge.To] <- edge
                                let f = tentative + heuristic edge.To
                                frontier.Enqueue(edge.To, struct(f, edge.To))

        reconstructPath net prev origin destination

    /// Convenience wrapper: minimise effective transit time using the
    /// haversine heuristic at 900 km/h (roughly jet airliner), which is
    /// a safe lower-bound reference for any surface mode.
    let shortestByTime
            (net: Network)
            (origin: NodeId)
            (destination: NodeId)
            : Path option =
        let h = haversineHeuristic net 900.0 destination
        search net (Dijkstra.effectiveTransit net) h origin destination
