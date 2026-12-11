using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    internal static class GutterNumberExtensions
    {
        public static WorkKind ToWorkKind(this int? kind) => kind switch
        {
            1 => WorkKind.Volume,
            2 => WorkKind.Magazine,
            4 => WorkKind.Chapter,
            5 => WorkKind.PartialChapter,
            _ => WorkKind.Unknown
        };

        public static WorkCollectionMedium ToMedium(this int medium) => medium switch
        {
            1 => WorkCollectionMedium.Paperback,
            2 => WorkCollectionMedium.Hardcover,
            3 => WorkCollectionMedium.Digital,
            4 => WorkCollectionMedium.Print,
            _ => WorkCollectionMedium.Unknown
        };
    }
}
