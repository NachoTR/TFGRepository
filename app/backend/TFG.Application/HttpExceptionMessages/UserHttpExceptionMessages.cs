using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;

namespace TFG.Application.HttpExceptionMessages
{
    internal static class UserHttpExceptionMessages
    {
        public static HttpException NotFound() =>
            new HttpException(404,
                "User not found",
                $"The user was not found",
                "USER_NOT_FOUND");
    }
}
