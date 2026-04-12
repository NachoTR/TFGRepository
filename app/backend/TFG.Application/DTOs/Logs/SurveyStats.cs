using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Application.DTOs.Logs
{
    // Detailed statistics for a specific survey and algorithm.
    // Includes only users who answered that survey.
    public class SurveyStats
    {
        public int SurveyId { get; init; }

        public string SurveyTitle { get; init; } = null!;

        public PredictionAlgorithm Algorithm { get; init; }

        // Timestamp when stats were generated (UTC).
        public DateTime GeneratedAt { get; init; }

        // Number of users included (after filtering).
        public int TimesAnswered { get; init; }

        public double AvgMae { get; init; }

        public double VarianceMae { get; init; }

        public double AvgSpearman { get; init; }

        public double AvgKendallTau { get; init; }

        public double Top1Accuracy { get; init; }

        // Average DeltaMae for this survey.
        // Negative values indicate improvement over time.
        public double? AvgImprovement { get; init; }

        // Timestamp of the most recent log used.
        public DateTime? LastUpdated { get; init; }
    }
}
