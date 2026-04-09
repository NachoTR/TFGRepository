using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.Predictions;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Services;

namespace TFG.Infrastructure.PredictionModels
{
    //  Funk SVD.
    //
    //  Unlike classic SVD, Funk SVD trains directly on observed ratings using
    //  stochastic gradient descent (SGD), completely ignoring missing entries.
    //  This makes it more robust than imputation-based SVD for sparse matrices
    //  (relevant when most users answer only 1–2 out of 10 surveys).
    //
    //  Model:  r̂(u,a) = pᵤ · qₐ
    //    pᵤ = user latent vector (length k)
    //    qₐ = audio latent vector (length k)
    // 
    //  Loss per observed rating:  eᵤₐ = rᵤₐ − r̂(u,a)
    //  SGD updates:
    //    pᵤ ← pᵤ + lr*(eᵤₐ*qₐ − reg*pᵤ)
    //    qₐ ← qₐ + lr*(eᵤₐ*pᵤ − reg*qₐ)
    //
    // Hyperparameters chosen for the expected dataset size (50–80 users, 40 items):
    //   k=15, lr=0.005, reg=0.02, epochs=150
    public sealed class FunkSVDPredictionModel : IPredictionModel
    {
        // Hyperparameters
        private const int Factors = 15;
        private const double Lr = 0.005;
        private const double Reg = 0.02;
        private const int Epochs = 150;

        public PredictionAlgorithm Algorithm => PredictionAlgorithm.SvdFunk;

        public Dictionary<int, int>? PredictRanking(
            Guid targetUserId,
            int targetSurveyId,
            IReadOnlyList<int> surveyAudioIds,
            IReadOnlyList<RankingEntry> trainingRankings,
            IReadOnlyList<AudioInfo> audios,
            IReadOnlyList<RoomInfo> rooms)
        {
            if (!trainingRankings.Any()) return null;

            // ── Index ────────────────────────────────────────────────────────
            var userIds = trainingRankings.Select(r => r.UserId).Distinct().ToList();
            var audioIds = trainingRankings.Select(r => r.AudioId).Distinct().ToList();

            // Include the target user even if they have no training ratings,
            // so we can initialise and update their latent vector via fold-in
            if (!userIds.Contains(targetUserId)) userIds.Add(targetUserId);

            var userIndex = userIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
            var audioIndex = audioIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);

            int n = userIds.Count;
            int m = audioIds.Count;

            // ── Initialisations ──────────────────────────────────────────────
            var rng = new Random(42);
            double Rand() => (rng.NextDouble() - 0.5) * 0.01;

            var P = new double[n, Factors]; // user factors
            var Q = new double[m, Factors]; // audio factors

            for (int i = 0; i < n; i++)
                for (int f = 0; f < Factors; f++)
                    P[i, f] = Rand();

            for (int j = 0; j < m; j++)
                for (int f = 0; f < Factors; f++)
                    Q[j, f] = Rand();

            // ── Pre-compute observation array ─────────────────────────────────────────────────
            var entries = trainingRankings
                .Select(r => (ui: userIndex[r.UserId], ai: audioIndex[r.AudioId], r: (double)r.Rank))
                .ToArray();

            // ── SGD training ─────────────────────────────────────────────────
            for (int epoch = 0; epoch < Epochs; epoch++)
            {
                // Shuffle for stochastic update
                for (int i = entries.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (entries[i], entries[j]) = (entries[j], entries[i]);
                }

                foreach (var (ui, ai, r) in entries)
                {
                    double pred = Predict(P, ui, Q, ai);
                    double err = r - pred;

                    for (int f = 0; f < Factors; f++)
                    {
                        double pu = P[ui, f];
                        double qa = Q[ai, f];
                        P[ui, f] += Lr * (err * qa - Reg * pu);
                        Q[ai, f] += Lr * (err * pu - Reg * qa);
                    }
                }
            }

            // ── Predict scores for the 4 target audios ───────────────────────
            int tui = userIndex[targetUserId];

            var scores = new Dictionary<int, double>();
            foreach (var aid in surveyAudioIds)
            {
                scores[aid] = audioIndex.TryGetValue(aid, out int ai)
                     ? Predict(P, tui, Q, ai)
                     : 0.0; // fallback for audio not seen in training
            }

            return PredictionMetricsService.ScoresToRanks(scores);
        }

        // Computes pᵤ · qₐ without allocating intermediate vectors.
        private static double Predict(double[,] P, int ui, double[,] Q, int ai)
        {
            double s = 0;
            int k = P.GetLength(1);
            for (int f = 0; f < k; f++) s += P[ui, f] * Q[ai, f];
            return s;
        }
    }
}
