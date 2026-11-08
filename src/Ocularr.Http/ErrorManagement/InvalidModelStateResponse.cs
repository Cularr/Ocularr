using System;
using System.Linq;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Ocularr.Http.ErrorManagement
{
    public static class InvalidModelStateResponse
    {
        public static IActionResult Create(ActionContext context)
        {
            var entries = context.ModelState.Where(e => e.Value.Errors.Any()).ToList();

            if (entries.Any(e => e.Key.StartsWith('$')))
            {
                var bodyParameters = context.ActionDescriptor.Parameters
                    .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
                    .Select(p => p.Name)
                    .ToHashSet();

                entries = entries.Where(e => !bodyParameters.Contains(e.Key)).ToList();
            }

            var failures = entries
                .SelectMany(e => e.Value.Errors.Select(error => new ValidationFailure(e.Key.TrimStart('$', '.'), GetMessage(error.ErrorMessage))))
                .ToList();

            return new BadRequestObjectResult(failures);
        }

        private static string GetMessage(string message)
        {
            var index = message.IndexOf(" Path: ", StringComparison.Ordinal);

            return index < 0 ? message : message[..index];
        }
    }
}
