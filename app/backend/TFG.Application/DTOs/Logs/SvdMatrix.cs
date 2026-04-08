using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Logs
{
    // The reconstructed global rating matrix R.
    // Rows = eligible users; columns = all surveys.
    // Produced by SvdMatrixService; consumed by ConsoleCommandRunner for display.
    public class SvdMatrix
    {
        public DateTime GeneratedAt { get; init; }
        public DateTime? Before { get; init; }
        public int? MaxUsers { get; init; }

        // Survey titles in column order.
        public List<string> SurveyTitles { get; init; } = new();

        // One row per eligible user.
        public List<SvdMatrixRow> Rows { get; init; } = new();
    }

    // One row of the SVD matrix (one user).
    public record SvdMatrixRow(
        Guid UserId,
        // One cell per survey, in the same order as SvdMatrixResult.SurveyTitles.
        // Format: "r1-r2-r3-r4"  (actual) |  "r1-r2-r3-r4*" (predicted) | "NA"
        List<string> Cells);
}
