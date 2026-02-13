using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser
{
    public static class Parser
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(Parser));

        private static readonly Regex[] ReportTitleRegex = new[]
            {
                // Anime - Absolute Chapter Number + Title + Volume+Chapter
                // Todo: This currently breaks series that start with numbers
//                new Regex(@"^(?:(?<absolutechapter>\d{2,3})(?:_|-|\s|\.)+)+(?<title>.+?)(?:\W|_)+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+)))+)",
//                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Daily chapter with year in series title and air time after date (Plex DVR format)
                new Regex(@"^^(?<title>.+?\((?<titleyear>\d{4})\))[-_. ]+(?<releaseyear>19[4-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])[-_. ]\d{2}[-_. ]\d{2}[-_. ]\d{2}",
                RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Daily chapters without title (2018-10-12, 20181012) (Strict pattern to avoid false matches)
                new Regex(@"^(?<releaseyear>19[6-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])(?!\d)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-Part chapters without a title (S01E05.S01E06)
                new Regex(@"^(?:\W*S(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:e{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-Part chapters without a title (1x05.1x06)
                new Regex(@"^(?:\W*(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters without a title, Multi (S01E04E05, 1x04x05, etc)
                new Regex(@"^(?:S?(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:[-_]|[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))){2,})",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Split chapters (S01E05a, S01E05b, etc)
                new Regex(@"^(?<title>.+?)(?:S?(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:[-_ ]?[ex])(?<chapter>\d{2,3}(?!\d+))(?<splitchapter>[a-d])(?:[ _.])))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters without a title, Single (S01E05, 1x05)
                new Regex(@"^(?:S?(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:[-_ ]?[ex])(?<chapter>\d{2,3}(?!\d+))))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Absolute (Volume+Chapter)
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ])+\((?:S(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:\)(?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Absolute - Volume+Chapter
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ](?<![()\[!]))+(?:S(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:[_. ](?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Volume+Chapter
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+)))+)(?:v\d+)?(?:[_. ](?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Chapter Absolute Chapter Number ([SubGroup] Series Title Chapter 01)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?:Chapter)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Absolute Chapter Number + Volume+Chapter
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<absolutechapter>\d{2,3}(\.\d{1,2})?))+(?:_|-|\s|\.)+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+)))+).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Multi-chapter + optional Absolute Chapter Number
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+))){2,})(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))*.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Single chapter + Absolute Chapter Number
                new Regex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]){1,2}(?<chapter>\d{2}(?!\d+))))(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with trailing number Absolute Chapter Number - Batch separated with tilde
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\s?~\s?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with volume number in brackets Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)[_. ]+?\(Volume[_. ](?<volume>\d+)\)[-_. ]+?(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with trailing 3-digit number and sub title - Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>[^\]]+?)\][-_. ]?(?<title>[^]]+?)(?:[-_. ]{3}?(?<absolutechapter>\d{2}(\.\d{1,2})?(?!-?\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with trailing number Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with trailing number S## (Full volume)
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+(?:S(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?![ex]?\d+))).+?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title with trailing number Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+)[_ ]+)(?:[-_. ]?(?<absolutechapter>\d{3}(\.\d{1,2})?(?!\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title - Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?:[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-])))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Absolute Chapter Number - Absolute Chapter Number (batches without full separator between title and absolute chapter numbers)
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title (Volume only)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ])?(?<title>.+?)[-_. ]+?[\[(](?:S|Volume|Saison|Series|Stagione|Sezon)[-_. ]?(?<volume>\d{1,2}(?![-_. ]?\d+))(?:[-_. )\]]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - [SubGroup] Title Absolute Chapter Number
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+\(?(?:[-_. ]?#?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|-[a-z]+)))+\)?(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter Repeated (S01E05 - S01E06)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:e|[-_. ]e){1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter Repeated (1x05 - 1x06)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Single chapters with a title (S01E05, 1x05, etc) followed by ".5 [SP]"
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+|(?:[ex]|\W[ex]|_|-){1,2}\d+))(?<special>\.5[ .]\[SP\]))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Single chapters with a title (S01E05, 1x05, etc) and trailing info in slashes
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+|(?:[ex]|\W[ex]|_|-){1,2}\d+))).+?(?:\[.+?\])(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Volume ChapterNumber + Absolute Chapter Number [SubGroup]
                new Regex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:[ex]|\W[ex]|-){1,2}(?<chapter>(?<!\d+)\d{2}(?!\d+)))+)[-_. (]+?(?:[-_. ]?(?<absolutechapter>(?<!\d+)\d{3}(\.\d{1,2})?(?!\d+|[pi])))+.+?\[(?<subgroup>.+?)\](?:$|\.mkv)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-Chapter with a title (S01E05E06, S01E05-06, S01E05 E06, etc) and trailing info in slashes
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))+).+?(?:\[.+?\])(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number [SubGroup] [Hash]? (Series Title Chapter 99-100 [RlsGroup] [ABCD1234])
                new Regex(@"^(?<title>.+?)[-_. ]Chapter(?:[-_. ]+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number [SubGroup] [Hash]
                new Regex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{3}(\.\d{1,2})(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number (Year) [SubGroup]
                new Regex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2}(?!\d+))[-_. ](\(\d{4}\))[-_. ]\[(?<subgroup>.+?)\]",
                            RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title with trailing number, Absolute Chapter Number and hash
                new Regex(@"^(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number [Hash]
                new Regex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?[-_. ]+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate AND volume/chapter number, capture volume/chapter only
                new Regex(@"^(?<title>.+?)?\W*(?<releasedate>\d{4}\W+[0-1][0-9]\W+[0-3][0-9])(?!\W+[0-3][0-9])[-_. ](?:s?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:[ex](?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate AND volume/chapter number
                new Regex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:s?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:[ex](?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with absolute chapter number AND releasedate (TJET Wrestling)
                new Regex(@"^(?<title>.+?)?[-_. ](?:e\d{2,3}(?!\d+))[-_. ](?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:\[[a-z]+\])",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Single or multi chapter releases with multiple titles, then volume and chapter numbers after the last title. (Title1 / Title2 / ... / S1E1-2 of 6)
                new Regex(@"^((?<title>.*?)[ ._]\/[ ._])+\(?S(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?E?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?(?:[ ._]of[ ._](?<chaptercount>\d{1,2}))?\)?[ ._][\(\[]",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter with title (S01E99-100, S01E05-06)
                new Regex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+S(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))E(?<chapter>\d{2,3}(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+)))+(?:[-_. ]|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter with title (S01E05-06, S01E05-6)
                new Regex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+S(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))E(?<chapter>\d{1,2}(?!\d+))(?:-(?<chapter>\d{1,2}(?!\d+)))+(?:[-_. ]|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a Chinese title and English title, Single chapters (S01E05, 1x05, etc) & Multi-chapter (S01E05E06, S01E05-06, S01E05 E06, etc)
                new Regex(@"^(?<title>[\u4E00-\u9FCC]+)[_. ](?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a title, Single chapters (S01E05, 1x05, etc) & Multi-chapter (S01E05E06, S01E05-06, S01E05 E06, etc)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a title, 4 digit volume number, Single chapters (S2016E05, etc) & Multi-chapter (S2016E05E06, S2016E05-06, S2016E05 E06, etc)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S(?<volume>(?<!\d+)(?:\d{4})(?!\d+))(?:e|\We|_){1,2}(?<chapter>\d{2,4}(?!\d+))(?:(?:\-|e|\We|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)\W?(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a title, 4 digit volume number, Single chapters (2016x05, etc) & Multi-chapter (2016x05x06, 2016x05-06, 2016x05 x06, etc)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<volume>(?<!\d+)(?:\d{4})(?!\d+))(?:x|\Wx){1,2}(?<chapter>\d{2,4}(?!\d+))(?:(?:\-|x|\Wx|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)\W?(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a title, Single chapters (s01.05)
                new Regex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+S(?<volume>(?<!\d+)(?:\d{2})(?!\d+))(?:\.)(?<chapter>\d{2,3}(?!\d+))(?:[-_. ]|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-volume pack
                new Regex(@"^(?<title>.+?)(Complete Series)?[-_. ]+(?:S|(?:Volume|Saison|Series|Stagione)[_. ])(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:(?:[-_. ]{1}|[-_. ]{3})(?:S|(?:Volume|Saison|Series|Stagione)[_. ])?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))){1,}",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Partial volume pack
                new Regex(@"^(?<title>.+?)(?:\W+S(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))\W+(?:(?:(?:Part|Vol)\W?|(?<!\d+\W+)e|p)(?<volumepart>\d{1,2}(?!\d+)))+)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - 4 digit absolute chapter number in batch (1017-1088) or 1017-1088
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\(?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))[-](?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))\)?",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - 4 digit absolute chapter number
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Mini-Series, treated as volume 1, multi chapters are labelled as E1-E2
                new Regex(@"^(?<title>.+?)(?:[-._ ][e])(?<chapter>\d{2,3}(?!\d+))(?:(?:\-?[e])(?<chapter>\d{2,3}(?!\d+)))+",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 5 digit chapter number with a title
                new Regex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>(?<!\d+)\d{5}(?!\d+)))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 5 digit multi-chapter with a title
                new Regex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:(?:[-_. ]{1,3}ep){1,2}(?<chapter>(?<!\d+)\d{5}(?!\d+)))+",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate and part (2018.04.28.Part.2)
                new Regex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ]+Part[-_. ]?(?<part>[1-9])",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate (2018.04.28)
                new Regex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title 4-digit Absolute Chapter Number [SubGroup]
                new Regex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{4}(?!\d+))[-_. ]\[(?<subgroup>.+?)\]",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Mini-Series with year in title, treated as volume 1, chapters are labelled as Part01, Part 01, Part.1
                new Regex(@"^(?<title>.+?\d{4})(?:\W+(?:(?:Part\W?|e)(?<chapter>\d{1,2}(?!\d+)))+)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 3-digit volume number
                // Single chapter: Title.S001E01
                // Multi chapter: Title.S001E01-E02
                new Regex(@"^(?<title>.+?)[-_. ]+S(?<volume>(?<!\d+)\d{3}(?!\d+))E(?<chapter>(?<!\d+)\d{2}(?!\d+))(?:-[ex](?<chapter>(?<!\d+)\d{2}(?!\d+)))?([_. ]|$)(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Mini-Series, treated as volume 1, chapters are labelled as XofY
                new Regex(@"^(?<title>.+?)(?:\W+(?:(?<chapter>(?<!\d+)\d{1,2}(?!\d+))of\d+)+)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Supports Volume 01 Chapter 03
                new Regex(@"(?:.*(?:\""|^))(?<title>.*?)(?:[-_\W](?<![()\[]))+(?:\W?Volume\W?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)+(?:Chapter\W)(?:[-_. ]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Comic - Vol.N Ch.N (e.g. "Naruto Vol.01 Ch.005.cbz", "Series Vol. 3 Ch. 12")
                new Regex(@"(?:.*(?:\""|^))(?<title>.+?)[-_. ]+(?:Vol(?:ume)?\.?\s*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]+(?:Ch(?:apter)?\.?\s*)(?<absolutechapter>(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Comic - Issue/# number (e.g. "Spider-Man #005.cbz", "Batman Issue 12.cbr")
                new Regex(@"(?:.*(?:\""|^))(?<title>.+?)[-_. ]+(?:#|Issue[-_. ]?)(?<absolutechapter>(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Comic - Vol only release (e.g. "Naruto Vol 01.cbz" → FullVolume)
                new Regex(@"(?:.*(?:\""|^))(?<title>.+?)[-_. ]+(?:Vol(?:ume)?\.?\s*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?![-_. ]*(?:Ch(?:apter)?|#|\d))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Japanese Manga - [第XX話]Title (e.g. "[第213話]ダンダダン")
                new Regex(@"^\[第(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)",
                          RegexOptions.Compiled),

                // Japanese Manga - 【第XX話】Title (e.g. "【第42話】神隠しの楽園")
                new Regex(@"^【第(?<absolutechapter>\d{1,4})話】(?<title>.+?)(?:$|\.)",
                          RegexOptions.Compiled),

                // Japanese Manga - [XX話]Title without 第 (e.g. "[58話]半人前の恋人")
                new Regex(@"^\[(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)",
                          RegexOptions.Compiled),

                // Japanese Manga - Title 第XX-YY巻 volume range (e.g. "合コンに行ったら女がいなかった話 第01-09巻")
                new Regex(@"^(?<title>.+?)[-_. ]+(?:raw[-_. ]+)?第(?<volume>\d{1,3})[-~](?<volume>\d{1,3})巻",
                          RegexOptions.Compiled),

                // Japanese Manga - Title 第XX巻 single volume (e.g. "経験済みなキミと...raw 第07巻")
                new Regex(@"^(?<title>.+?)[-_. ]+(?:raw[-_. ]+)?第(?<volume>\d{1,3})巻",
                          RegexOptions.Compiled),

                // Japanese Manga - Title vol XX-YY (e.g. "Title vol 01-09" or "Title v01-09")
                new Regex(@"^(?<title>.+?)[-_. ]+v(?:ol)?[-_. ]?(?<volume>\d{1,3})[-~](?<volume>\d{1,3})(?:[-_. ]|$)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Japanese Manga - [SubGroup][Title][第XX-YY話] chapter range (e.g. "[千夏字幕組][小市民系列][第01-25話]")
                new Regex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話\]",
                          RegexOptions.Compiled),

                // Japanese Manga - [SubGroup][Title][第XX話] single chapter (e.g. "[千夏字幕組][小市民系列][第01話]")
                new Regex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})話\]",
                          RegexOptions.Compiled),

                // Japanese Manga - Title 第XX話 chapter suffix (e.g. "Title 第01話")
                new Regex(@"^(?<title>.+?)[-_. ]+第(?<absolutechapter>\d{1,4})話",
                          RegexOptions.Compiled),

                // Japanese Manga - Title + Chapter XX-YY (e.g. "Title + 第51-55話")
                new Regex(@"^(?<title>.+?)[-_. ]+\+[-_. ]+第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話",
                          RegexOptions.Compiled),

                // Multi-chapter with chapters in square brackets (Series Title [S01E11E12] or Series Title [S01E11-12])
                new Regex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\[S(?<volume>(?<!\d+)\d{2}(?!\d+))(?:[E-]{1,2}(?<chapter>(?<!\d+)\d{2}(?!\d+)))+\]",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter with chapters in brackets (Series Title (S01E11E12) or Series Title (S01E11-12) or Series Title (S01E1-3 of 12))
                new Regex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\(S(?<volume>(?<!\d+)\d{2}(?!\d+))(?:[E-]{1,2}(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+([._ ]+of[._ ]+[\dx]+)?\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter release with no space between series title and volume (S01E11E12)
                new Regex(@"(?:.*(?:^))(?<title>.*?)S(?<volume>(?<!\d+)\d{2}(?!\d+))(?:E(?<chapter>(?<!\d+)\d{2}(?!\d+)))+",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter with single chapter numbers (S6.E1-E2, S6.E1E2, S6E1E2, etc)
                new Regex(@"^(?<title>.+?)[-_. ]S(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:[-_. ]?[ex]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Single or multi chapter releases with multiple titles, each followed by volume and chapter numbers in brackets
                new Regex(@"^(?<title>.*?)[ ._]\(S(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?E?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?\)(?:[ ._]\/[ ._])(?<title>.*?)[ ._]\(",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Multi-chapter with chapters in brackets (Series Title (S01E11E12) or Series Title (S1E11-12) or Series Title (S1E1-3 of 12))
                new Regex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\(S(?<volume>(?<!\d+)\d{1}(?!\d+))(?:[E-]{1,2}(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+([._ ]+of[._ ]+[\dx]+)?\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Single chapter volume or chapter S1E1 or S1-E1 or S1.Ep1 or S01.Ep.01
                new Regex(@"(?:.*(?:\""|^))(?<title>.*?)(?:\W?|_)S(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?Ep?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 3 digit volume S010E05
                new Regex(@"(?:.*(?:\""|^))(?<title>.*?)(?:\W?|_)S(?<volume>(?<!\d+)\d{3}(?!\d+))(?:\W|_)?E(?<chapter>(?<!\d+)\d{1,2}(?!\d+))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Separated volume and chapter numbers S01 - E01
                new Regex(@"^(?<title>.+?)(?:_|-|\s|\.)+S(?<volume>\d{2}(?!\d+))(\W-\W)E(?<chapter>(?<!\d+)\d{2}(?!\d+))(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Volume and chapter numbers in square brackets (single and multi-chapter)
                // Series Title - [02x01] - Chapter 1
                // Series Title - [02x01x02] - Chapter 1
                new Regex(@"^(?<title>.+?)?(?:[-_\W](?<![()\[!]))+\[(?:s)?(?<volume>(?<!\d+)\d{1,2})(?:(?:[ex])(?<chapter>\d{2}))(?:(?:[-ex]){1,2}(?<chapter>\d{2}))*\].+?(?:\.|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title with volume number - Absolute Chapter Number (Title S01 - EP14)
                new Regex(@"^(?<title>.+?S\d{1,2})[-_. ]{3,}(?:EP)?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - French titles with single chapter numbers, with or without leading sub group ([RlsGroup] Title - Chapter 1)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+?(?:Chapter[-_. ]+?)(?<absolutechapter>\d{1}(\.\d{1,2})?(?!\d+))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Absolute chapter number in square brackets
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\[(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\]",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Japanese variety shows with leading date
                new Regex(@"^(?<releaseyear>\d{2})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ](?<title>.+?)[-_. ](?:Volume[-_. ]?(?<volume>\d{1,2})[-_. ])?(?:ep|#)(?<chapter>\d{2,3})",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Volume only releases followed by year
                new Regex(@"^(?<title>.+?)[-_. ]+?(?:S|Volume|Saison|Series|Stagione)[-_. ]?(?<volume>\d{1,2}(?=[-_. ]\d{4}[-_. ]+))(?<extras>EXTRAS|SUBPACK)?(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Volume only releases
                new Regex(@"^(?<title>.+?)[-_. ]+?(?:S|Volume|Saison|Series|Stagione)[-_. ]?(?<volume>\d{1,2}(?![-_. ]?\d+))(?:[-_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 4 digit volume only releases
                new Regex(@"^(?<title>.+?)[-_. ]+?(?:S|Volume|Saison|Series|Stagione)[-_. ]?(?<volume>\d{4}(?![-_. ]?\d+))(\W+|_|$)(?<extras>EXTRAS|SUBPACK)?(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Spanish tracker releases
                new Regex(@"^(?<title>.+?)(?:(?:[-_. ]+?Temporada.+?|\[.+?\])\[Cap)(?:[-_. ]+(?<volume>(?<!\d+)\d{1,2})(?<chapter>(?<!e|x)(?:[1-9][0-9]|[0][1-9])))+(?:\])",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Supports 103/113 naming
                new Regex(@"^(?<title>.+?)?(?:(?:[_.-](?<![()\[!]))+(?<volume>(?<!\d+)[1-9])(?<chapter>[1-9][0-9]|[0][1-9])(?![a-z]|\d+))+(?:[_.]|$)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 4 digit chapter number
                // Chapters without a title, Single (S01E05, 1x05) AND Multi (S01E04E05, 1x04x05, etc)
                new Regex(@"^(?:S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{4}(?!\d+|i|p)))+)(\W+|_|$)(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // 4 digit chapter number
                // Chapters with a title, Single chapters (S01E05, 1x05, etc) & Multi-chapter (S01E05E06, S01E05-06, S01E05 E06, etc)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]|\d{1,2}-))+S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{4}(?!\d+|i|p)))+)\W?(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Turkish tracker releases (01 BLM, 3. Blm, 04.Bolum, etc)
                new Regex(@"^(?<title>.+?)[_. ](?<absolutechapter>\d{1,4})(?:[_. ]+)(?:BLM|B[oö]l[uü]m)", RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate (04.28.2018)
                new Regex(@"^(?<title>.+?)?\W*(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate (28.04.2018)
                new Regex(@"^(?<title>.+?)?\W*(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with releasedate (20180428)
                new Regex(@"^(?<title>.+?)?\W*(?<!\d+)(?<releaseyear>\d{4})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?!\d+)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number (E195 or E1206)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:e|ep)(?<absolutechapter>(\d{3}|\d{4})(\.\d{1,2})?))+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Daily chapters that use short month format instead of number
                new Regex(@"^(?<title>.+?)[-_. ]+(?<releaseday>[1-2]\d|3[01]|[1-9])(?:th|st|rd)[-_. ](?<shortreleasemonth>jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[-_. ](?<releaseyear>19[4-9]\d|20\d\d)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Supports 1103/1113 naming
                new Regex(@"^(?<title>.+?)?(?:(?:[-_. ](?<![()\[!]))*(?<!\d{1,2}-)(?<volume>(?<!\d+|\(|\[|e|x)\d{2})(?<chapter>(?<!e|x)(?:[1-9][0-9]|[0][1-9])(?!p|i|\d+|\)|\]|\W\d+|\W(?:e|ep|x)\d+)))+([-_. ]+|$)(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Dutch/Flemish release titles
                new Regex(@"^(?<title>.+?)[-_. ](?:Se\.(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:[-_ ]?afl\.)(?<chapter>\d{1,3}(?!\d+))(?:(?:[-]|[-_ ]en[-_ ])(?<chapter>\d{1,3}(?!\d+)))*))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with single digit chapter number (S01E1, S01E5E6, etc)
                new Regex(@"^(?<title>.*?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|[ex]){1,2}(?<chapter>\d{1}))+)+(\W+|_|$)(?!\\)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // iTunes Volume 1\05 Title (Quality).ext
                new Regex(@"^(?:Volume(?:_|-|\s|\.)(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:_|-|\s|\.)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // iTunes 1-05 Title (Quality).ext
                new Regex(@"^(?:(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+))))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Mini-Series, treated as volume 1, chapters are labelled as Part01, Part 01, Part.1
                new Regex(@"^(?<title>.+?)(?:\W+(?:(?:(?<!\()Part\W?|(?<!\d+\W+)e)(?<chapter>\d{1,2}(?!\d+|\))))+)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Mini-Series, treated as volume 1, chapters are labelled as Part One/Two/Three/...Nine, Part.One, Part_One
                new Regex(@"^(?<title>.+?)(?:\W+(?:Part[-._ ](?<chapter>One|Two|Three|Four|Five|Six|Seven|Eight|Nine)(?>[-._ ])))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime Range - Title Absolute Chapter Number (ep01-12)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:_|\s|\.)+(?:e|ep)(?<absolutechapter>\d{2,3}(\.\d{1,2})?)-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number (e66)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:e|ep)(?<absolutechapter>\d{2,4}(\.\d{1,2})?))+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Chapter Absolute Chapter Number (Series Title Chapter 01)
                new Regex(@"^(?<title>.+?)[-_. ](?:Chapter)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime Range - Title Absolute Chapter Number (1 or 2 digit absolute chapter numbers in a range, 1-10)
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[_. ]+(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+))-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Chapter/Episodio Absolute Chapter Number
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+(?:Chapter|Episodio)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title [Absolute Chapter Number] from AniLibriaTV
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:[-_. ]\[)(?:(?:-?)(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+(?:\][-_. ]).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Simple volume releases in the format 'Series (year) - Temporada volume'
                new Regex(@"^(?<title>.+?)[_. ]-[_. ](?:Temporada)[-_. ]?(?<volume>\d{1,2}(?![_. ]?\d+))(?:[_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title Absolute Chapter Number
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime - Title {Absolute Chapter Number}
                new Regex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Extant, terrible multi-chapter naming (extant.10708.hdtv-lol.mp4)
                new Regex(@"^(?<title>.+?)[-_. ](?<volume>[0]?\d?)(?:(?<chapter>\d{2}){2}(?!\d+))[-_. ]",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters without a title, Single chapter numbers (S1E1, 1x1)
                new Regex(@"^(?:S?(?<volume>(?<!\d+)(?:\d{1,2}|\d{4})(?!\d+))(?:(?:[-_ ]?[ex])(?<chapter>\d{1}(?!\d+))))",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Anime OVA special
                new Regex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:[-_. ]+(?<special>special|ova|ovd|ncop|nced)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),

                // Chapters with a title, 3 digit volume number, Single chapters (S001E05, 1x05, etc) & Multi-chapter (S001E05E06, S001E05-06, S001E05 E06, etc)
                new Regex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{3})(?!\d+))(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),
            };

        private static readonly Regex[] SpecialChapterTitleRegex = new Regex[]
            {
                new Regex(@"\.S\d+E00\.(?<chaptertitle>.+?)(?:\.(?:720p|1080p|2160p|HDTV|WEB|WEBRip|WEB-DL)\.|$)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled),

                new Regex(@"\.S\d+\.Special\.(?<chaptertitle>.+?)(?:\.(?:720p|1080p|2160p|HDTV|WEB|WEBRip|WEB-DL)\.|$)",
                          RegexOptions.IgnoreCase | RegexOptions.Compiled)
            };

        private static readonly Regex[] RejectHashedReleasesRegexes = new Regex[]
            {
                // Generic match for md5 and mixed-case hashes.
                new Regex(@"^[0-9a-zA-Z]{32}", RegexOptions.Compiled),

                // Generic match for shorter lower-case hashes.
                new Regex(@"^[a-z0-9]{24}$", RegexOptions.Compiled),

                // Format seen on some NZBGeek releases
                // Be very strict with these coz they are very close to the valid 101 ep numbering.
                new Regex(@"^[A-Z]{11}\d{3}$", RegexOptions.Compiled),
                new Regex(@"^[a-z]{12}\d{3}$", RegexOptions.Compiled),

                // Backup filename (Unknown origins)
                new Regex(@"^Backup_\d{5,}S\d{2}-\d{2}$", RegexOptions.Compiled),

                // 123 - Started appearing December 2014
                new Regex(@"^123$", RegexOptions.Compiled),

                // abc - Started appearing January 2015
                new Regex(@"^abc$", RegexOptions.Compiled | RegexOptions.IgnoreCase),

                // abc - Started appearing 2020
                new Regex(@"^abc[-_. ]xyz", RegexOptions.Compiled | RegexOptions.IgnoreCase),

                // b00bs - Started appearing January 2015
                new Regex(@"^b00bs$", RegexOptions.Compiled | RegexOptions.IgnoreCase),

                // 170424_26 - Started appearing August 2018
                new Regex(@"^\d{6}_\d{2}$"),

                // additional Generic match for mixed-case hashes. - Started appearing Dec 2020
                new Regex(@"^[0-9a-zA-Z]{30}", RegexOptions.Compiled),

                // additional Generic match for mixed-case hashes. - Started appearing Jan 2021
                new Regex(@"^[0-9a-zA-Z]{26}", RegexOptions.Compiled),

                // additional Generic match for mixed-case hashes. - Started appearing Jan 2021
                new Regex(@"^[0-9a-zA-Z]{39}", RegexOptions.Compiled),

                // additional Generic match for mixed-case hashes. - Started appearing Jan 2021
                new Regex(@"^[0-9a-zA-Z]{24}", RegexOptions.Compiled),
            };

        private static readonly Regex[] VolumeFolderRegexes = new Regex[]
            {
                new Regex(@"^(Volume[ ._-]*\d+|Specials)$", RegexOptions.Compiled)
            };

        // Regex to detect whether the title was reversed.
        private static readonly Regex ReversedTitleRegex = new Regex(@"(?:^|[-._ ])(p027|p0801|\d{2,3}E-?\d{2}S)[-._ ]", RegexOptions.Compiled);

        private static readonly Regex AnimeVolumeReleaseMetadataRegex = new Regex(@"\[[^\[\]]+\]|\([^()]+\)|\{[^{}]+\}", RegexOptions.Compiled);

        private static readonly Regex AnimeSpecialMarkerRegex = new Regex(@"\b(special|ova|ovd|ncop|nced)\b",
                                                                          RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly RegexReplace NormalizeRegex = new RegexReplace(@"((?:\b|_)(?<!^)([aà](?!$)|an|the|and|or|of)(?!$)(?:\b|_))|\W|_",
                                                                string.Empty,
                                                                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PercentRegex = new Regex(@"(?<=\b\d+)%", RegexOptions.Compiled);

        private static readonly RegexReplace SimpleTitleRegex = new RegexReplace(@"(?:(480|540|576|720|1080|1440|2160)[ip]|[xh][\W_]?26[456]|DD\W?5\W1|[<>?*]|848x480|1280x720|1920x1080|3840x2160|4096x2160|(?<![a-f0-9])(8|10)[ -]?(b(?![a-z0-9])|bit))\s*?",
                                                                string.Empty,
                                                                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Valid TLDs http://data.iana.org/TLD/tlds-alpha-by-domain.txt

        private static readonly Regex SixDigitReleaseDateRegex = new Regex(@"(?<=[_.-])(?<releasedate>(?<!\d)(?<releaseyear>[1-9]\d{1})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9]))(?=[_.-])",
                                                                        RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex CleanQualityBracketsRegex = new Regex(@"\[[a-z0-9 ._-]+\]$",
                                                                   RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex YearInTitleRegex = new Regex(@"^(?<title>.+?)[-_. ]+?[\(\[]?(?<year>\d{4})[\]\)]?",
                                                                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex TitleComponentsRegex = new Regex(@"^(?:(?<title>.+?) \((?<title>.+?)\)|(?<title>.+?) \| (?<title>.+?)|(?<title>.+?) AKA (?<title>.+?)|(?<title>.+?) / (?<title>.+?))$",
                                                                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PartRegex = new Regex(@"\(\d+\)$", RegexOptions.Compiled);
        private static readonly Regex PunctuationRegex = new Regex(@"[^\w\s]", RegexOptions.Compiled);
        private static readonly Regex ArticleWordRegex = new Regex(@"^(a|an|the)\s", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SpecialChapterWordRegex = new Regex(@"\b(part|special|edition|christmas)\b\s?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DuplicateSpacesRegex = new Regex(@"\s{2,}", RegexOptions.Compiled);
        private static readonly Regex VolumeFolderRegex = new Regex(@"^(?:S|Volume|Saison|Series|Stagione|Sezon)[-_. ]*(?<volume>(?<!\d+)\d{1,4}(?!\d+))(?:[_. ]+(?!\d+)|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SimpleChapterNumberRegex = new Regex(@"^[ex]?(?<chapter>(?<!\d+)\d{1,3}(?!\d+))(?:[ex-](?<chapter>(?<!\d+)\d{1,3}(?!\d+)))?(?:[_. ](?!\d+)(?<remaining>.+)|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex RequestInfoRegex = new Regex(@"^(?:\[.+?\])+", RegexOptions.Compiled);

        private static readonly string[] Numbers = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };

        private static readonly Regex MultiRegex = new(@"[-_. \[](?<multi>multi|multilang|multilanguage)[-_. \]]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, int> ShortMonths = new()
        {
            { "jan", 1 },
            { "feb", 2 },
            { "mar", 3 },
            { "apr", 4 },
            { "may", 5 },
            { "jun", 6 },
            { "jul", 7 },
            { "aug", 8 },
            { "sep", 9 },
            { "oct", 10 },
            { "nov", 11 },
            { "dec", 12 },
        };

        public static ParsedChapterInfo ParsePath(string path)
        {
            var fileInfo = new FileInfo(path);
            var fileName = fileInfo.Name;

            foreach (var replace in ParserCommon.PathPreSubstitutionRegex)
            {
                if (replace.TryReplace(ref fileName))
                {
                    Logger.Trace($"Replace regex: {replace}");
                    Logger.Debug("Substituted with " + fileName);
                }
            }

            var result = ParseTitle(fileName);

            // Parse using the folder and file separately, but combine if they both parse correctly.
            var chapterNumberMatch = SimpleChapterNumberRegex.Match(fileName);

            if (chapterNumberMatch.Success && fileInfo.Directory?.Name != null && (result == null || result.IsMiniSeries || result.AbsoluteChapterNumbers.Any()))
            {
                var volumeMatch = VolumeFolderRegex.Match(fileInfo.Directory.Name);

                if (volumeMatch.Success && volumeMatch.Groups["volume"].Success)
                {
                    var chapterCaptures = chapterNumberMatch.Groups["chapter"].Captures.Cast<Capture>().ToList();
                    var first = ParseNumber(chapterCaptures.First().Value);
                    var last = ParseNumber(chapterCaptures.Last().Value);
                    var pathTitle = $"S{volumeMatch.Groups["volume"].Value}E{first:00}";

                    if (first != last)
                    {
                        pathTitle += $"-E{last:00}";
                    }

                    if (chapterNumberMatch.Groups["remaining"].Success)
                    {
                        pathTitle += $" {chapterNumberMatch.Groups["remaining"].Value}";
                    }

                    var parsedFileInfo = ParseTitle(pathTitle);

                    Logger.Debug("Chapter parsed from file and folder names. {0}", parsedFileInfo);

                    return parsedFileInfo;
                }
            }

            if (result == null && int.TryParse(Path.GetFileNameWithoutExtension(fileName), out var number))
            {
                Logger.Debug("Attempting to parse chapter info using directory and file names. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name);

                if (result != null && result.AbsoluteChapterNumbers.Contains(number))
                {
                    result.AbsoluteChapterNumbers = new[] { number };
                }
                else if (result != null && result.ChapterNumbers.Contains(number))
                {
                    result.ChapterNumbers = new[] { number };
                }
                else
                {
                    result = null;
                }
            }

            // TODO: Skip for anime specials

            if (result == null)
            {
                Logger.Debug("Attempting to parse chapter info using combined directory and file names. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name + " " + fileName);
            }

            if (result == null)
            {
                Logger.Debug("Attempting to parse chapter info using directory name. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name + fileInfo.Extension);
            }

            return result;
        }

        public static string SimplifyTitle(string title)
        {
            if (!ValidateBeforeParsing(title))
            {
                return title;
            }

            Logger.Debug("Parsing string '{0}'", title);

            if (ReversedTitleRegex.IsMatch(title))
            {
                var titleWithoutExtension = FileExtensions.RemoveFileExtension(title).ToCharArray();
                Array.Reverse(titleWithoutExtension);

                title = string.Concat(new string(titleWithoutExtension), title.AsSpan(titleWithoutExtension.Length));

                Logger.Debug("Reversed name detected. Converted to '{0}'", title);
            }

            var simpleTitle = title;

            simpleTitle = ParserCommon.WebsitePrefixRegex.Replace(simpleTitle);
            simpleTitle = ParserCommon.WebsitePostfixRegex.Replace(simpleTitle);
            simpleTitle = ParserCommon.CleanTorrentSuffixRegex.Replace(simpleTitle);

            return simpleTitle;
        }

        public static ParsedChapterInfo ParseTitle(string title)
        {
            try
            {
                if (!ValidateBeforeParsing(title))
                {
                    return null;
                }

                Logger.Debug("Parsing string '{0}'", title);

                if (ReversedTitleRegex.IsMatch(title))
                {
                    var titleWithoutExtension = FileExtensions.RemoveFileExtension(title).ToCharArray();
                    Array.Reverse(titleWithoutExtension);

                    title = string.Concat(new string(titleWithoutExtension), title.AsSpan(titleWithoutExtension.Length));

                    Logger.Debug("Reversed name detected. Converted to '{0}'", title);
                }

                var releaseTitle = FileExtensions.RemoveFileExtension(title);

                releaseTitle = releaseTitle.Replace("【", "[").Replace("】", "]");

                foreach (var replace in ParserCommon.PreSubstitutionRegex)
                {
                    if (replace.TryReplace(ref releaseTitle))
                    {
                        Logger.Trace($"Replace regex: {replace}");
                        Logger.Debug("Substituted with " + releaseTitle);
                    }
                }

                var simpleTitle = SimpleTitleRegex.Replace(releaseTitle);

                // TODO: Quick fix stripping [url] - prefixes and postfixes.
                simpleTitle = ParserCommon.WebsitePrefixRegex.Replace(simpleTitle);
                simpleTitle = ParserCommon.WebsitePostfixRegex.Replace(simpleTitle);
                simpleTitle = ParserCommon.CleanTorrentSuffixRegex.Replace(simpleTitle);

                simpleTitle = CleanQualityBracketsRegex.Replace(simpleTitle, m =>
                {
                    if (QualityParser.ParseQualityName(m.Value).Quality != Qualities.Quality.Unknown)
                    {
                        return string.Empty;
                    }

                    return m.Value;
                });

                var sixDigitReleaseDateMatch = SixDigitReleaseDateRegex.Match(simpleTitle);
                if (sixDigitReleaseDateMatch.Success)
                {
                    var releaseyear = sixDigitReleaseDateMatch.Groups["releaseyear"].Value;
                    var releasemonth = sixDigitReleaseDateMatch.Groups["releasemonth"].Value;
                    var releaseday = sixDigitReleaseDateMatch.Groups["releaseday"].Value;

                    if (releasemonth != "00" || releaseday != "00")
                    {
                        var fixedDate = string.Format("20{0}.{1}.{2}", releaseyear, releasemonth, releaseday);

                        simpleTitle = simpleTitle.Replace(sixDigitReleaseDateMatch.Groups["releasedate"].Value, fixedDate);
                    }
                }

                foreach (var regex in ReportTitleRegex)
                {
                    var match = regex.Matches(simpleTitle);

                    if (match.Count != 0)
                    {
                        Logger.Trace(regex);
                        try
                        {
                            var result = ParseMatchCollection(match, releaseTitle);

                            if (result != null)
                            {
                                if (result.FullVolume && result.ReleaseTokens.ContainsIgnoreCase("Special"))
                                {
                                    result.FullVolume = false;
                                    result.Special = true;
                                }

                                result.Languages = LanguageParser.ParseLanguages(result.ReleaseTokens);
                                Logger.Debug("Languages parsed: {0}", string.Join(", ", result.Languages));

                                result.Quality = QualityParser.ParseQuality(title);
                                Logger.Debug("Quality parsed: {0}", result.Quality);

                                result.ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle);

                                var subGroup = GetSubGroup(match);
                                if (!subGroup.IsNullOrWhiteSpace())
                                {
                                    result.ReleaseGroup = subGroup;
                                }

                                Logger.Debug("Release Group parsed: {0}", result.ReleaseGroup);

                                result.ReleaseHash = GetReleaseHash(match);
                                if (!result.ReleaseHash.IsNullOrWhiteSpace())
                                {
                                    Logger.Debug("Release Hash parsed: {0}", result.ReleaseHash);
                                }

                                return result;
                            }
                        }
                        catch (InvalidDateException ex)
                        {
                            Logger.Debug(ex, ex.Message);
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!title.ToLower().Contains("password") && !title.ToLower().Contains("yenc"))
                {
                    Logger.Error(e, "An error has occurred while trying to parse {0}", title);
                }
            }

            Logger.Debug("Unable to parse {0}", title);
            return null;
        }

        public static ParsedChapterInfo ParseVolumeTitle(string title)
        {
            var releaseTitle = FileExtensions.RemoveFileExtension(title);

            if (AnimeSpecialMarkerRegex.IsMatch(releaseTitle))
            {
                return null;
            }

            // Anime volume packs are commonly named after the volume's own title with no volume or
            // chapter numbers. ParsingService will determine the correct series and volume number
            // from scene mappings.
            var seriesTitle = AnimeVolumeReleaseMetadataRegex.Replace(releaseTitle, " ");
            seriesTitle = DuplicateSpacesRegex.Replace(seriesTitle, " ");
            seriesTitle = seriesTitle.Trim();

            // If any brackets remain we were unable to extract the volume title correctly.
            if (seriesTitle.IsNullOrWhiteSpace() || seriesTitle.IndexOfAny(['[', ']', '(', ')', '{', '}']) >= 0)
            {
                return null;
            }

            var result = new ParsedChapterInfo
            {
                ReleaseTitle = releaseTitle,
                SeriesTitle = seriesTitle,
                SeriesTitleInfo = new SeriesTitleInfo
                {
                    Title = seriesTitle,
                    TitleWithoutYear = seriesTitle
                },
                VolumeNumber = null,
                ChapterNumbers = [],
                AbsoluteChapterNumbers = [],
                FullVolume = true,
                IsVolumeTitle = true,
                Languages = LanguageParser.ParseLanguages(releaseTitle),
                Quality = QualityParser.ParseQuality(title),
                ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle)
            };

            Logger.Debug("Title only parse. {0}", result);

            return result;
        }

        public static string ParseSeriesName(string title)
        {
            Logger.Debug("Parsing string '{0}'", title);

            var parseResult = ParseTitle(title);

            if (parseResult == null)
            {
                return CleanSeriesTitle(title);
            }

            return parseResult.SeriesTitle;
        }

        public static string CleanSeriesTitle(this string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return title;
            }

            // If Title only contains numbers return it as is.
            if (long.TryParse(title, out _))
            {
                return title;
            }

            // Replace `%` with `percent` to deal with the 3% case
            title = PercentRegex.Replace(title, "percent");

            return NormalizeRegex.Replace(title).ToLowerInvariant().RemoveDiacritics();
        }

        public static string NormalizeChapterTitle(string title)
        {
            var match = SpecialChapterTitleRegex
                        .Select(v => v.Match(title))
                        .FirstOrDefault(v => v.Success);

            if (match != null)
            {
                title = match.Groups["chaptertitle"].Value;
            }

            // Disabled, Until we run into specific testcases for the removal of these words.
            // title = SpecialChapterWordRegex.Replace(title, string.Empty);

            title = PartRegex.Replace(title, "");
            title = PunctuationRegex.Replace(title, " ");
            title = DuplicateSpacesRegex.Replace(title, " ");

            return title.Trim().ToLower();
        }

        public static string NormalizeTitle(string title)
        {
            title = PunctuationRegex.Replace(title, string.Empty);
            title = ArticleWordRegex.Replace(title, string.Empty);
            title = DuplicateSpacesRegex.Replace(title, " ");

            return title.Trim().ToLower();
        }

        public static string NormalizeImdbId(string imdbId)
        {
            var imdbRegex = new Regex(@"^(\d{1,10}|(tt)\d{1,10})$");

            if (!imdbRegex.IsMatch(imdbId))
            {
                return null;
            }

            if (imdbId.Length > 2)
            {
                imdbId = imdbId.Replace("tt", "").PadLeft(7, '0');
                return $"tt{imdbId}";
            }

            return null;
        }

        public static string RemoveFileExtension(string title)
        {
            return FileExtensions.RemoveFileExtension(title);
        }

        public static bool HasMultipleLanguages(string title)
        {
            return MultiRegex.IsMatch(title);
        }

        private static SeriesTitleInfo GetSeriesTitleInfo(string title, MatchCollection matchCollection)
        {
            var seriesTitleInfo = new SeriesTitleInfo();
            seriesTitleInfo.Title = title;

            var match = YearInTitleRegex.Match(title);

            if (!match.Success)
            {
                seriesTitleInfo.TitleWithoutYear = title;
            }
            else
            {
                seriesTitleInfo.TitleWithoutYear = match.Groups["title"].Value;
                seriesTitleInfo.Year = Convert.ToInt32(match.Groups["year"].Value);
            }

            var matchComponents = TitleComponentsRegex.Match(seriesTitleInfo.TitleWithoutYear);

            if (matchComponents.Success)
            {
                seriesTitleInfo.AllTitles = matchComponents.Groups["title"].Captures.OfType<Capture>().Select(v => v.Value).ToArray();
            }
            else if (matchCollection[0].Groups["title"].Captures.Count > 1)
            {
                seriesTitleInfo.AllTitles = matchCollection[0].Groups["title"].Captures.Select(c => c.Value.Replace('.', ' ').Replace('_', ' ')).ToArray();
            }

            return seriesTitleInfo;
        }

        private static ParsedChapterInfo ParseMatchCollection(MatchCollection matchCollection, string releaseTitle)
        {
            var seriesName = matchCollection[0].Groups["title"].Value.Replace('.', ' ').Replace('_', ' ');
            seriesName = RequestInfoRegex.Replace(seriesName, "").Trim(' ');

            int.TryParse(matchCollection[0].Groups["releaseyear"].Value, out var releaseyear);

            var lastVolumeChapterStringIndex = matchCollection[0].Groups["title"].EndIndex();

            ParsedChapterInfo result;

            if (releaseyear < 1900)
            {
                result = new ParsedChapterInfo
                {
                    ReleaseTitle = releaseTitle,
                    VolumeNumber = 0,
                    ChapterNumbers = Array.Empty<int>(),
                    AbsoluteChapterNumbers = Array.Empty<int>()
                };

                foreach (Match matchGroup in matchCollection)
                {
                    var chapterCaptures = matchGroup.Groups["chapter"].Captures.Cast<Capture>().ToList();
                    var absoluteChapterCaptures = matchGroup.Groups["absolutechapter"].Captures.Cast<Capture>().ToList();

                    // Allows use to return a list of 0 chapters (We can handle that as a full volume release)
                    if (chapterCaptures.Any())
                    {
                        var first = ParseNumber(chapterCaptures.First().Value);
                        var last = ParseNumber(chapterCaptures.Last().Value);

                        if (first > last)
                        {
                            return null;
                        }

                        var count = last - first + 1;
                        result.ChapterNumbers = Enumerable.Range(first, count).ToArray();

                        lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, chapterCaptures.Last().EndIndex());

                        if (matchGroup.Groups["special"].Success)
                        {
                            result.Special = true;
                        }

                        if (matchGroup.Groups["splitchapter"].Success)
                        {
                            result.IsSplitChapter = true;
                        }
                    }

                    if (absoluteChapterCaptures.Any())
                    {
                        var first = ParseDecimal(absoluteChapterCaptures.First().Value);
                        var last = ParseDecimal(absoluteChapterCaptures.Last().Value);

                        if (first > last)
                        {
                            return null;
                        }

                        if ((first % 1) != 0 || (last % 1) != 0)
                        {
                            if (absoluteChapterCaptures.Count != 1)
                            {
                                return null; // Multiple matches not allowed for specials
                            }

                            result.SpecialAbsoluteChapterNumbers = new decimal[] { first };
                            result.Special = true;

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, absoluteChapterCaptures.First().EndIndex());
                        }
                        else
                        {
                            var count = last - first + 1;
                            result.AbsoluteChapterNumbers = Enumerable.Range((int)first, (int)count).ToArray();

                            if (matchGroup.Groups["special"].Success)
                            {
                                result.Special = true;
                            }

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, absoluteChapterCaptures.Last().EndIndex());
                        }
                    }

                    if (!chapterCaptures.Any() && !absoluteChapterCaptures.Any())
                    {
                        // Check to see if this is an "Extras" or "SUBPACK" release, if it is, set
                        // IsVolumeExtra so they can be filtered out
                        if (!matchCollection[0].Groups["extras"].Value.IsNullOrWhiteSpace())
                        {
                            result.IsVolumeExtra = true;
                        }

                        // Partial volume packs will have a volumepart group so they can be differentiated
                        // from a full volume/single chapter release
                        var volumePart = matchCollection[0].Groups["volumepart"].Value;

                        if (volumePart.IsNotNullOrWhiteSpace())
                        {
                            result.VolumePart = Convert.ToInt32(volumePart);
                            result.IsPartialVolume = true;
                        }
                        else if (matchCollection[0].Groups["special"].Success)
                        {
                            result.Special = true;
                        }
                        else
                        {
                            result.FullVolume = true;
                        }
                    }

                    if (chapterCaptures.Count == 2 && matchCollection[0].Groups["chaptercount"].Success && chapterCaptures.Last().Value == matchCollection[0].Groups["chaptercount"].Value)
                    {
                        result.ChapterNumbers = Array.Empty<int>();
                        result.FullVolume = true;
                    }
                }

                var volumes = new List<int>();

                foreach (Capture volumeCapture in matchCollection[0].Groups["volume"].Captures)
                {
                    if (int.TryParse(volumeCapture.Value, out var parsedVolume))
                    {
                        volumes.Add(parsedVolume);

                        lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, volumeCapture.EndIndex());
                    }
                }

                var distinctVolumes = volumes.Distinct().OrderBy(s => s).ToArray();

                if (distinctVolumes.Length is 1 or > 2)
                {
                    result.VolumeNumbers = distinctVolumes;
                }
                else if (distinctVolumes.Length == 2)
                {
                    result.VolumeNumbers = Enumerable.Range(distinctVolumes.First(), distinctVolumes.Last() - distinctVolumes.First() + 1).ToArray();
                }
                else if (!result.AbsoluteChapterNumbers.Any() && result.ChapterNumbers.Any())
                {
                    // If no volume was found and it's not an absolute only release it should be treated as a mini series and volume 1
                    result.VolumeNumbers = [1];
                    result.IsMiniSeries = true;
                }
            }
            else
            {
                // Try to Parse as a daily show

                var releasemonth = 0;
                var releaseday = 0;

                if (matchCollection[0].Groups["ambiguousreleasemonth"].Success &&
                    matchCollection[0].Groups["ambiguousreleaseday"].Success)
                {
                    var ambiguousReleasemonth = Convert.ToInt32(matchCollection[0].Groups["ambiguousreleasemonth"].Value);
                    var ambiguousReleaseday = Convert.ToInt32(matchCollection[0].Groups["ambiguousreleaseday"].Value);

                    if (ambiguousReleaseday <= 12 && ambiguousReleasemonth <= 12)
                    {
                        throw new InvalidDateException("Ambiguous Date, cannot validate month and day with {0} and {1}", ambiguousReleasemonth, ambiguousReleaseday);
                    }

                    releasemonth = ambiguousReleasemonth;
                    releaseday = ambiguousReleaseday;
                }
                else if (matchCollection[0].Groups["shortreleasemonth"].Success)
                {
                    var shortMonthValue = matchCollection[0].Groups["shortreleasemonth"].Value;

                    if (ShortMonths.TryGetValue(shortMonthValue.ToLowerInvariant(), out var shortMonth))
                    {
                        releasemonth = shortMonth;
                        releaseday = Convert.ToInt32(matchCollection[0].Groups["releaseday"].Value);
                    }
                    else
                    {
                        throw new InvalidDateException("Unable to determine air month from month: {0}", shortMonthValue);
                    }
                }
                else
                {
                    releasemonth = Convert.ToInt32(matchCollection[0].Groups["releasemonth"].Value);
                    releaseday = Convert.ToInt32(matchCollection[0].Groups["releaseday"].Value);
                }

                // Swap day and month if month is bigger than 12 (scene fail)
                if (releasemonth > 12)
                {
                    (releaseday, releasemonth) = (releasemonth, releaseday);
                }

                DateTime releaseDate;

                try
                {
                    releaseDate = new DateTime(releaseyear, releasemonth, releaseday);
                }
                catch (Exception)
                {
                    throw new InvalidDateException("Invalid date found: {0}-{1}-{2}", releaseyear, releasemonth, releaseday);
                }

                // Check if chapter is in the future (most likely a parse error)
                if (releaseDate > DateTime.Now.AddDays(1).Date)
                {
                    throw new InvalidDateException("Invalid date found: {0}", releaseDate);
                }

                // If the parsed air date is before 1970 and the title year wasn't matched (not a match for the Plex DVR format) throw an error
                if (releaseDate < new DateTime(1970, 1, 1) && matchCollection[0].Groups["titleyear"].Value.IsNullOrWhiteSpace())
                {
                    throw new InvalidDateException("Invalid date found: {0}", releaseDate);
                }

                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releaseyear"].EndIndex());
                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releasemonth"].EndIndex());
                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releaseday"].EndIndex());

                result = new ParsedChapterInfo
                {
                    ReleaseTitle = releaseTitle,
                    VolumeNumber = 0,
                    ReleaseDate = releaseDate.ToString(Chapter.RELEASE_DATE_FORMAT),
                };

                var partMatch = matchCollection[0].Groups["part"];

                if (partMatch.Success)
                {
                    result.DailyPart = Convert.ToInt32(partMatch.Value);
                }
            }

            if (lastVolumeChapterStringIndex < releaseTitle.Length)
            {
                result.ReleaseTokens = releaseTitle.Substring(lastVolumeChapterStringIndex);
            }
            else
            {
                result.ReleaseTokens = releaseTitle;
            }

            result.SeriesTitle = seriesName;
            result.SeriesTitleInfo = GetSeriesTitleInfo(result.SeriesTitle, matchCollection);

            Logger.Debug("Chapter Parsed. {0}", result);

            return result;
        }

        private static bool ValidateBeforeParsing(string title)
        {
            if (title.ToLower().Contains("password") && title.ToLower().Contains("yenc"))
            {
                Logger.Debug("");
                return false;
            }

            if (!title.Any(char.IsLetterOrDigit))
            {
                return false;
            }

            var titleWithoutExtension = FileExtensions.RemoveFileExtension(title);

            if (RejectHashedReleasesRegexes.Any(v => v.IsMatch(titleWithoutExtension)))
            {
                Logger.Debug("Rejected Hashed Release Title: " + title);
                return false;
            }

            if (VolumeFolderRegexes.Any(v => v.IsMatch(titleWithoutExtension)))
            {
                Logger.Debug("Rejected Volume Folder Release Title: " + title);
                return false;
            }

            return true;
        }

        private static string GetSubGroup(MatchCollection matchCollection)
        {
            var subGroup = matchCollection[0].Groups["subgroup"];

            if (subGroup.Success)
            {
                return subGroup.Value;
            }

            return string.Empty;
        }

        private static string GetReleaseHash(MatchCollection matchCollection)
        {
            var hash = matchCollection[0].Groups["hash"];

            if (hash.Success)
            {
                var hashValue = hash.Value.Trim('[', ']', '(', ')');

                if (hashValue.Equals("1280x720"))
                {
                    return string.Empty;
                }

                return hashValue;
            }

            return string.Empty;
        }

        private static int ParseNumber(string value)
        {
            var normalized = ConvertToNumerals(value.Normalize(NormalizationForm.FormKC));

            if (int.TryParse(normalized, out var number))
            {
                return number;
            }

            number = Array.IndexOf(Numbers, value.ToLower());

            if (number != -1)
            {
                return number;
            }

            throw new FormatException(string.Format("{0} isn't a number", value));
        }

        private static decimal ParseDecimal(string value)
        {
            var normalized = ConvertToNumerals(value.Normalize(NormalizationForm.FormKC));

            if (decimal.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }

            throw new FormatException(string.Format("{0} isn't a number", value));
        }

        private static string ConvertToNumerals(string input)
        {
            var result = new StringBuilder(input.Length);

            foreach (var c in input.ToCharArray())
            {
                if (char.IsNumber(c))
                {
                    result.Append(char.GetNumericValue(c));
                }
                else
                {
                    result.Append(c);
                }
            }

            return result.ToString();
        }
    }
}
