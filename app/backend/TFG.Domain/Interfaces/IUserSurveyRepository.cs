using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;

namespace TFG.Domain.Interfaces
{
    public interface IUserSurveyRepository
    {
        Task<UserSurvey> GetByIdAsync(Guid userId, int surveyId);
        Task UpdateAsync(UserSurvey userSurvey);
    }
}
