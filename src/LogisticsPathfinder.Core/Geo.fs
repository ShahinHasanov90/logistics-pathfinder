namespace LogisticsPathfinder.Core

open System

module Geo =

    /// Mean earth radius in kilometres — good enough for a lower-bound
    /// heuristic on transport problems.
    [<Literal>]
    let EarthRadiusKm = 6371.0088

    let private toRadians (deg: float) = deg * Math.PI / 180.0

    /// Great-circle distance between two (lat, lon) pairs in degrees.
    let haversineKm (lat1: float) (lon1: float) (lat2: float) (lon2: float) : float =
        let phi1 = toRadians lat1
        let phi2 = toRadians lat2
        let dPhi = toRadians (lat2 - lat1)
        let dLambda = toRadians (lon2 - lon1)
        let a =
            (sin (dPhi / 2.0)) ** 2.0
            + cos phi1 * cos phi2 * (sin (dLambda / 2.0)) ** 2.0
        let c = 2.0 * atan2 (sqrt a) (sqrt (max 0.0 (1.0 - a)))
        EarthRadiusKm * c

    /// Convert a straight-line distance to a lower-bound travel time at
    /// a given reference speed (km/h). Used as the A* heuristic when the
    /// solver is minimising time.
    let timeHoursLowerBound (km: float) (referenceSpeedKmh: float) : float =
        if referenceSpeedKmh <= 0.0 then 0.0
        else km / referenceSpeedKmh
