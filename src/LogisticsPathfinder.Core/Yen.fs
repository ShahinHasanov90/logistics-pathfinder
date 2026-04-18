namespace LogisticsPathfinder.Core

open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network

module Yen =

    let private pathCost (costFn: Edge -> float) (path: Path) : float =
        path.Edges |> List.sumBy costFn

    let private sameNodeSequence (a: Path) (b: Path) : bool =
        let nodesOf (p: Path) =
            match p.Edges with
            | [] -> []
            | first :: _ -> first.From :: (p.Edges |> List.map (fun e -> e.To))
        nodesOf a = nodesOf b

    /// Yen's k-shortest-paths. The first result is the Dijkstra optimum;
    /// subsequent results are the next-best loopless alternatives, each
    /// produced by temporarily removing edges from the previous best so
    /// that a Dijkstra re-run cannot reconstruct it verbatim.
    let kShortestPaths
            (net: Network)
            (costFn: Edge -> float)
            (origin: NodeId)
            (destination: NodeId)
            (k: int)
            : Path list =

        if k <= 0 then []
        else
            match Dijkstra.search net costFn origin destination with
            | None -> []
            | Some first ->
                let accepted = ResizeArray<Path>()
                accepted.Add first
                // Candidate set keyed by cost (ascending) with
                // secondary deterministic tiebreak via insertion order.
                let candidates = ResizeArray<Path>()

                let mutable keepGoing = accepted.Count < k
                while keepGoing do
                    let prevPath = accepted.[accepted.Count - 1]
                    let edges = List.toArray prevPath.Edges
                    // Nodes visited along prevPath (used to enforce loopless spur).
                    let rootNodes = ResizeArray<NodeId>()
                    if edges.Length > 0 then rootNodes.Add edges.[0].From

                    for i in 0 .. edges.Length - 1 do
                        let spurNode =
                            if i = 0 then edges.[0].From else edges.[i].From

                        // Root path = prefix of edges up to but not including edges.[i].
                        let rootEdges =
                            if i = 0 then [] else Array.sub edges 0 i |> Array.toList

                        // Build a working network with edges removed so
                        // that re-running Dijkstra produces a different
                        // suffix.
                        let mutable working = net
                        for accepted in accepted do
                            let acceptedEdges = List.toArray accepted.Edges
                            if acceptedEdges.Length >= i + 1 then
                                let prefix =
                                    if i = 0 then [||]
                                    else Array.sub acceptedEdges 0 i
                                let prefixMatches =
                                    prefix.Length = rootEdges.Length
                                    && Array.forall2 (fun a b -> a = b)
                                        prefix
                                        (List.toArray rootEdges)
                                if prefixMatches && acceptedEdges.Length > i then
                                    let e = acceptedEdges.[i]
                                    working <- removeEdge e.From e.To working

                        // Remove all nodes already on the root path
                        // (except the spur node itself) from the working
                        // network so we cannot revisit them.
                        if i > 0 then
                            for j in 0 .. i - 1 do
                                let n = edges.[j].From
                                if n <> spurNode then
                                    let outs = outgoing n working
                                    let mutable w = working
                                    for e in outs do
                                        w <- removeEdge e.From e.To w
                                    working <- w

                        match Dijkstra.search working costFn spurNode destination with
                        | None -> ()
                        | Some spur ->
                            let combinedEdges = rootEdges @ spur.Edges
                            // Recompute aggregates on the original network
                            // so that customs overhead is accurate.
                            let totalTime =
                                combinedEdges |> List.sumBy (Dijkstra.effectiveTransit net)
                            let totalCost =
                                combinedEdges |> List.sumBy (fun e -> e.CostUsd)
                            let crossings =
                                combinedEdges
                                |> List.filter (fun e ->
                                    match
                                        Map.tryFind e.From net.Nodes,
                                        Map.tryFind e.To net.Nodes
                                    with
                                    | Some a, Some b -> a.CountryCode <> b.CountryCode
                                    | _ -> false)
                                |> List.length
                            let candidate =
                                { Edges = combinedEdges
                                  TotalTransitHours = totalTime
                                  TotalCost = totalCost
                                  CustomsCrossings = crossings }
                            let alreadyQueued =
                                candidates
                                |> Seq.exists (sameNodeSequence candidate)
                            let alreadyAccepted =
                                accepted
                                |> Seq.exists (sameNodeSequence candidate)
                            if not alreadyQueued && not alreadyAccepted then
                                candidates.Add candidate

                        if i < edges.Length then
                            rootNodes.Add edges.[i].To

                    if candidates.Count = 0 then
                        keepGoing <- false
                    else
                        // Pick the cheapest remaining candidate.
                        let mutable bestIdx = 0
                        let mutable bestCost = pathCost costFn candidates.[0]
                        for idx in 1 .. candidates.Count - 1 do
                            let c = pathCost costFn candidates.[idx]
                            if c < bestCost then
                                bestCost <- c
                                bestIdx <- idx
                        let chosen = candidates.[bestIdx]
                        candidates.RemoveAt bestIdx
                        accepted.Add chosen
                        if accepted.Count >= k then keepGoing <- false

                List.ofSeq accepted
