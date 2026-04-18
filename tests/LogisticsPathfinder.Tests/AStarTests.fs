module LogisticsPathfinder.Tests.AStarTests

open Xunit
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network
open LogisticsPathfinder.Core
open LogisticsPathfinder.Cli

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
let ``haversine heuristic is admissible for surface travel`` () =
    // For any reasonable reference speed that exceeds surface speeds,
    // the heuristic must not exceed the actual shortest travel time.
    let net = SampleNetwork.build ()
    let h = AStar.haversineHeuristic net 900.0 "HAM"
    let shortest =
        Dijkstra.search net (Dijkstra.effectiveTransit net) "BAK" "HAM"
    Assert.True(shortest.IsSome)
    let actual = shortest.Value.TotalTransitHours
    let bound = h "BAK"
    Assert.True(
        bound <= actual + 1e-9,
        sprintf "heuristic %f exceeded actual %f" bound actual)

[<Fact>]
let ``A* with zero heuristic matches Dijkstra on small graph`` () =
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

    let dij = Dijkstra.search net (fun e -> e.TransitHours) "A" "D"
    let astar =
        AStar.search net (fun e -> e.TransitHours) (fun _ -> 0.0) "A" "D"

    Assert.True(dij.IsSome)
    Assert.True(astar.IsSome)
    Assert.Equal(dij.Value.TotalTransitHours, astar.Value.TotalTransitHours)
    Assert.Equal(dij.Value.TotalCost, astar.Value.TotalCost)

[<Fact>]
let ``A* finds the same optimum as Dijkstra on the sample network`` () =
    let net = SampleNetwork.build ()
    let dij =
        Dijkstra.search net (Dijkstra.effectiveTransit net) "BAK" "HAM"
    let astar = AStar.shortestByTime net "BAK" "HAM"

    Assert.True(dij.IsSome)
    Assert.True(astar.IsSome)
    Assert.Equal(dij.Value.TotalTransitHours, astar.Value.TotalTransitHours)
    Assert.Equal(dij.Value.TotalCost, astar.Value.TotalCost)

[<Fact>]
let ``A* heuristic to self is zero`` () =
    let net = SampleNetwork.build ()
    let h = AStar.haversineHeuristic net 900.0 "HAM"
    Assert.Equal(0.0, h "HAM")
