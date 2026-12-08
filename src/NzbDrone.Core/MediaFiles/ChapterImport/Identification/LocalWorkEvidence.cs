using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    [Flags]
    public enum EvidenceSources
    {
        None = 0,
        Ids = 1,
        Tags = 2,
        Book = 4,
        Container = 8,
        FileName = 16,
        Folder = 32,
        Consumer = 64
    }

    [Flags]
    public enum EvidenceOverrides
    {
        None = 0,
        Volume = 1,
        Number = 2
    }

    public class LocalWorkEvidence
    {
        public const int MaxValueLength = 200;

        public string Path { get; set; }
        public string FileVersion { get; set; }
        public List<ExternalLink> Links { get; set; } = new();
        public List<string> Isbns { get; set; } = new();
        public string SeriesTitle { get; set; }
        public string SeriesTitleSource { get; set; }
        public List<string> AlternativeSeriesTitles { get; set; } = new();
        public int? SeriesStartYear { get; set; }
        public string WorkTitle { get; set; }
        public int? Volume { get; set; }
        public string Number { get; set; }
        public List<string> Creators { get; set; } = new();
        public string Publisher { get; set; }
        public string Imprint { get; set; }
        public string Language { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? TagPageCount { get; set; }
        public int? PageCount { get; set; }
        public string Format { get; set; }
        public ParsedWorkInfo FileInfo { get; set; }
        public bool HasFileNameTitle { get; set; }
        public string FolderTitle { get; set; }
        public List<ExternalLink> FolderLinks { get; set; } = new();
        public EvidenceSources Sources { get; set; }
        public Dictionary<int, string> ConsumerData { get; set; } = new();
        public EvidenceOverrides Overrides { get; set; }

        public bool HasTagSeries => SeriesTitle.IsNotNullOrWhiteSpace();
        public bool HasTags => (Sources & (EvidenceSources.Tags | EvidenceSources.Book)) != 0;
        public string ParsedTitle => FileInfo?.SeriesTitleInfo?.TitleWithoutYear.IsNotNullOrWhiteSpace() == true ? FileInfo.SeriesTitleInfo.TitleWithoutYear : FileInfo?.SeriesTitle;
        public bool IsNumberless => FileInfo != null && Number == null && !Volume.HasValue &&
                                    FileInfo.VolumeNumbers.Count == 0 &&
                                    (FileInfo.ChapterNumbers == null || FileInfo.ChapterNumbers.Length == 0) &&
                                    (FileInfo.AbsoluteChapterNumbers == null || FileInfo.AbsoluteChapterNumbers.Length == 0);
        public int? ParsedYear => FileInfo?.SeriesTitleInfo?.Year > 0 ? FileInfo.SeriesTitleInfo.Year : null;

        public LocalWorkEvidence Copy()
        {
            var copy = (LocalWorkEvidence)MemberwiseClone();

            copy.Links = Links.JsonClone();
            copy.FileInfo = FileInfo?.JsonClone();
            copy.Isbns = Isbns.ToList();
            copy.AlternativeSeriesTitles = AlternativeSeriesTitles.ToList();
            copy.Creators = Creators.ToList();
            copy.FolderLinks = FolderLinks.JsonClone();
            copy.ConsumerData = new Dictionary<int, string>(ConsumerData);

            return copy;
        }

        public static string Cap(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return null;
            }

            value = value.Trim();

            return value.Length > MaxValueLength ? value[..MaxValueLength] : value;
        }

        public override string ToString()
        {
            return Path;
        }
    }
}
