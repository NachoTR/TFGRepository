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
    //  The vector has a FIXED prefix of 4 dimensions (acoustic + bias) followed
    //  by a DYNAMIC suffix of (numGenres − 1) genre one-hot dimensions. This
    //  layout means the acoustic feature indices never change regardless of how
    //  many musical genres are added to the system.
    //
    //    [0]  TRmid             z-normalised mid-frequency reverberation time
    //    [1]  Gmid              z-normalised mid-frequency strength (dB)
    //    [2]  LF                z-normalised lateral fraction
    //    [3]  bias              always 1
    //    [4 .. 4 + G − 2]      one-hot genre features  (G = number of distinct
    //                           genres found in training data; the last genre in
    //                           ascending ID order is the reference category and
    //                           is dropped to avoid perfect multicollinearity)
    //
    //  The total feature dimension is therefore FeatureDim = 4 + (G − 1).
    //  It is computed fresh on every PredictRanking call from the training data,
    //  so no code change is required when new genres are added to the database.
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
        private const int IdxBias = 3;
        private const int FixedDim = 4;   // dimensions that never change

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

            // z-score normalisation constants across all known rooms
            double trmidMean = rooms.Average(r => r.TRmid);
            double trmidStd = PopStd(rooms.Select(r => r.TRmid));
            double gmidMean = rooms.Average(r => r.Gmid);
            double gmidStd = PopStd(rooms.Select(r => r.Gmid));
            double lfMean = rooms.Average(r => r.LF);
            double lfStd = PopStd(rooms.Select(r => r.LF));

            // 2. Resolve genre for every survey present in training data 
            var surveyGenreKey = trainingRankings
                .Select(r => r.SurveyId)
                .Append(targetSurveyId)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            // Build genre index: surveyId → one-hot column (0-based).
            // The last surveyId in ascending order is the reference category
            // (its column is dropped → maps to -1).
            var genreIndex = surveyGenreKey
                .Take(surveyGenreKey.Count - 1)   // drop reference category
                .Select((id, col) => (id, col))
                .ToDictionary(x => x.id, x => x.col);
            // Reference category surveyId → genreIndex returns -1 (not found)

            int numGenreFeatures = genreIndex.Count;          // G − 1
            int featureDim = FixedDim + numGenreFeatures;

            // 3. Build pairwise training set 
            var pairs = new List<double[]>();

            var byUserSurvey = trainingRankings.GroupBy(r => (r.UserId, r.SurveyId));

            foreach (var group in byUserSurvey)
            {
                int surveyId = group.Key.SurveyId;
                var ranked = group.ToList();

                for (int a = 0; a < ranked.Count - 1; a++)
                    for (int b = a + 1; b < ranked.Count; b++)
                    {
                        // hi = the audio the user preferred (higher rank value)
                        var hi = ranked[a].Rank > ranked[b].Rank ? ranked[a] : ranked[b];
                        var lo = ranked[a].Rank > ranked[b].Rank ? ranked[b] : ranked[a];

                        var phiHi = BuildFeature(hi.AudioId, surveyId, featureDim, genreIndex,
                                                 audioById, roomById,
                                                 trmidMean, trmidStd,
                                                 gmidMean, gmidStd,
                                                 lfMean, lfStd);
                        var phiLo = BuildFeature(lo.AudioId, surveyId, featureDim, genreIndex,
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

            // 4. SGD training 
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

            // 5. Score the 4 target audios 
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
        //
        // Layout (never changes regardless of genre count):
        //   [0] TRmid  [1] Gmid  [2] LF  [3] bias=1  [4..] genre one-hot
        //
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
            phi[IdxBias] = 1.0;

            // Dynamic genre suffix
            // If surveyId maps to a column, set the corresponding one-hot bit.
            // If surveyId is the reference category (not in genreIndex), all
            // genre bits stay 0 — that IS the reference encoding.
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
