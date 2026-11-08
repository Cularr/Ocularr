using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using NUnit.Framework;
using Ocularr.Http.ErrorManagement;

namespace NzbDrone.Api.Test.Http.ErrorManagement;

[TestFixture]
public class InvalidModelStateResponseFixture
{
    private static List<ValidationFailure> GivenFailures(params (string Key, string Message)[] errors)
    {
        var descriptor = new ActionDescriptor
        {
            Parameters = new List<ParameterDescriptor>
            {
                new() { Name = "resource", BindingInfo = new BindingInfo { BindingSource = BindingSource.Body } },
                new() { Name = "moveFiles", BindingInfo = new BindingInfo { BindingSource = BindingSource.Query } }
            }
        };

        var context = new ActionContext(new DefaultHttpContext(), new RouteData(), descriptor);

        foreach (var (key, message) in errors)
        {
            context.ModelState.AddModelError(key, message);
        }

        var result = InvalidModelStateResponse.Create(context);

        return result.Should().BeOfType<BadRequestObjectResult>().Subject
                     .Value.Should().BeAssignableTo<List<ValidationFailure>>().Subject;
    }

    [Test]
    public void should_return_binding_error_as_validation_failure()
    {
        var failures = GivenFailures(("$.foreignSeriesId", "The JSON value could not be converted to System.Guid. Path: $.foreignSeriesId | LineNumber: 0 | BytePositionInLine: 33."));

        failures.Should().ContainSingle();
        failures[0].PropertyName.Should().Be("foreignSeriesId");
        failures[0].ErrorMessage.Should().Be("The JSON value could not be converted to System.Guid.");
    }

    [TestCase("$.tags[0]", "tags[0]")]
    [TestCase("resource", "resource")]
    public void should_strip_json_path_from_property_name(string key, string expected)
    {
        GivenFailures((key, "Invalid")).Should().ContainSingle(f => f.PropertyName == expected);
    }

    [Test]
    public void should_only_return_field_errors_when_body_has_them()
    {
        var failures = GivenFailures(("resource", "The resource field is required."), ("$.foreignSeriesId", "The JSON value could not be converted to System.Guid."));

        failures.Should().ContainSingle().Which.PropertyName.Should().Be("foreignSeriesId");
    }

    [Test]
    public void should_keep_query_errors_next_to_field_errors()
    {
        var failures = GivenFailures(("resource", "The resource field is required."), ("$.foreignSeriesId", "The JSON value could not be converted to System.Guid."), ("moveFiles", "The value 'invalid' is not valid."));

        failures.Select(f => f.PropertyName).Should().BeEquivalentTo("foreignSeriesId", "moveFiles");
    }
}
