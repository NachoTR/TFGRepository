using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;

namespace TFG.Application.HttpExceptionMessages
{
    internal static class SurveyHttpExceptionMessages
    {
        public static HttpException NotFound() =>
            new HttpException(404,
                "Survey not found",
                "The requested survey does not exist.",
                "SURVEY_NOT_FOUND");

        public static HttpException NotStarted() =>
            new HttpException(400,
                "Survey not ready to start",
                "Survey not ready to start. Please, execute next-comparison first",
                "SURVEY_NOT_READY_TO_START");
    }
}
