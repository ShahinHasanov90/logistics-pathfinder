module LogisticsPathfinder.Tests.DijkstraTests

open Xunit
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network
open LogisticsPathfinder.Core

let private mkNode id country lat lon : Node =
    { Id = id
      Name = id
      CountryCode = country
      Kind = InlandHub
      Latitude = lat
      Longitude = lon
      CustomsClearanceHours = 0.0 }

let private mkEdge fromId toId hours cost : Edge =
    { From = fromId
      To = toId
      Mode = Rail
      TransitHours = hours
      CostUsd = cost
      CapacityPerDay = 1000.0 }

[<Fact>]
let ``single edge trivial path is returned`` () =
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 40.0 49.0)
        |> addNode (mkNode "B" "AZ" 41.0 49.0)
        |> addEdge (mkEdge "A" "B" 5.0 100.0)

    let result = Dijkstra.search net (fun e -> e.TransitHours) "A" "B"

    Assert.True(result.IsSome)
    let path = result.Value
    Assert.Equal(1, List.length path.Edges)
    Assert.Equal(5.0, path.TotalTransitHours)
    Assert.Equal(100.0, path.TotalCost)

[<Fact>]
let ``disconnected graph returns None`` () =
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 40.0 49.0)
        |> addNode (mkNode "B" "AZ" 41.0 49.0)
        |> addNode (mkNode "C" "AZ" 42.0 49.0)
        |> addEdge (mkEdge "A" "B" 5.0 100.0)

    let result = Dijkstra.search net (fun e -> e.TransitHours) "A" "C"

    Assert.True(result.IsNone)

[<Fact>]
let ``negative cost is rejected`` () =
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 40.0 49.0)
        |> addNode (mkNode "B" "AZ" 41.0 49.0)
        |> addEdge (mkEdge "A" "B" 5.0 100.0)

    let costFn (_: Edge) = -1.0

    Assert.Throws<System.InvalidOperationException>(fun () ->
        Dijkstra.search net costFn "A" "B" |> ignore) |> ignore

[<Fact>]
let ``known-answer on small diamond graph picks the cheaper side`` () =
    // A -> B -> D  (10 + 10 = 20)
    // A -> C -> D  ( 3 +  4 =  7)
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 0.0 0.0)
        |> addNode (mkNode "B" "AZ" 0.0 1.0)
        |> addNode (mkNode "C" "AZ" 1.0 0.0)
        |> addNode (mkNode "D" "AZ" 1.0 1.0)
        |> addEdge (mkEdge "A" "B" 10.0 50.0)
        |> addEdge (mkEdge "B" "D" 10.0 50.0)
        |> addEdge (mkEdge "A" "C"  3.0 20.0)
        |> addEdge (mkEdge "C" "D"  4.0 20.0)

    let result = Dijkstra.search net (fun e -> e.TransitHours) "A" "D"

    Assert.True(result.IsSome)
    let path = result.Value
    Assert.Equal(7.0, path.TotalTransitHours)
    Assert.Equal(40.0, path.TotalCost)
    Assert.Equal<string>("C", (List.head path.Edges).To)

[<Fact>]
let ``tie-breaking is deterministic across runs`` () =
    // Two equally-costing routes; Dijkstra must pick the same one each time.
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 0.0 0.0)
        |> addNode (mkNode "B" "AZ" 0.0 1.0)
        |> addNode (mkNode "C" "AZ" 1.0 0.0)
        |> addNode (mkNode "D" "AZ" 1.0 1.0)
        |> addEdge (mkEdge "A" "B" 5.0 10.0)
        |> addEdge (mkEdge "B" "D" 5.0 10.0)
        |> addEdge (mkEdge "A" "C" 5.0 10.0)
        |> addEdge (mkEdge "C" "D" 5.0 10.0)

    let run () =
        (Dijkstra.search net (fun e -> e.TransitHours) "A" "D").Value

    let p1 = run ()
    let p2 = run ()
    let p3 = run ()

    let ids (p: Path) = p.Edges |> List.map (fun e -> e.From + "->" + e.To)
    Assert.Equal<string list>(ids p1, ids p2)
    Assert.Equal<string list>(ids p2, ids p3)

[<Fact>]
let ``customs overhead is included in total transit hours`` () =
    let net =
        empty
        |> addNode (mkNode "A" "AZ" 0.0 0.0)
        |> addNode ({ mkNode "B" "GE" 1.0 1.0 with CustomsClearanceHours = 6.0 })
        |> addEdge (mkEdge "A" "B" 10.0 100.0)

    let result =
        Dijkstra.search net (Dijkstra.effectiveTransit net) "A" "B"

    Assert.True(result.IsSome)
    let path = result.Value
    Assert.Equal(16.0, path.TotalTransitHours)
    Assert.Equal(1, path.CustomsCrossings)
