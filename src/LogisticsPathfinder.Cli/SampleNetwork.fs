namespace LogisticsPathfinder.Cli

open LogisticsPathfinder.Core.Domain
open LogisticsPathfinder.Core.Network

/// A compact Middle Corridor / TITR-flavoured trade network.
/// Node ids are IATA/UN-LOCODE-style short codes.
module SampleNetwork =

    let private node id name country kind lat lon customs : Node =
        { Id = id
          Name = name
          CountryCode = country
          Kind = kind
          Latitude = lat
          Longitude = lon
          CustomsClearanceHours = customs }

    let private edge fromId toId mode hours cost capacity : Edge =
        { From = fromId
          To = toId
          Mode = mode
          TransitHours = hours
          CostUsd = cost
          CapacityPerDay = capacity }

    let private nodes : Node list =
        [ node "BAK" "Baku"              "AZ" InlandHub  40.3953 49.8822  0.0
          node "ALT" "Alat Port"         "AZ" SeaPort    39.9010 49.4280  8.0
          node "AKT" "Aktau Port"        "KZ" SeaPort    43.6500 51.1500 14.0
          node "KHG" "Khorgos Gateway"   "KZ" DryPort    44.2100 80.4000 10.0
          node "POT" "Poti Port"         "GE" SeaPort    42.1500 41.6700 12.0
          node "BAT" "Batumi Port"       "GE" SeaPort    41.6500 41.6400 12.0
          node "TBS" "Tbilisi Hub"       "GE" InlandHub  41.7151 44.8271  4.0
          node "KBL" "Kars Border"       "TR" BorderPost 40.6013 43.0975 16.0
          node "IST" "Istanbul"          "TR" SeaPort    41.0082 28.9784  6.0
          node "BUC" "Bucharest Hub"     "RO" InlandHub  44.4268 26.1025  8.0
          node "CNS" "Constanta Port"    "RO" SeaPort    44.1733 28.6383 10.0
          node "BUD" "Budapest Hub"      "HU" InlandHub  47.4979 19.0402  6.0
          node "VIE" "Vienna Hub"        "AT" InlandHub  48.2082 16.3738  4.0
          node "HAM" "Hamburg Port"      "DE" SeaPort    53.5511  9.9937  6.0
          node "RTM" "Rotterdam Port"    "NL" SeaPort    51.9225  4.4792  6.0
          node "MIN" "Minsk Hub"         "BY" InlandHub  53.9006 27.5590 10.0
          node "MOW" "Moscow Hub"        "RU" InlandHub  55.7558 37.6173 18.0
          node "SPB" "St Petersburg Prt" "RU" SeaPort    59.9311 30.3609 18.0
          node "URU" "Urumqi Hub"        "CN" InlandHub  43.8256 87.6168 20.0
          node "DOS" "Dostyk Border"     "KZ" BorderPost 45.2400 82.5700 14.0 ]

    let private edges : Edge list =
        [
          // Trans-Caspian: Baku to the Kazakh shore.
          edge "BAK" "ALT"  Road    2.0     80.0  3000.0
          edge "ALT" "AKT"  Sea    36.0    520.0  1500.0
          edge "AKT" "KHG"  Rail   72.0   1200.0  2000.0
          edge "KHG" "DOS"  Rail    8.0    120.0  2000.0
          edge "DOS" "URU"  Rail   18.0    260.0  2000.0

          // South Caucasus leg: Baku toward the Black Sea.
          edge "BAK" "TBS"  Rail   18.0    220.0  2500.0
          edge "TBS" "POT"  Rail    9.0    120.0  2500.0
          edge "TBS" "BAT"  Rail   10.0    130.0  2000.0
          edge "TBS" "KBL"  Rail    7.0    110.0  1800.0

          // Turkey corridor.
          edge "KBL" "IST"  Rail   26.0    340.0  1600.0
          edge "POT" "IST"  Sea    28.0    210.0  1200.0
          edge "BAT" "IST"  Sea    30.0    220.0  1200.0

          // Black Sea to Romania.
          edge "POT" "CNS"  Sea    22.0    180.0  1400.0
          edge "IST" "CNS"  Sea    14.0    110.0  1400.0
          edge "CNS" "BUC"  Road    3.0     40.0  2000.0

          // Central Europe overland.
          edge "BUC" "BUD"  Rail   14.0    180.0  2000.0
          edge "BUD" "VIE"  Rail    3.0     55.0  2500.0
          edge "VIE" "HAM"  Rail   14.0    220.0  2500.0
          edge "VIE" "RTM"  Rail   16.0    240.0  2500.0

          // Istanbul feeder to Hamburg (shortsea + land bridge).
          edge "IST" "HAM"  Sea   240.0   1800.0   900.0
          edge "IST" "RTM"  Sea   260.0   1900.0   900.0

          // Northern rail alternative via Russia / Belarus.
          edge "BAK" "MOW"  Rail   60.0    780.0  1500.0
          edge "MOW" "MIN"  Rail   12.0    140.0  1500.0
          edge "MIN" "HAM"  Rail   36.0    460.0  1500.0
          edge "MOW" "SPB"  Rail   10.0    120.0  1500.0
          edge "SPB" "HAM"  Sea    48.0    360.0  1200.0

          // China inland extension (so Yen has more alternatives).
          edge "URU" "MOW"  Rail  132.0   1600.0  1800.0
        ]

    let build () : Network =
        let withNodes =
            nodes |> List.fold (fun net n -> addNode n net) empty
        edges |> List.fold (fun net e -> addEdge e net) withNodes
