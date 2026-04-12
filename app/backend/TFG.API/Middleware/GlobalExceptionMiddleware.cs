using Microsoft.Extensions.Logging;
using System.Text.Json;
using TFG.Application.DTOs.APIs.Responses.Errors;
using TFG.Application.Exceptions;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;

namespace TFG.API.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IOptions<JsonOptions> jsonOptions)
        {
            _next = next;
            _logger = logger;
            _jsonOptions = jsonOptions.Value.JsonSerializerOptions;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (HttpException ex)
            {
                await WriteErrorAsync(context, ex.StatusCode, ex.Title, ex.Message, ex.ErrorCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "A non-controlled exception happened");

                await WriteErrorAsync(
                    context,
                    statusCode: 500,
                    title: "Unexpected error",
                    description: "An unexpected internal error occurred.",
                    errorCode: "UNEXPECTED_ERROR"
                );
            }
        }

        private async Task WriteErrorAsync(HttpContext context, int statusCode, string title, string description, string errorCode)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            var response = new ErrorResponse
            {
                Title = title,
                Description = description,
                ErrorCode = errorCode,
                TraceId = context.TraceIdentifier
            };

            var json = JsonSerializer.Serialize(response, _jsonOptions);
            await context.Response.WriteAsync(json);
        }
    }
}

