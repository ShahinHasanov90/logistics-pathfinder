namespace LogisticsPathfinder.Core

open System.Collections.Generic
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network

module Dijkstra =

    /// Effective time for traversing an edge, folding in customs overhead
    /// at the destination when crossing a border.
    let effectiveTransit (net: Network) (edge: Edge) : float =
        match Map.tryFind edge.From net.Nodes, Map.tryFind edge.To net.Nodes with
        | Some fromNode, Some toNode when fromNode.CountryCode <> toNode.CountryCode ->
            edge.TransitHours + toNode.CustomsClearanceHours
        | _ -> edge.TransitHours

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
                | false, _ ->
                    ok <- false
            if not ok then None
            else
                edges.Reverse()
                let edgeList = List.ofSeq edges
                let totalTime =
                    edgeList |> List.sumBy (effectiveTransit net)
                let totalCost =
                    edgeList |> List.sumBy (fun e -> e.CostUsd)
                let crossings =
                    edgeList |> List.filter (isBorderCrossing net) |> List.length
                Some
                    { Edges = edgeList
                      TotalTransitHours = totalTime
                      TotalCost = totalCost
                      CustomsCrossings = crossings }

    /// Dijkstra's algorithm with a pluggable cost function. The cost
    /// function must return a non-negative value for every edge; the
    /// search will reject negative weights up front. Ties are broken by
    /// destination node id to keep the algorithm deterministic.
    let search
            (net: Network)
            (costFn: Edge -> float)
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

        let dist = Dictionary<NodeId, float>()
        let prev = Dictionary<NodeId, Edge>()
        let visited = HashSet<NodeId>()
        // Priority element: (cost, node id) so that ties break by id.
        let frontier = PriorityQueue<NodeId, struct(float * NodeId)>()

        dist.[origin] <- 0.0
        frontier.Enqueue(origin, struct(0.0, origin))

        let mutable found = false
        while not found && frontier.Count > 0 do
            let current = frontier.Dequeue()
            if not (visited.Contains current) then
                visited.Add current |> ignore
                if current = destination then
                    found <- true
                else
                    let currentDist = dist.[current]
                    for edge in outgoing current net do
                        if not (visited.Contains edge.To) then
                            let w = costFn edge
                            let candidate = currentDist + w
                            let better =
                                match dist.TryGetValue edge.To with
                                | true, v -> candidate < v
                                | false, _ -> true
                            if better then
                                dist.[edge.To] <- candidate
                                prev.[edge.To] <- edge
                                frontier.Enqueue(edge.To, struct(candidate, edge.To))

        reconstructPath net prev origin destination

    /// Convenience wrapper: shortest path by effective transit time.
    let shortestByTime (net: Network) (origin: NodeId) (destination: NodeId) : Path option =
        search net (effectiveTransit net) origin destination

    /// Convenience wrapper: shortest path by money cost.
    let shortestByCost (net: Network) (origin: NodeId) (destination: NodeId) : Path option =
        search net (fun e -> e.CostUsd) origin destination
