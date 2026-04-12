using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Logs
{
    // Result of a "which room is most preferred?" query.
    // Produced by BestRoomService; consumed by ConsoleCommandRunner for display.
    public class BestRoom
    {
        // Human-readable label describing the scope of the query,
        // e.g. "ALL genres" or a particular musical genre like "Rock", or "Flamenco".
        public string Label { get; init; } = null!;

        public DateTime GeneratedAt { get; init; }
        public DateTime? Before { get; init; }
        public int? MaxUsers { get; init; }

        // Number of distinct users actually included after filtering.
        public int ActualUsers { get; init; }

        // Number of surveys whose data contributed to this result.
        public int SurveysIncluded { get; init; }

        // Rooms ordered from most to least preferred (AvgRank descending).
        public List<RoomRankRow> Rooms { get; init; } = new();
    }

    // Aggregated preference statistics for one acoustic room.
    public record RoomRankRow(
        string RoomName,
        decimal TRmid,
        decimal Gmid,
        decimal LF,
        // Average rank across all (user, survey) pairs (1=least, 4=most preferred).
        double AvgRank,
        // Total number of (user, survey) responses that included this room.
        int Votes,
        // Percentage of responses where this room received rank 4 (most preferred).
        double Top1Pct);
}
