using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Pniyot.Api.Infrastructure;

public sealed class FluentValidationFilter(IServiceProvider services, ProblemDetailsFactory problemDetailsFactory)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new ModelStateDictionary();

        if (!context.ModelState.IsValid)
        {
            foreach (var (key, entry) in context.ModelState)
            {
                foreach (var error in entry.Errors)
                {
                    errors.AddModelError(ToCamelCase(key), BindingMessage(error));
                }
            }
        }
        else
        {
            foreach (var argument in context.ActionArguments.Values)
            {
                if (argument is null ||
                    services.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
                {
                    continue;
                }

                var result = await validator.ValidateAsync(
                    new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

                foreach (var error in result.Errors)
                {
                    errors.AddModelError(ToCamelCase(error.PropertyName), error.ErrorMessage);
                }
            }
        }

        if (errors.ErrorCount > 0)
        {
            var problem = problemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext, errors, StatusCodes.Status400BadRequest);
            problem.Title = "הקלט שנשלח אינו תקין.";
            context.Result = new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" },
            };
            return;
        }

        await next();
    }

    private static string BindingMessage(ModelError error) =>
        string.IsNullOrEmpty(error.ErrorMessage) ? "הערך אינו תקין." : error.ErrorMessage;

    private static string ToCamelCase(string propertyPath) =>
        string.Join('.', propertyPath.Split('.').Select(part =>
            part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}
