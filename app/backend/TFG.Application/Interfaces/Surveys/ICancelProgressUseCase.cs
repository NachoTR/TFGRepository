using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;

namespace TFG.Application.Interfaces.Surveys
{
    public interface ICancelProgressUseCase
    {
        Task ExecuteAsync(int surveyId, CancelProgressRequest request);

    }
}
