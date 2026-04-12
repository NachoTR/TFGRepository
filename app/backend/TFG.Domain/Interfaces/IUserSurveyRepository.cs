using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;

namespace TFG.Domain.Interfaces
{
    public interface IUserSurveyRepository
    {
        Task AddAsync(UserSurvey userSurvey);
        Task<UserSurvey> GetByIdAsync(Guid userId, int surveyId);
        Task UpdateAsync(UserSurvey userSurvey);
        Task<IEnumerable<UserSurvey>> GetAllByUserIdAsync(Guid userId);
        Task<IEnumerable<UserSurveyRanking>> GetAllRankingsAsync();
    }
}
