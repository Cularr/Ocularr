using System.Collections.Generic;
using FluentValidation.Results;

namespace NzbDrone.Core.Comic
{
    public class AddSeriesResult
    {
        public List<Series> Added { get; set; } = new List<Series>();
        public List<ValidationFailure> Refused { get; set; } = new List<ValidationFailure>();
    }
}
