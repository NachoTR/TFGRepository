using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Application.DTOs.Logs
{
    // Aggregated quality metrics for one prediction algorithm across all surveys.
    // Computed from the latest PredictionLog per (user, survey).
    // Only includes users who have completed at least one survey.
    public class ModelSnapshot
    {
        public PredictionAlgorithm Algorithm { get; init; }

        // Timestamp when the snapshot was generated (UTC).
        public DateTime GeneratedAt { get; init; }

        // Number of distinct users included (after filtering).
        public int NumUsers { get; init; }

        // Total number of prediction logs used.
        public int NumRatings { get; init; }

        // Mean Absolute Error across all logs.
        public double GlobalMae { get; init; }

        // Variance of MAE across all logs.
        public double GlobalMaeVariance { get; init; }

        // Average Spearman correlation.
        public double SpearmanAvg { get; init; }

        // Average Kendall Tau correlation.
        public double KendallAvg { get; init; }

        // Percentage of correct Top-1 predictions.
        public double Top1Accuracy { get; init; }

        // Average DeltaMae (if available).
        // Negative values indicate improvement over time.
        public double? AvgDeltaMae { get; init; }

        // Breakdown per survey.
        public List<SurveySnapshot> PerSurvey { get; init; } = new();
    }

    // Metrics for a single survey within a ModelSnapshot.
    public record SurveySnapshot(
        int SurveyId,
        string SurveyTitle,
        int Responses,               // number of users who answered this survey
        double Mae,                  // average MAE
        double MaeVariance,          // variance of MAE for this survey
        double Spearman,
        double KendallTau,
        double Top1Accuracy,
        double? AvgImprovement,      // average DeltaMae (negative = improvement)
        DateTime LastUpdated         // most recent PredictionLog timestamp for this survey
    );
}
