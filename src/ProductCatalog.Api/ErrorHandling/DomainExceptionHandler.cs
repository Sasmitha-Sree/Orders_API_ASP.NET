using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Api.ErrorHandling;

/// <summary>
/// Translates expected business failures into RFC 9457 problem responses. Anything else is left to the default
/// handler, which logs it and returns a generic 500 without leaking details.
/// </summary>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int StatusCode, string Title)? problem = exception switch
        {
            ProductNotFoundException => (StatusCodes.Status404NotFound, "Product not found"),
            InsufficientStockException => (StatusCodes.Status409Conflict, "Insufficient stock"),
            StockLimitExceededException => (StatusCodes.Status409Conflict, "Stock limit exceeded"),
            _ => null,
        };

        if (problem is not var (statusCode, title))
        {
            return false;
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
            },
        });
    }
}
