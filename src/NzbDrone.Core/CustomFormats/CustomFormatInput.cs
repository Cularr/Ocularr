using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.CustomFormats
{
    public class CustomFormatInput
    {
        public ParsedWorkInfo ChapterInfo { get; set; }
        public Series Series { get; set; }
        public long Size { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public List<Language> Languages { get; set; }
        public string Filename { get; set; }
        public ReleaseType ReleaseType { get; set; }
        public ComicColorProfile ColorProfile { get; set; }
        public TranslationType TranslationType { get; set; }
        public bool IsUpscaled { get; set; }
        public bool? IsWebtoon { get; set; }
        public bool IsCoverToCover { get; set; }
        public Func<EditionReleaseGroupMode, string> EditionReleaseGroup { get; set; }
        public Lazy<Language> EditionLanguage { get; set; }

        public CustomFormatInput()
        {
            Languages = new List<Language>();
        }

        // public CustomFormatInput(ParsedWorkInfo chapterInfo, Series series)
        // {
        //     ChapterInfo = chapterInfo;
        //     Series = series;
        // }
        //
        // public CustomFormatInput(ParsedWorkInfo chapterInfo, Series series, long size, List<Language> languages)
        // {
        //     ChapterInfo = chapterInfo;
        //     Series = series;
        //     Size = size;
        //     Languages = languages;
        // }
        //
        // public CustomFormatInput(ParsedWorkInfo chapterInfo, Series series, long size, List<Language> languages, string filename)
        // {
        //     ChapterInfo = chapterInfo;
        //     Series = series;
        //     Size = size;
        //     Languages = languages;
        //     Filename = filename;
        // }
    }
}
