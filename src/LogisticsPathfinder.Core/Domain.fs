namespace LogisticsPathfinder.Core

module Domain =

    type Mode =
        | Sea
        | Rail
        | Road
        | Air
        | Inland

    type NodeKind =
        | SeaPort
        | DryPort
        | BorderPost
        | InlandHub

    type NodeId = string

    type Node =
        { Id: NodeId
          Name: string
          CountryCode: string
          Kind: NodeKind
          Latitude: float
          Longitude: float
          /// Hours added to arrival time when this node is reached after
          /// crossing a border. Zero for intra-country traffic.
          CustomsClearanceHours: float }

    type Edge =
        { From: NodeId
          To: NodeId
          Mode: Mode
          TransitHours: float
          CostUsd: float
          CapacityPerDay: float }

    type EdgeCost =
        { Time: float
          Money: float
          CustomsOverhead: float }

    type Path =
        { Edges: Edge list
          TotalTransitHours: float
          TotalCost: float
          CustomsCrossings: int }

    type Objective =
        | MinimizeTime
        | MinimizeCost
        | Blended of timeWeight: float * costWeight: float

    type RouteRequest =
        { Origin: NodeId
          Destination: NodeId
          Objective: Objective
          K: int }

    let emptyPath : Path =
        { Edges = []
          TotalTransitHours = 0.0
          TotalCost = 0.0
          CustomsCrossings = 0 }
