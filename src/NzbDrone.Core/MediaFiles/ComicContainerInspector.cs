using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using MimeDetective;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicContainerInspector
    {
        private static readonly IContentInspector Inspector = new ContentInspectorBuilder
        {
            Definitions = EbookDefinitions.All()
                .Concat(MimeDetective.Definitions.DefaultDefinitions.All())
                .ToImmutableArray()
        }.Build();

        private static readonly HashSet<string> ZipMimeTypes = new()
        {
            "application/zip",
            "application/x-compressed",
            "application/vnd.comicbook+zip"
        };

        public static string GetMimeType(string path)
        {
            return Inspector.Inspect(path).ByMimeType().FirstOrDefault()?.MimeType;
        }

        public static bool IsZip(string path)
        {
            var mimeType = GetMimeType(path);

            return mimeType != null && ZipMimeTypes.Contains(mimeType);
        }
    }
}
