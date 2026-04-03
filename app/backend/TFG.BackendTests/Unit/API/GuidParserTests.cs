using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.API.Utils;

namespace TFG.BackendTests.Unit.API
{
    public class GuidParserTests
    {
        [Fact]
        public void ParseOrThrow_ValidGuid_ShouldReturnGuid()
        {
            var guid = Guid.NewGuid();

            var result = GuidParser.ParseOrThrow(guid.ToString());

            Assert.Equal(guid, result);
        }

        [Fact]
        public void ParseOrThrow_InvalidGuid_ShouldThrowHttpException()
        {
            var ex = Assert.Throws<HttpException>(() =>
                GuidParser.ParseOrThrow("invalid-guid")
            );

            Assert.Equal(400, ex.StatusCode);
            Assert.Equal("INVALID_ID_FORMAT", ex.ErrorCode);
        }
    }
}
