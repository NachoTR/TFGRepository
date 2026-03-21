using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;

namespace TFG.Domain.Interfaces
{
    public interface ISurveyRepository
    {
        Task<Survey?> GetByIdAsync(int surveyId);
        Task<IEnumerable<Survey>> GetAllAsync();
    }
}
