using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.Predictions;

namespace TFG.BackendTests.Unit.Infrastructure.PredictionModels
{
    public static class AlgorithmTestHelpers
    {
        public static readonly int[] AudioIds = { 11, 12, 13, 14 };
        public const int SurveyId = 1;

        // 5 users all prefer: audio 14 > 13 > 12 > 11  (room 4 > 3 > 2 > 1)
        public static List<RankingEntry> ConsistentTrainingData(int numUsers = 5)
        {
            var list = new List<RankingEntry>();
            for (int u = 0; u < numUsers; u++)
            {
                var uid = new Guid($"{u + 1:D8}-0000-0000-0000-000000000000");
                list.Add(new RankingEntry(uid, SurveyId, 11, 1));
                list.Add(new RankingEntry(uid, SurveyId, 12, 2));
                list.Add(new RankingEntry(uid, SurveyId, 13, 3));
                list.Add(new RankingEntry(uid, SurveyId, 14, 4));
            }
            return list;
        }

        // 5 users split 50/50 between two opposite preferences to test uncertainty
        public static List<RankingEntry> ControversialTrainingData()
        {
            var list = new List<RankingEntry>();
            for (int u = 0; u < 4; u++)
            {
                var uid = new Guid($"{u + 1:D8}-0000-0000-0000-000000000000");
                if (u % 2 == 0)
                {
                    list.Add(new RankingEntry(uid, SurveyId, 11, 4));
                    list.Add(new RankingEntry(uid, SurveyId, 14, 1));
                }
                else
                {
                    list.Add(new RankingEntry(uid, SurveyId, 11, 1));
                    list.Add(new RankingEntry(uid, SurveyId, 14, 4));
                }
                list.Add(new RankingEntry(uid, SurveyId, 12, 2));
                list.Add(new RankingEntry(uid, SurveyId, 13, 3));
            }
            return list;
        }

        public static IReadOnlyList<AudioInfo> Audios()
            => new[]
            {
                new AudioInfo(11, SurveyId, 1,1),
                new AudioInfo(12, SurveyId, 2,1),
                new AudioInfo(13, SurveyId, 3,1),
                new AudioInfo(14, SurveyId, 4,1),
            };

        // Target user not in training set
        public static Guid ColdStartUserId
            = new Guid("99000000-0000-0000-0000-000000000000");

        // Target user in training set (user index 0)
        public static Guid WarmUserId
            = new Guid("01000000-0000-0000-0000-000000000000");
    }
}
