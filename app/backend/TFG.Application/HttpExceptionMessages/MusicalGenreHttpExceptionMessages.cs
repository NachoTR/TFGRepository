using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;

namespace TFG.Application.HttpExceptionMessages
{
    internal static class MusicalGenreHttpExceptionMessages
    {
        public static HttpException InvalidGenres() =>
            new HttpException(400,
                "Invalid musical genres",
                "One or more musical genres do not exist in the database.",
                "INVALID_MUSICAL_GENRES");
    }
}
