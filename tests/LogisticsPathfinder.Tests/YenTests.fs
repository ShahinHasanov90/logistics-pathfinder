module LogisticsPathfinder.Tests.YenTests

open Xunit
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network
open LogisticsPathfinder.Core
open LogisticsPathfinder.Cli

let private nodeSequence (path: Path) : string list =
    match path.Edges with
    | [] -> []
    | first :: _ -> first.From :: (path.Edges |> List.map (fun e -> e.To))

[<Fact>]
let ``k=1 returns exactly the Dijkstra optimum`` () =
    let net = SampleNetwork.build ()
    let dij =
        Dijkstra.search net (Dijkstra.effectiveTransit net) "BAK" "HAM"
    let yen =
        Yen.kShortestPaths net (Dijkstra.effectiveTransit net) "BAK" "HAM" 1

    Assert.True(dij.IsSome)
    Assert.Equal(1, List.length yen)
    let top = List.head yen
    Assert.Equal(dij.Value.TotalTransitHours, top.TotalTransitHours)
    Assert.Equal<string list>(nodeSequence dij.Value, nodeSequence top)

[<Fact>]
let ``k=3 returns distinct ranked paths with non-decreasing total time`` () =
    let net = SampleNetwork.build ()
    let results =
        Yen.kShortestPaths net (Dijkstra.effectiveTransit net) "BAK" "HAM" 3

    Assert.True(List.length results >= 2)
    // No duplicates.
    let sequences = results |> List.map nodeSequence
    let distinct = sequences |> List.distinct
    Assert.Equal(List.length sequences, List.length distinct)
    // Ranked: each subsequent path's total must be >= the previous.
    let times = results |> List.map (fun p -> p.TotalTransitHours)
    let sorted = List.sort times
    Assert.Equal<float list>(sorted, times)
