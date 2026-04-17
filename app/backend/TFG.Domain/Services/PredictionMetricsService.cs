using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Services
{
    // Stateless helpers for computing ranking-quality metrics over 4-item lists.
    // All methods accept dictionaries mapping audioId → rank (1–4).
    public static class PredictionMetricsService
    {
        // MAE (Mean Absolute Error) on rank values ∈ [0, 3].
        public static double ComputeMae(
            Dictionary<int, int> predicted,
            Dictionary<int, int> actual)
        {
            var common = predicted.Keys.Intersect(actual.Keys).ToList();
            if (common.Count == 0) return double.NaN;
            return common.Average(id => Math.Abs(predicted[id] - actual[id]));
        }

        // Spearman rank-correlation coefficient ∈ [−1, 1].
        // Formula: ρ = 1 − 6Σd² / (n(n²−1))  where d = rank difference.
        public static double ComputeSpearman(
            Dictionary<int, int> predicted,
            Dictionary<int, int> actual)
        {
            var ids = predicted.Keys.Intersect(actual.Keys).ToList();
            int n = ids.Count;
            if (n < 2) return double.NaN;

            double sumD2 = ids.Sum(id => Math.Pow(predicted[id] - actual[id], 2));
            return 1.0 - (6.0 * sumD2) / (n * ((long)n * n - 1));
        }

        // Kendall τ-b ∈ [−1, 1].
        // Counts concordant (C) and discordant (D) pairs across all (i,j) pairs.
        // τ-b = (C − D) / sqrt((C+D+T_x)(C+D+T_y))
        // where T_x and T_y count ties in predicted / actual respectively.
        // With 4 distinct ranks there are no ties, so τ-b simplifies to (C−D)/6.
        public static double ComputeKendallTau(
            Dictionary<int, int> predicted,
            Dictionary<int, int> actual)
        {
            var ids = predicted.Keys.Intersect(actual.Keys).ToList();
            int n = ids.Count;
            if (n < 2) return double.NaN;

            int concordant = 0, discordant = 0;
            for (int i = 0; i < n - 1; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int signPred = Math.Sign(predicted[ids[i]] - predicted[ids[j]]);
                    int signActual = Math.Sign(actual[ids[i]] - actual[ids[j]]);
                    if (signPred == 0 || signActual == 0) continue;
                    if (signPred == signActual) concordant++;
                    else discordant++;
                }

            int total = concordant + discordant;
            return total == 0 ? 0.0 : (double)(concordant - discordant) / total;
        }

        // (Top-1 accuracy) Returns true when the audio with rank 4 in actual"
        // also has rank 4 in predicted
        public static bool ComputeTop1(
            Dictionary<int, int> predicted,
            Dictionary<int, int> actual)
        {
            int? bestActual = actual.OrderByDescending(kv => kv.Value).FirstOrDefault().Key;
            int? bestPredicted = predicted.OrderByDescending(kv => kv.Value).FirstOrDefault().Key;
            return bestActual.HasValue && bestPredicted.HasValue && bestActual == bestPredicted;
        }

        // ── Utility ─────────────────────────────────────────────────────────

        // Converts a continuous-score dictionary into a 1–4 rank dictionary
        // (highest score → rank 4).  Ties are broken by audioId (ascending).
        public static Dictionary<int, int> ScoresToRanks(Dictionary<int, double> scores)
        {
            var ordered = scores
                .OrderBy(kv => kv.Value)
                .ThenBy(kv => kv.Key)
                .Select((kv, idx) => (kv.Key, Rank: idx + 1))
                .ToList();

            return ordered.ToDictionary(x => x.Key, x => x.Rank);
        }

        // Converts from domain ranking (where 1 = best) to model ranking (where 4 = best)
        public static Dictionary<int, int> ConvertDomainToModelRanking(Dictionary<int, int> domainRanking)
        {
            return domainRanking.ToDictionary(
                kv => kv.Key,
                kv => 5 - kv.Value);   // 1→4, 2→3, 3→2, 4→1
        }

        // Converts a single rank from domain format (1=best) to model format (4=best)
        public static int ConvertDomainRankToModelRank(int domainRank)
        {
            return 5 - domainRank;     // 1→4, 2→3, 3→2, 4→1
        }
    }
}
