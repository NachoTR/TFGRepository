using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Entities.Surveys;
using Xunit;

namespace TFG.Tests.Domain.Surveys;

// Verifies that the decision-tree algorithm produces the correct absolute ranking
// for every possible initial ordering of 4 audios (24 permutations).
//
// Convention: the audio with the highest ID is considered most preferred.
// This gives a deterministic, well-defined total order for each permutation
// without requiring hard-coded expected values.
public class PermutationCorrectnessTests
{
    private static readonly Dictionary<string, int> ExpectedIterations = new()
    {
        { "1,2,3,4", 5 },
        { "1,2,4,3", 5 }, 
        { "1,3,2,4", 5 },
        { "1,3,4,2", 5 }, 
        { "1,4,2,3", 4 }, 
        { "1,4,3,2", 4 },

        { "2,1,3,4", 5 },
        { "2,1,4,3", 5 }, 
        { "2,3,1,4", 4 }, 
        { "2,3,4,1", 4 },
        { "2,4,1,3", 5 },
        { "2,4,3,1", 5 }, 

        { "3,1,2,4", 5 },
        { "3,1,4,2", 5 }, 
        { "3,2,1,4", 4 }, 
        { "3,2,4,1", 4 },
        { "3,4,1,2", 5 },
        { "3,4,2,1", 5 }, 

        { "4,1,2,3", 4 },
        { "4,1,3,2", 4 },
        { "4,2,1,3", 5 },
        { "4,2,3,1", 5 }, 
        { "4,3,1,2", 5 },
        { "4,3,2,1", 5 }  
    };


    // -----------------------------------------------------------------------
    // Correct absolute order
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(PermutationData.All), MemberType = typeof(PermutationData))]
    public void AllPermutations_ProduceCorrectAbsoluteOrder(List<int> initialOrder)
    {
        // highest ID = most preferred  →  deterministic ground truth
        var preferenceOrder = initialOrder.OrderByDescending(x => x).ToList();

        var survey = SurveyFactory.StartedWithFixedOrder(initialOrder);
        SurveyDriver.Run(survey, preferenceOrder);

        var result = UserSurveyAccessor.Rankings(survey)
                         .OrderBy(r => r.Position)
                         .Select(r => r.AudioId)
                         .ToList();

        Assert.Equal(preferenceOrder, result);
    }

    // -----------------------------------------------------------------------
    // Iteration count: always 4 or 5 steps (never fewer, never more)
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(PermutationData.All), MemberType = typeof(PermutationData))]
    public void AllPermutations_HaveExpectedIterationCount(List<int> initialOrder)
    {
        var preferenceOrder = initialOrder.OrderByDescending(x => x).ToList();
        var survey          = SurveyFactory.StartedWithFixedOrder(initialOrder);

        int steps = SurveyDriver.Run(survey, preferenceOrder);

        var key = string.Join(",", initialOrder);

        Assert.True(ExpectedIterations.ContainsKey(key),
            $"Missing expected iteration mapping for permutation: {key}");

        int expected = ExpectedIterations[key];

        Assert.Equal(expected, steps);
    }

    // -----------------------------------------------------------------------
    // Early termination in exactly 4 steps via transitivity
    //
    // Setup: initialOrder = [1,2,3,4], preferenceOrder = [3,1,2,4]
    //   iter 0: 1 vs 2  → 1 wins  (_winnerAB=1, _loserAB=2)
    //   iter 1: 3 vs 4  → 3 wins  (_winnerCD=3, _loserCD=4)
    //   iter 2: 1 vs 3  → 3 wins  (_top=3, _mid1=1)
    //   iter 3: 2 vs 4  → 2 wins  (_mid2=2, _bottom=4)
    //   TryResolve: IsGreater(1,2)? → loserAB(1)=2 → target found → true
    //   → survey finishes without a 5th comparison
    // -----------------------------------------------------------------------

    [Fact]
    public void EarlyTermination_OccursWhenTransitivityResolvesOrder()
    {
        var initialOrder    = new List<int> { 1, 2, 3, 4 };
        var preferenceOrder = new List<int> { 3, 1, 2, 4 };

        var survey = SurveyFactory.StartedWithFixedOrder(initialOrder);
        int steps  = SurveyDriver.Run(survey, preferenceOrder);

        Assert.Equal(4, steps);

        var result = UserSurveyAccessor.Rankings(survey)
                         .OrderBy(r => r.Position)
                         .Select(r => r.AudioId)
                         .ToList();

        Assert.Equal(preferenceOrder, result);
    }
}
