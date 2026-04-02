using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.API.Middleware;
using TFG.Application.Exceptions;

namespace TFG.BackendTests.Unit.API
{
    public class GlobalExceptionMiddlewareTests
    {
        [Fact]
        public async Task Should_Handle_HttpException()
        {
            var context = new DefaultHttpContext();
            var stream = new MemoryStream();
            context.Response.Body = stream;

            var middleware = new GlobalExceptionMiddleware(
                async (ctx) => throw new HttpException(400, "Error", "Desc", "CODE"),
                new LoggerFactory().CreateLogger<GlobalExceptionMiddleware>(),
                Options.Create(new JsonOptions())
            );

            await middleware.Invoke(context);

            Assert.Equal(400, context.Response.StatusCode);
        }

        [Fact]
        public async Task Should_Return_500_On_Unexpected_Error()
        {
            var context = new DefaultHttpContext();
            var stream = new MemoryStream();
            context.Response.Body = stream;

            var middleware = new GlobalExceptionMiddleware(
                async (ctx) => throw new Exception("boom"),
                new LoggerFactory().CreateLogger<GlobalExceptionMiddleware>(),
                Options.Create(new JsonOptions())
            );

            await middleware.Invoke(context);

            Assert.Equal(500, context.Response.StatusCode);
        }
    }
}
