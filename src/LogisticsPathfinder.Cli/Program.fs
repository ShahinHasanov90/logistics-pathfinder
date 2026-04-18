module LogisticsPathfinder.Cli.Program

open System
open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network
open LogisticsPathfinder.Core
open LogisticsPathfinder.Cli

type private Args =
    { From: NodeId
      To: NodeId
      K: int
      Objective: Objective }

let private defaultArgs : Args =
    { From = "BAK"
      To = "HAM"
      K = 3
      Objective = MinimizeTime }

let private parseArgs (argv: string[]) : Args =
    let mutable args = defaultArgs
    let mutable i = 0
    while i < argv.Length do
        match argv.[i] with
        | "--from" when i + 1 < argv.Length ->
            args <- { args with From = argv.[i + 1] }
            i <- i + 2
        | "--to" when i + 1 < argv.Length ->
            args <- { args with To = argv.[i + 1] }
            i <- i + 2
        | "--k" when i + 1 < argv.Length ->
            match Int32.TryParse argv.[i + 1] with
            | true, n when n > 0 -> args <- { args with K = n }
            | _ -> eprintfn "warning: --k expects a positive integer, keeping %d" args.K
            i <- i + 2
        | "--objective" when i + 1 < argv.Length ->
            let value = argv.[i + 1].ToLowerInvariant()
            let obj =
                match value with
                | "time" -> MinimizeTime
                | "cost" -> MinimizeCost
                | "blended" -> Blended(1.0, 0.05)
                | other ->
                    eprintfn "warning: unknown objective '%s', using 'time'" other
                    MinimizeTime
            args <- { args with Objective = obj }
            i <- i + 2
        | "--help" | "-h" ->
            printfn "Usage: logistics-pathfinder [--from ID] [--to ID] [--k N] [--objective time|cost|blended]"
            exit 0
        | other ->
            eprintfn "warning: ignoring unknown argument '%s'" other
            i <- i + 1
    args

let private modeTag (m: Mode) =
    match m with
    | Sea -> "SEA"
    | Rail -> "RAIL"
    | Road -> "ROAD"
    | Air -> "AIR"
    | Inland -> "INLAND"

let private nodeLabel (net: Network) (id: NodeId) =
    match tryNode id net with
    | Some n -> sprintf "%s (%s, %s)" id n.Name n.CountryCode
    | None -> id

let private printPath (net: Network) (rank: int) (path: Path) =
    printfn "----- Rank %d -----" rank
    printfn "  TotalTransitHours : %.1f" path.TotalTransitHours
    printfn "  TotalCost (USD)   : %.2f" path.TotalCost
    printfn "  CustomsCrossings  : %d" path.CustomsCrossings
    printfn "  Legs:"
    match path.Edges with
    | [] -> printfn "    (empty)"
    | first :: _ ->
        printfn "    origin: %s" (nodeLabel net first.From)
        path.Edges
        |> List.iteri (fun i e ->
            printfn
                "    %2d. [%-4s] %s -> %s : %4.1fh, $%7.2f"
                (i + 1)
                (modeTag e.Mode)
                e.From
                (nodeLabel net e.To)
                e.TransitHours
                e.CostUsd)

[<EntryPoint>]
let main argv =
    let args = parseArgs argv
    let net = SampleNetwork.build ()

    let problems = validate net
    if not (List.isEmpty problems) then
        eprintfn "Network validation failed:"
        for p in problems do eprintfn "  - %s" p
        1
    else
        let request =
            { Origin = args.From
              Destination = args.To
              Objective = args.Objective
              K = args.K }

        printfn "Routing request:"
        printfn "  From       : %s" (nodeLabel net request.Origin)
        printfn "  To         : %s" (nodeLabel net request.Destination)
        printfn "  K          : %d" request.K
        printfn "  Objective  : %A" request.Objective
        printfn ""

        let results = RouteSolver.solve net request

        if List.isEmpty results then
            printfn "No route found between %s and %s." request.Origin request.Destination
            2
        else
            results |> List.iteri (fun i p -> printPath net (i + 1) p)
            0
