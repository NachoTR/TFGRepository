using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.Exceptions
{
    public class HttpException : Exception
    {
        public int StatusCode { get; }
        public string Title { get; }
        public string ErrorCode { get; }

        public HttpException(int statusCode, string title, string description, string errorCode)
            : base(description)
        {
            StatusCode = statusCode;
            Title = title;
            ErrorCode = errorCode;
        }
    }
}
