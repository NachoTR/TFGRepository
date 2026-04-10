using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Domain.Entities.Surveys
{
    // Immutable record of one prediction attempt: what an algorithm predicted
    // for a user's survey ranking versus the actual result, with error metrics.
    //
    // One row is created per (algorithm × user × survey completion).
    //
    // Rankings are stored as JSON objects mapping audioId→rank (1–4),
    // where 4 = most preferred room, 1 = least preferred.
    // Example: {"2":3,"3":1,"4":4,"5":2}
    public class PredictionLog
    {
        public int Id { get; private set; }

        public Guid UserId { get; private set; }
        public int SurveyId { get; private set; }

        public PredictionAlgorithm Algorithm { get; private set; }

        // ── Prediction vs reality ────────────────────────────────────────
        // Predicted ranking produced BEFORE the user completed the survey.
        public string PredictedRanking { get; private set; } = null!;

        // Actual ranking the user produced upon completion.
        public string ActualRanking { get; private set; } = null!;

        // ── Error metrics (all computed at creation time) ────────────────
        // Mean Absolute Error on rank values ∈ [0, 3]
        public double Mae { get; private set; }

        // Spearman rank-correlation coefficient ∈ [−1, 1].
        // 1 = perfect agreement; captures global ordering quality.
        public double Spearman { get; private set; }

        // Kendall τ-b ∈ [−1, 1].
        // Proportion of concordant minus discordant pairs
        public double KendallTau { get; private set; }

        // True when the algorithm correctly identified the most-preferred audio
        // (rank 4). Directly answers "did we predict the best room?"
        public bool Top1Correct { get; private set; }

        // current MAE − running-average MAE of prior logs for the same
        // (survey, algorithm). Negative = algorithm improving over time.
        // Null when this is the first log for this (survey, algorithm) pair.
        public double? DeltaMae { get; private set; }

        public DateTime Timestamp { get; private set; }

        private PredictionLog() { } // EF Core

        public PredictionLog(
            Guid userId,
            int surveyId,
            PredictionAlgorithm algorithm,
            string predictedRanking,
            string actualRanking,
            double mae,
            double spearman,
            double kendallTau,
            bool top1Correct,
            double? deltaMae)
        {
            UserId = userId;
            SurveyId = surveyId;
            Algorithm = algorithm;
            PredictedRanking = predictedRanking;
            ActualRanking = actualRanking;
            Mae = mae;
            Spearman = spearman;
            KendallTau = kendallTau;
            Top1Correct = top1Correct;
            DeltaMae = deltaMae;
            Timestamp = DateTime.UtcNow;
        }

        public void SetTimestamp(DateTime timestamp) { Timestamp = timestamp; }
    }
}
