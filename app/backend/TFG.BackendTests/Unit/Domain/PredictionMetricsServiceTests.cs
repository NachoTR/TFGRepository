using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Services;

namespace TFG.BackendTests.Unit.Domain
{
    public class PredictionMetricsServiceTests
    {
        // ── ComputeMae ────────────────────────────────────────────────────────

        [Fact]
        public void ComputeMae_PerfectPrediction_ReturnsZero()
        {
            var p = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            Assert.Equal(0.0, PredictionMetricsService.ComputeMae(p, a));
        }

        [Fact]
        public void ComputeMae_OffByOneEverywhere_ReturnsOne()
        {
            // predicted is shifted by 1 for every audio
            var p = new Dictionary<int, int> { { 1, 3 }, { 2, 4 }, { 3, 1 }, { 4, 2 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            // |3-4| + |4-3| + |1-2| + |2-1| = 1+1+1+1 = 4, average = 1.0
            Assert.Equal(1.0, PredictionMetricsService.ComputeMae(p, a));
        }

        [Fact]
        public void ComputeMae_CompletelyReversed_ReturnsMaxError()
        {
            // Reversed: 1↔4 and 2↔3
            var p = new Dictionary<int, int> { { 1, 1 }, { 2, 2 }, { 3, 3 }, { 4, 4 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            // |1-4| + |2-3| + |3-2| + |4-1| = 3+1+1+3 = 8, avg = 2.0
            Assert.Equal(2.0, PredictionMetricsService.ComputeMae(p, a));
        }

        [Fact]
        public void ComputeMae_EmptyIntersection_ReturnsNaN()
        {
            var p = new Dictionary<int, int> { { 10, 4 } };
            var a = new Dictionary<int, int> { { 20, 4 } };

            Assert.True(double.IsNaN(PredictionMetricsService.ComputeMae(p, a)));
        }

        // ── ComputeSpearman ───────────────────────────────────────────────────

        [Fact]
        public void ComputeSpearman_PerfectAgreement_ReturnsOne()
        {
            var p = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            Assert.Equal(1.0, PredictionMetricsService.ComputeSpearman(p, a), precision: 10);
        }

        [Fact]
        public void ComputeSpearman_PerfectDisagreement_ReturnsMinusOne()
        {
            var p = new Dictionary<int, int> { { 1, 1 }, { 2, 2 }, { 3, 3 }, { 4, 4 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            // d = (-3, -1, 1, 3), d² = (9,1,1,9), sum=20
            // ρ = 1 - 6*20 / (4*(16-1)) = 1 - 120/60 = -1
            Assert.Equal(-1.0, PredictionMetricsService.ComputeSpearman(p, a), precision: 10);
        }

        [Fact]
        public void ComputeSpearman_SingleItem_ReturnsNaN()
        {
            var p = new Dictionary<int, int> { { 1, 4 } };
            var a = new Dictionary<int, int> { { 1, 4 } };

            Assert.True(double.IsNaN(PredictionMetricsService.ComputeSpearman(p, a)));
        }

        [Theory]
        [InlineData(new[] { 4, 3, 2, 1 }, new[] { 4, 3, 2, 1 }, 1.0)]   // perfect
        [InlineData(new[] { 4, 3, 1, 2 }, new[] { 4, 3, 2, 1 }, 0.8)]   // one swap
        public void ComputeSpearman_KnownValues(int[] predRanks, int[] actRanks, double expected)
        {
            var audioIds = new[] { 1, 2, 3, 4 };
            var p = new Dictionary<int, int>();
            var a = new Dictionary<int, int>();
            for (int i = 0; i < 4; i++)
            {
                p[audioIds[i]] = predRanks[i];
                a[audioIds[i]] = actRanks[i];
            }

            Assert.Equal(expected, PredictionMetricsService.ComputeSpearman(p, a), precision: 5);
        }

        // ── ComputeKendallTau ─────────────────────────────────────────────────

        [Fact]
        public void ComputeKendallTau_PerfectAgreement_ReturnsOne()
        {
            var p = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            Assert.Equal(1.0, PredictionMetricsService.ComputeKendallTau(p, a), precision: 10);
        }

        [Fact]
        public void ComputeKendallTau_PerfectDisagreement_ReturnsMinusOne()
        {
            var p = new Dictionary<int, int> { { 1, 1 }, { 2, 2 }, { 3, 3 }, { 4, 4 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            // All 6 pairs are discordant
            Assert.Equal(-1.0, PredictionMetricsService.ComputeKendallTau(p, a), precision: 10);
        }

        [Fact]
        public void ComputeKendallTau_SinglePair_ConcordantOrDiscordant()
        {
            // With 2 items the result is +1 or -1
            var p = new Dictionary<int, int> { { 1, 4 }, { 2, 1 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 1 } };

            Assert.Equal(1.0, PredictionMetricsService.ComputeKendallTau(p, a));
        }

        // ── ComputeTop1 ───────────────────────────────────────────────────────

        [Fact]
        public void ComputeTop1_CorrectBestAudio_ReturnsTrue()
        {
            var p = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            Assert.True(PredictionMetricsService.ComputeTop1(p, a));
        }

        [Fact]
        public void ComputeTop1_WrongBestAudio_ReturnsFalse()
        {
            var p = new Dictionary<int, int> { { 1, 1 }, { 2, 4 }, { 3, 2 }, { 4, 3 } }; // predicts audio 2 best
            var a = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } }; // actual: audio 1 best

            Assert.False(PredictionMetricsService.ComputeTop1(p, a));
        }

        // ── ScoresToRanks ─────────────────────────────────────────────────────

        [Fact]
        public void ScoresToRanks_AssignsCorrectRanks()
        {
            var scores = new Dictionary<int, double>
            {
                { 10, 0.9 },  // highest → rank 4
                { 20, 0.7 },  // → rank 3
                { 30, 0.4 },  // → rank 2
                { 40, 0.1 },  // lowest → rank 1
            };

            var ranks = PredictionMetricsService.ScoresToRanks(scores);

            Assert.Equal(4, ranks[10]);
            Assert.Equal(3, ranks[20]);
            Assert.Equal(2, ranks[30]);
            Assert.Equal(1, ranks[40]);
        }

        [Fact]
        public void ScoresToRanks_TiesbrokenByAudioId()
        {
            var scores = new Dictionary<int, double>
            {
                { 10, 1.0 },
                { 20, 1.0 }, // tie → lower audioId gets lower rank
                { 30, 0.5 },
                { 40, 0.0 },
            };

            var ranks = PredictionMetricsService.ScoresToRanks(scores);

            // Both 10 and 20 share score 1.0; 10 < 20 so 10 gets rank 3, 20 gets rank 4
            Assert.Equal(3, ranks[10]);
            Assert.Equal(4, ranks[20]);
        }

        [Fact]
        public void ScoresToRanks_ProducesValidPermutation()
        {
            var scores = new Dictionary<int, double>
            {
                { 1, 3.14 }, { 2, 2.71 }, { 3, 1.41 }, { 4, 0.57 }
            };

            var ranks = PredictionMetricsService.ScoresToRanks(scores);

            Assert.True(TestFactories.IsValidRanking(ranks));
        }
    }
}

