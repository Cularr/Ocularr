using System;
using Microsoft.AspNetCore.Mvc;

namespace Ocularr.Http.REST.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public class RestPostByIdAttribute : HttpPostAttribute
    {
    }
}
