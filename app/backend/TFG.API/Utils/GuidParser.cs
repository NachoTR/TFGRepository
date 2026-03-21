using TFG.Application.Exceptions;

namespace TFG.API.Utils
{
    internal class GuidParser
    {
        public static Guid ParseOrThrow(string id)
        {
            if (!Guid.TryParse(id, out var guid))
            {
                throw new HttpException(
                    400,
                    "Invalid id format",
                    "The provided id is not a valid GUID.",
                    "INVALID_ID_FORMAT"
                );
            }

            return guid;
        }

    }
}
