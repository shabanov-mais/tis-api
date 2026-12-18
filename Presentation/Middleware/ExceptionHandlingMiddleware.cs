using Microsoft.AspNetCore.Diagnostics;
using TaskApi.Business.Exceptions;

namespace TaskApi.Presentation.Middleware;

public static class ExceptionHandlingMiddleware
{
    public static IApplicationBuilder UseApiExceptionHandling(this IApplicationBuilder app)
    {
        return app.UseExceptionHandler(errApp => errApp.Run(async ctx =>
        {
            var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
            ctx.Response.StatusCode = ex switch
            {
                ServiceException serviceException => serviceException.Kind switch
                {
                    ServiceErrorKind.Unauthorized => 401,
                    ServiceErrorKind.Forbidden => 403,
                    ServiceErrorKind.NotFound => 404,
                    ServiceErrorKind.BadRequest => 400,
                    ServiceErrorKind.LockedOut => 423,
                    _ => 500
                },
                KeyNotFoundException => 404,
                UnauthorizedAccessException => 403,
                InvalidOperationException => 400,
                ArgumentException => 400,
                _ => 500
            };
            ctx.Response.ContentType = "application/json";
            if (ex is ServiceException { Errors: not null } serviceError)
                await ctx.Response.WriteAsJsonAsync(new { errors = serviceError.Errors });
            else
                await ctx.Response.WriteAsJsonAsync(new { message = ex?.Message ?? "Xəta baş verdi" });
        }));
    }
}
