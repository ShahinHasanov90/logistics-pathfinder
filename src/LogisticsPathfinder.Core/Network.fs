namespace LogisticsPathfinder.Core

open LogisticsPathfinder.Core.Domain

module Network =

    type Network =
        { Nodes: Map<NodeId, Node>
          Adjacency: Map<NodeId, Edge list> }

    let empty : Network =
        { Nodes = Map.empty; Adjacency = Map.empty }

    let addNode (node: Node) (net: Network) : Network =
        { net with
            Nodes = Map.add node.Id node net.Nodes
            Adjacency =
                if Map.containsKey node.Id net.Adjacency then net.Adjacency
                else Map.add node.Id [] net.Adjacency }

    let tryNode (id: NodeId) (net: Network) : Node option =
        Map.tryFind id net.Nodes

    let private ensureAdj (id: NodeId) (net: Network) : Network =
        if Map.containsKey id net.Adjacency then net
        else { net with Adjacency = Map.add id [] net.Adjacency }

    let addEdge (edge: Edge) (net: Network) : Network =
        if not (Map.containsKey edge.From net.Nodes) then
            invalidArg "edge" (sprintf "source node %s not in network" edge.From)
        if not (Map.containsKey edge.To net.Nodes) then
            invalidArg "edge" (sprintf "destination node %s not in network" edge.To)
        if edge.TransitHours <= 0.0 then
            invalidArg "edge" "transit hours must be strictly positive"
        if edge.CostUsd < 0.0 then
            invalidArg "edge" "cost must be non-negative"

        let net = ensureAdj edge.From net
        let net = ensureAdj edge.To net
        let existing = Map.find edge.From net.Adjacency
        { net with Adjacency = Map.add edge.From (edge :: existing) net.Adjacency }

    let removeEdge (fromId: NodeId) (toId: NodeId) (net: Network) : Network =
        match Map.tryFind fromId net.Adjacency with
        | None -> net
        | Some edges ->
            let filtered = edges |> List.filter (fun e -> e.To <> toId)
            { net with Adjacency = Map.add fromId filtered net.Adjacency }

    let outgoing (id: NodeId) (net: Network) : Edge list =
        match Map.tryFind id net.Adjacency with
        | Some edges -> edges
        | None -> []

    let allEdges (net: Network) : Edge list =
        net.Adjacency
        |> Map.toSeq
        |> Seq.collect snd
        |> List.ofSeq

    /// Walk the graph shallowly and confirm both endpoints of every edge
    /// are registered as nodes. Returns a list of human-readable problems
    /// for the caller; an empty list means the network is internally
    /// consistent.
    let validate (net: Network) : string list =
        let problems = ResizeArray<string>()
        for edge in allEdges net do
            if not (Map.containsKey edge.From net.Nodes) then
                problems.Add(sprintf "edge refers to unknown source %s" edge.From)
            if not (Map.containsKey edge.To net.Nodes) then
                problems.Add(sprintf "edge refers to unknown destination %s" edge.To)
            if edge.TransitHours <= 0.0 then
                problems.Add(sprintf "edge %s->%s has non-positive transit" edge.From edge.To)
            if edge.CostUsd < 0.0 then
                problems.Add(sprintf "edge %s->%s has negative cost" edge.From edge.To)
        List.ofSeq problems
