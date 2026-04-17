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
    //  Simplified RankNet recommender (Burges et al., 2005) with a linear
    //  scoring function trained via pairwise stochastic gradient descent.
    //
    //  ── Feature vector φ(audio, survey) ──────────────────────────────────────
    //
    //  Fixed prefix (never changes, regardless of how many genres exist):
    //
    //    [0]  TRmid             z-normalised mid-frequency reverberation time
    //    [1]  Gmid              z-normalised mid-frequency strength (dB)
    //    [2]  LF                z-normalised lateral fraction
    //
    //  Dynamic genre suffix (appended after the fixed prefix):
    //
    //    [3 .. 3 + G − 2]     one-hot musical genre encoding.
    //                         G = number of distinct genre IDs seen in the data.
    //                         The last genre in ascending ID order is the reference
    //                         category (its column is dropped to avoid perfect
    //                         multicollinearity), so there are G-1 columns.
    //
    //   Total dimension: FixedDim + (G - 1).
    //
    //   Using the real GenreId (from AudioInfo.GenreId) rather than SurveyId
    //   is essential when multiple surveys share the same genre:  two surveys
    //   of genre "Rock" must receive the same one-hot vector so the model can
    //   learn "users prefer drier rooms for Rock regardless of which Rock survey".
    //
    //  ── Training ─────────────────────────────────────────────────────────────
    //
    //  For every (user, survey) in the training set, C(4,2) = 6 ordered pairs
    //  (i, j) are generated where rank(i) > rank(j) (i is preferred over j).
    //
    //   P_ij  = σ(w · φ(i) − w · φ(j))          probability i is preferred
    //   grad  = −(1 − P_ij) · (φ(i) − φ(j))     ∂CrossEntropy / ∂w
    //   w    ← w − lr · (grad + reg · w)
    //
    // Hyperparameters are calibrated for the expected dataset size:
    //   lr = 0.005, reg = 0.005, epochs = 200
    public sealed class RankNetPredictionModel : IPredictionModel
    {
        // Fixed prefix indices 
        private const int IdxTRmid = 0;
        private const int IdxGmid = 1;
        private const int IdxLF = 2;
        private const int FixedDim = 3;   // dimensions that never change

        // Hyperparameters
        private const double Lr = 0.005;
        private const double Reg = 0.005;
        private const int Epochs = 200;

        public PredictionAlgorithm Algorithm => PredictionAlgorithm.RankNet;

        public Dictionary<int, int>? PredictRanking(
            Guid targetUserId,
            int targetSurveyId,
            IReadOnlyList<int> surveyAudioIds,
            IReadOnlyList<RankingEntry> trainingRankings,
            IReadOnlyList<AudioInfo> audios,
            IReadOnlyList<RoomInfo> rooms)
        {
            if (!trainingRankings.Any()) return null;

            // 1. Build lookup tables
            var audioById = audios.ToDictionary(a => a.AudioId);
            var roomById = rooms.ToDictionary(r => r.RoomId);
        
            // 2. z-score normalisation constants across all known rooms
            double trmidMean = rooms.Average(r => r.TRmid);
            double trmidStd = PopStd(rooms.Select(r => r.TRmid));
            double gmidMean = rooms.Average(r => r.Gmid);
            double gmidStd = PopStd(rooms.Select(r => r.Gmid));
            double lfMean = rooms.Average(r => r.LF);
            double lfStd = PopStd(rooms.Select(r => r.LF));

            // 3. Genre one-hot index
            // Map surveyId → genreId using AudioInfo.GenreId.
            // All audios of the same survey share the same genre, so we take the
            // first audio we find for each surveyId.
            var surveyToGenre = audios
                .GroupBy(a => a.SurveyId)
                .ToDictionary(g => g.Key, g => g.First().GenreId);

            // Collect all distinct genre IDs seen in training + target survey.
            // Sort ascending; drop the last as the reference category.
            // Two surveys of the same genre → same one-hot column.
            int targetGenreId = surveyToGenre.GetValueOrDefault(targetSurveyId, 0);

            var allGenreIds = trainingRankings
                .Select(r => surveyToGenre.GetValueOrDefault(r.SurveyId, 0))
                .Append(targetGenreId)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            // Reference category = last genre in ascending order → column = -1 (not in dict)
            var genreIndex = allGenreIds
                .Take(allGenreIds.Count - 1)
                .Select((id, col) => (id, col))
                .ToDictionary(x => x.id, x => x.col);

            int featureDim = FixedDim + genreIndex.Count;   // 3 + (G-1)


            // 4. Build pairwise training set 
            var pairs = new List<double[]>();

            var byUserSurvey = trainingRankings.GroupBy(r => (r.UserId, r.SurveyId));

            foreach (var group in byUserSurvey)
            {
                int genreId = surveyToGenre.GetValueOrDefault(group.Key.SurveyId, 0);
                var ranked = group.ToList();

                for (int a = 0; a < ranked.Count - 1; a++)
                    for (int b = a + 1; b < ranked.Count; b++)
                    {
                        // hi = the audio the user preferred (higher rank value)
                        var hi = ranked[a].Rank > ranked[b].Rank ? ranked[a] : ranked[b];
                        var lo = ranked[a].Rank > ranked[b].Rank ? ranked[b] : ranked[a];

                        var phiHi = BuildFeature(hi.AudioId, genreId, featureDim, genreIndex,
                                                 audioById, roomById,
                                                 trmidMean, trmidStd,
                                                 gmidMean, gmidStd,
                                                 lfMean, lfStd);
                        var phiLo = BuildFeature(lo.AudioId, genreId, featureDim, genreIndex,
                                                 audioById, roomById,
                                                 trmidMean, trmidStd,
                                                 gmidMean, gmidStd,
                                                 lfMean, lfStd);

                        if (phiHi == null || phiLo == null) continue;

                        double[] diff = new double[featureDim];
                        for (int f = 0; f < featureDim; f++)
                            diff[f] = phiHi[f] - phiLo[f];

                        pairs.Add(diff);
                    }
            }

            if (pairs.Count == 0) return null;

            // 5. SGD training 
            var rng = new Random(42);
            double[] w = new double[featureDim]; // all zeros

            for (int epoch = 0; epoch < Epochs; epoch++)
            {
                // Fisher-Yates shuffle
                for (int i = pairs.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (pairs[i], pairs[j]) = (pairs[j], pairs[i]);
                }

                foreach (var diff in pairs)
                {
                    double pij = Sigmoid(Dot(w, diff));
                    double coeff = -(1.0 - pij);   // ∂CrossEntropy/∂(w·diff)

                    for (int f = 0; f < featureDim; f++)
                        w[f] -= Lr * (coeff * diff[f] + Reg * w[f]);
                }
            }

            // 6. Score the 4 target audios 
            var scores = new Dictionary<int, double>();
            foreach (var aid in surveyAudioIds)
            {
                var phi = BuildFeature(aid, targetSurveyId, featureDim, genreIndex,
                                       audioById, roomById,
                                       trmidMean, trmidStd,
                                       gmidMean, gmidStd,
                                       lfMean, lfStd);

                scores[aid] = phi != null ? Dot(w, phi) : 0.0;
            }

            return PredictionMetricsService.ScoresToRanks(scores);
        }

        // Feature construction 
        // Builds the feature vector for one (audio, survey) pair.
        // Returns null when room data is unavailable for the audio.
        private static double[]? BuildFeature(
            int audioId,
            int surveyId,
            int featureDim,
            Dictionary<int, int> genreIndex,   // surveyId → column in genre block
            Dictionary<int, AudioInfo> audioById,
            Dictionary<int, RoomInfo> roomById,
            double trmidMean, double trmidStd,
            double gmidMean, double gmidStd,
            double lfMean, double lfStd)
        {
            if (!audioById.TryGetValue(audioId, out var audio)) return null;
            if (audio.RoomId == null) return null;
            if (!roomById.TryGetValue(audio.RoomId.Value, out var room)) return null;

            double[] phi = new double[featureDim];

            // Fixed prefix
            phi[IdxTRmid] = ZScore(room.TRmid, trmidMean, trmidStd);
            phi[IdxGmid] = ZScore(room.Gmid, gmidMean, gmidStd);
            phi[IdxLF] = ZScore(room.LF, lfMean, lfStd);

            // Dynamic genre suffix
            if (genreIndex.TryGetValue(surveyId, out int col))
                phi[FixedDim + col] = 1.0;

            return phi;
        }

        // ── Math helpers ─────────────────────────────────────────────────────

        private static double Sigmoid(double x)
            => 1.0 / (1.0 + Math.Exp(-x));

        private static double Dot(double[] a, double[] b)
        {
            double s = 0;
            for (int i = 0; i < a.Length; i++) s += a[i] * b[i];
            return s;
        }

        private static double ZScore(double v, double mean, double std)
            => std < 1e-10 ? 0.0 : (v - mean) / std;

        // Population standard deviation (denominator = n).
        private static double PopStd(IEnumerable<double> values)
        {
            var list = values.ToList();
            if (list.Count == 0) return 1.0;
            double mean = list.Average();
            return Math.Sqrt(list.Average(v => (v - mean) * (v - mean)));
        }
    }
}
