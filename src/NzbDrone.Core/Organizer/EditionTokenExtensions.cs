using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Organizer
{
    internal static class EditionTokenExtensions
    {
        public static void AddEditionTokens(this Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Lazy<WorkCollection> edition, string chapterTerm)
        {
            tokenHandlers["{Edition Name}"] = m => edition.Value?.EditionName ?? string.Empty;
            tokenHandlers["{Edition Language}"] = m => GetLanguageName(edition.Value);
            tokenHandlers["{Edition Full}"] = m => edition.Value.GetFullName(chapterTerm);
        }

        public static bool UsesChapterFolder(this Series series, Work work)
        {
            return (series.EditionFolder || series.VolumeFolder) &&
                   work is { Kind: WorkKind.Chapter or WorkKind.PartialChapter, CountType: WorkCountType.Main, VolumeNumber: null };
        }

        public static string GetChapterFolder(this IWorkService workService, Series series, WorkCollection edition, Func<WorkCollection, string> editionFolder)
        {
            var chapterEdition = edition?.Kind == WorkKind.Chapter ? edition : workService.GetCollections([series.Id]).FirstOrDefault(c => c.Kind == WorkKind.Chapter);

            return chapterEdition == null ? GetKindName(WorkKind.Chapter, series.ChapterTerm) : editionFolder(chapterEdition);
        }

        public static string GetFullName(this WorkCollection edition, string chapterTerm)
        {
            if (edition == null)
            {
                return string.Empty;
            }

            var medium = edition.Medium == WorkCollectionMedium.Unknown ? null : edition.Medium.ToString();
            var name = new[] { edition.EditionName, medium, GetLanguageName(edition) }
                .Where(p => p.IsNotNullOrWhiteSpace())
                .Distinct()
                .Join(" - ");

            return name.IsNotNullOrWhiteSpace() ? name : GetKindName(edition.Kind, chapterTerm);
        }

        private static string GetLanguageName(WorkCollection edition)
        {
            var language = edition?.GetLanguage();

            return language == null || language == Language.Unknown ? string.Empty : language.Name;
        }

        private static string GetKindName(WorkKind kind, string chapterTerm) => kind switch
        {
            WorkKind.Chapter => chapterTerm == "issue" ? "Issues" : "Chapters",
            WorkKind.Volume => "Volumes",
            WorkKind.Magazine => "Magazines",
            _ => string.Empty
        };
    }
}
