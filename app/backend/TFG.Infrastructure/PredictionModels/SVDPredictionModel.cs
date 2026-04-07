using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.Predictions;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Services;
using MathNet.Numerics.LinearAlgebra;

namespace TFG.Infrastructure.PredictionModels
{
    // Classic truncated SVD recommender.
    //
    // Algorithm:
    //   1. Build the rating matrix R (users × audios); rank values 1–4.
    //   2. Impute missing entries with the column mean.
    //   3. Subtract the global mean to centre the matrix.
    //   4. Compute the full SVD: R_centred = U Σ Vᵀ.
    //   5. Keep only the top-k singular values → R̂ = Uₖ Σₖ Vₖᵀ + global_mean.
    //   6. For the target user:
    //        – If they appear in the training set, read their row from R̂.
    //        – Otherwise, use "fold-in": project their known ratings onto Vₖ.
    //   7. Convert continuous scores for the 4 target audios to ranks 1–4.
    public sealed class SvdPredictionModel : IPredictionModel
    {
        private readonly int? _k;

        // k = Number of singular values to retain (1–5).
        public SvdPredictionModel(int? k = null)
        {
            if (k < 1) throw new ArgumentOutOfRangeException(nameof(k), "k must be ≥ 1");
            _k = k;
        }

        public PredictionAlgorithm Algorithm => _k switch
        {
            1 => PredictionAlgorithm.Svd_k1,
            2 => PredictionAlgorithm.Svd_k2,
            3 => PredictionAlgorithm.Svd_k3,
            4 => PredictionAlgorithm.Svd_k4,
            5 => PredictionAlgorithm.Svd_k5,
            null => PredictionAlgorithm.Svd_kFull,
            _ => PredictionAlgorithm.Svd_k5
        };

        public Dictionary<int, int>? PredictRanking(
            Guid targetUserId,
            int targetSurveyId,
            IReadOnlyList<int> surveyAudioIds,
            IReadOnlyList<RankingEntry> trainingRankings,
            IReadOnlyList<AudioInfo> audios,
            IReadOnlyList<RoomInfo> rooms)
        {
            // ── 1. Index users and audios ────────────────────────────────────
            var userIds = trainingRankings.Select(r => r.UserId).Distinct().ToList();
            var audioIds = trainingRankings.Select(r => r.AudioId).Distinct().ToList();

            int n = userIds.Count;
            int m = audioIds.Count;
            if (n == 0 || m == 0) return null;

            var userIndex = userIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
            var audioIndex = audioIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);

            // ── 2. Build rating matrix (NaN = missing) ───────────────────────
            double[,] raw = new double[n, m];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    raw[i, j] = double.NaN;

            foreach (var r in trainingRankings)
                raw[userIndex[r.UserId], audioIndex[r.AudioId]] = r.Rank;

            // ── 3. Column-mean imputation ────────────────────────────────────
            double[] colMean = new double[m];
            for (int j = 0; j < m; j++)
            {
                var vals = Enumerable.Range(0, n)
                    .Select(i => raw[i, j])
                    .Where(v => !double.IsNaN(v))
                    .ToList();
                colMean[j] = vals.Count > 0 ? vals.Average() : 2.5;
            }

            double[,] imputed = (double[,])raw.Clone();
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    if (double.IsNaN(imputed[i, j]))
                        imputed[i, j] = colMean[j];

            // ── 4. Global mean and centring ──────────────────────────────────
            double globalMean = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    globalMean += imputed[i, j];
            globalMean /= (double)(n * m);

            var matrix = Matrix<double>.Build.Dense(n, m,
                (i, j) => imputed[i, j] - globalMean);

            // ── 5. SVD and rank-k (or full-rank) reconstruction ─────────────
            var svd = matrix.Svd(computeVectors: true);

            // How many components to keep
            int maxRank = Math.Min(n, m);

            int k;
            if (_k.HasValue)
            {
                // Truncated: cap at the actual rank of the matrix
                k = Math.Min(_k.Value, maxRank);
            }
            else
            {
                // Full: keep every singular value that is numerically non-zero.
                // Threshold: 1e-10 times the largest singular value.
                double threshold = svd.S[0] * 1e-10;
                k = svd.S.Count(s => s > threshold);
                k = Math.Max(k, 1); // guarantee at least 1
            }

            var Uk = svd.U.SubMatrix(0, n, 0, k);                             // n × k
            var Sk = Matrix<double>.Build.DiagonalOfDiagonalArray(             // k × k
                          svd.S.ToArray().Take(k).ToArray());
            var VTk = svd.VT.SubMatrix(0, k, 0, m);                            // k × m

            var Rhat = Uk * Sk * VTk;   // n × m  (centred reconstruction)

            // ── 6. Scores for the target user ────────────────────────────────
            double[] userScores;

            if (userIndex.TryGetValue(targetUserId, out int ui))
            {
                // User is in the training set → read their reconstructed row
                userScores = Enumerable.Range(0, m)
                    .Select(j => Rhat[ui, j] + globalMean)
                    .ToArray();
            }
            else
            {
                // Fold-in for cold-start users:
                //   ũ = r̃_centred · Vₖ    (r̃[j] = 0 for unobserved entries)
                //   scores = ũ · VTk + μ
                var userObs = trainingRankings
                    .Where(r => r.UserId == targetUserId && audioIndex.ContainsKey(r.AudioId))
                    .ToDictionary(
                        r => audioIndex[r.AudioId],
                        r => (double)r.Rank - globalMean);

                double[] rUser = new double[m];
                foreach (var (j, v) in userObs) rUser[j] = v;

                var rVec = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.DenseOfArray(rUser);
                var Vk = VTk.Transpose();        // m × k
                var uLatent = rVec * Vk;              // row vector of length k

                userScores = (uLatent * VTk)          // row vector of length m
                    .ToArray()
                    .Select(v => v + globalMean)
                    .ToArray();
            }

            // ── 7. Map the 4 target-audio scores to ranks 1–4 ───────────────
            var scores = new Dictionary<int, double>();
            foreach (var aid in surveyAudioIds)
            {
                scores[aid] = audioIndex.TryGetValue(aid, out int aj)
                    ? userScores[aj]
                    : globalMean;   // fallback: audio not seen in training
            }

            return PredictionMetricsService.ScoresToRanks(scores);
        }
    }
}

