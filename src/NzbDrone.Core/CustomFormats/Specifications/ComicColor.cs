using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.CustomFormats
{
    public enum ComicColor
    {
        [FieldOption(label: "Color")]
        Color = 1,

        [FieldOption(label: "Grayscale")]
        Grayscale = 2,

        [FieldOption(label: "PartialColor")]
        PartialColor = 3
    }
}
