using System;
using FluentValidation.Validators;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Validation.Paths
{
    public class SeriesExistsValidator : PropertyValidator
    {
        private readonly ISeriesService _seriesService;

        public SeriesExistsValidator(ISeriesService seriesService)
        {
            _seriesService = seriesService;
        }

        protected override string GetDefaultMessageTemplate() => "This series has already been added";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            var foreignSeriesId = Guid.Parse(context.PropertyValue.ToString());

            return !_seriesService.AllSeriesForeignSeriesIds().ContainsValue(foreignSeriesId);
        }
    }
}
