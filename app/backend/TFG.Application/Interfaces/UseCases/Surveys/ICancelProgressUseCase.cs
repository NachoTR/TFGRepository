using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;

namespace TFG.Application.Interfaces.UseCases.Surveys
{
    public interface ICancelProgressUseCase
    {
        Task ExecuteAsync(Guid userId, int surveyId);

    }
}
