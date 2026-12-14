using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagMerger
    {
        ComicTag MergeTag(ComicTag existing, ComicTag server, bool seriesEnded);
        void ApplyMarkers(ComicTag targetTags, ComicMarkers markers, string seriesTranslator, ComicTag existing, MetronInfoModel existingMetronInfo);
        MetronInfoModel BuildChangedMetronInfo(string path, ComicTag targetTag, ComicTagSeries tagSeries, ComicMarkers markers, bool scrub, MetronInfoModel existingMetronInfo, bool force);
    }

    public class ComicTagMerger : IComicTagMerger
    {
        private readonly IComicTagMapper _comicTagMapper;
        private readonly IMetronInfoXmlWriter _metronInfoXmlWriter;
        private readonly Logger _logger;

        public ComicTagMerger(IComicTagMapper comicTagMapper, IMetronInfoXmlWriter metronInfoXmlWriter, Logger logger)
        {
            _comicTagMapper = comicTagMapper;
            _metronInfoXmlWriter = metronInfoXmlWriter;
            _logger = logger;
        }

        public ComicTag MergeTag(ComicTag existing, ComicTag server, bool seriesEnded)
        {
            return new ComicTag
            {
                Series = Merge(existing.Series, server.Series),
                Number = server.Number,
                Volume = server.Volume ?? existing.Volume,
                Title = Merge(existing.Title, server.Title),
                Summary = Merge(existing.Summary, server.Summary),
                Year = server.Year ?? existing.Year,
                Month = KeepsYear(existing, server) ? server.Month ?? existing.Month : server.Month,
                Day = KeepsYear(existing, server) && (server.Month == null || server.Month == existing.Month) ? server.Day ?? existing.Day : server.Day,
                Writer = Merge(existing.Writer, server.Writer),
                Penciller = Merge(existing.Penciller, server.Penciller),
                Inker = Merge(existing.Inker, server.Inker),
                Colorist = Merge(existing.Colorist, server.Colorist),
                Letterer = Merge(existing.Letterer, server.Letterer),
                CoverArtist = Merge(existing.CoverArtist, server.CoverArtist),
                Editor = Merge(existing.Editor, server.Editor),
                Translator = Merge(existing.Translator, server.Translator),
                Publisher = Merge(existing.Publisher, server.Publisher),
                Genre = Merge(existing.Genre, server.Genre),
                PageCount = server.PageCount > 0 ? server.PageCount : existing.PageCount,
                LanguageISO = Merge(existing.LanguageISO, server.LanguageISO),
                Format = Merge(existing.Format, server.Format),
                BlackAndWhite = Merge(existing.BlackAndWhite, server.BlackAndWhite),
                Manga = Merge(existing.Manga, server.Manga),
                ScanInformation = Merge(server.ScanInformation, existing.ScanInformation),
                AgeRating = Merge(existing.AgeRating, server.AgeRating),
                StoryArc = Merge(existing.StoryArc, server.StoryArc),
                StoryArcNumber = server.StoryArcNumber ?? existing.StoryArcNumber,
                GTIN = Merge(existing.GTIN, server.GTIN),
                Links = server.Links?.Count > 0 ? server.Links : existing.Links,
                Stories = server.Stories?.Count > 0 ? server.Stories : existing.Stories,
                CollectionTitle = Merge(existing.CollectionTitle, server.CollectionTitle),
                AlternativeNames = server.AlternativeNames?.Count > 0 ? server.AlternativeNames : existing.AlternativeNames,
                Notes = Merge(existing.Notes, server.Notes),
                Characters = Merge(existing.Characters, server.Characters),
                Teams = Merge(existing.Teams, server.Teams),
                Locations = Merge(existing.Locations, server.Locations),
                AlternateSeries = Merge(existing.AlternateSeries, server.AlternateSeries),
                LocalizedSeries = Merge(existing.LocalizedSeries, server.LocalizedSeries),
                AlternateNumber = server.AlternateNumber ?? existing.AlternateNumber,
                AlternateCount = server.AlternateCount ?? existing.AlternateCount,
                Count = server.Count ?? (seriesEnded ? existing.Count : null),
                Imprint = Merge(existing.Imprint, server.Imprint),
                SeriesGroup = Merge(existing.SeriesGroup, server.SeriesGroup),
                Tags = Merge(existing.Tags, server.Tags),
                MainCharacterOrTeam = Merge(existing.MainCharacterOrTeam, server.MainCharacterOrTeam),
                CommunityRating = server.CommunityRating ?? existing.CommunityRating,
                Review = Merge(existing.Review, server.Review)
            };
        }

        private static bool KeepsYear(ComicTag existing, ComicTag server) =>
            server.Year == null || server.Year == existing.Year;

        private static void MergeMetronInfo(MetronInfoModel existing, MetronInfoModel incoming)
        {
            if (incoming.Publisher != null)
            {
                if (existing.Publisher == null)
                {
                    existing.Publisher = incoming.Publisher;
                }
                else
                {
                    existing.Publisher.Name = Merge(existing.Publisher.Name, incoming.Publisher.Name);

                    if (incoming.Publisher.Imprint != null && incoming.Publisher.Imprint.Value.IsNotNullOrWhiteSpace())
                    {
                        if (incoming.Publisher.Imprint.Value == existing.Publisher.Imprint?.Value)
                        {
                            incoming.Publisher.Imprint.Id ??= existing.Publisher.Imprint.Id;
                        }

                        existing.Publisher.Imprint = incoming.Publisher.Imprint;
                    }
                }
            }

            if (incoming.Series != null)
            {
                if (existing.Series == null)
                {
                    existing.Series = incoming.Series;
                }
                else
                {
                    existing.Series.Name = Merge(existing.Series.Name, incoming.Series.Name);
                    existing.Series.Format = Merge(existing.Series.Format, incoming.Series.Format);
                    existing.Series.Language = Merge(existing.Series.Language, incoming.Series.Language);
                    existing.Series.IssueCount = incoming.Series.IssueCount ?? existing.Series.IssueCount;
                    existing.Series.StartYear = incoming.Series.StartYear ?? existing.Series.StartYear;
                    existing.Series.EndYear = incoming.Series.EndYear ?? existing.Series.EndYear;
                    existing.Series.Status = incoming.Series.Status ?? existing.Series.Status;
                    existing.Series.Summary = Merge(existing.Series.Summary, incoming.Series.Summary);

                    if (incoming.Series.AlternativeNames?.Count > 0)
                    {
                        KeepIds(existing.Series.AlternativeNames, incoming.Series.AlternativeNames, n => new { n.Name, n.Language }, n => n.Id, (n, id) => n.Id = id);
                        existing.Series.AlternativeNames = incoming.Series.AlternativeNames;
                    }

                    if (incoming.Series.Volume.HasValue)
                    {
                        existing.Series.Volume = incoming.Series.Volume;
                    }
                }
            }

            existing.Number = incoming.Number;
            existing.MangaVolume = Merge(existing.MangaVolume, incoming.MangaVolume);
            existing.CollectionTitle = Merge(existing.CollectionTitle, incoming.CollectionTitle);
            existing.AlternativeNumber = Merge(existing.AlternativeNumber, incoming.AlternativeNumber);

            if (incoming.CommunityRating != null)
            {
                incoming.CommunityRating.RatingCount ??= existing.CommunityRating?.AverageRating == incoming.CommunityRating.AverageRating
                    ? existing.CommunityRating.RatingCount
                    : null;
                existing.CommunityRating = incoming.CommunityRating;
            }

            existing.ISBN = Merge(existing.ISBN, incoming.ISBN);
            existing.UPC = Merge(existing.UPC, incoming.UPC);
            existing.Summary = Merge(existing.Summary, incoming.Summary);
            existing.Notes = Merge(existing.Notes, incoming.Notes);

            if (incoming.CoverDate.HasValue)
            {
                existing.CoverDate = incoming.CoverDate;
            }

            if (incoming.PageCount > 0)
            {
                existing.PageCount = incoming.PageCount;
            }

            if (incoming.AgeRating != MetronAgeRating.Unknown)
            {
                existing.AgeRating = incoming.AgeRating;
            }

            KeepIds(existing.Stories, incoming.Stories, s => s.Title, s => s.Id, (s, id) => s.Id = id);
            KeepIds(existing.Genres, incoming.Genres, r => r.Value, r => r.Id, (r, id) => r.Id = id);
            KeepIds(existing.Tags, incoming.Tags, r => r.Value, r => r.Id, (r, id) => r.Id = id);
            KeepIds(existing.Characters, incoming.Characters, r => r.Value, r => r.Id, (r, id) => r.Id = id);
            KeepIds(existing.Teams, incoming.Teams, r => r.Value, r => r.Id, (r, id) => r.Id = id);
            KeepIds(existing.Locations, incoming.Locations, r => r.Value, r => r.Id, (r, id) => r.Id = id);
            KeepIds(existing.Arcs, incoming.Arcs, a => a.Name, a => a.Id, (a, id) => a.Id = id);
            KeepCreditIds(existing.Credits, incoming.Credits);
            MergeList(existing, incoming, m => m.Stories, (m, v) => m.Stories = v);
            MergeList(existing, incoming, m => m.Genres, (m, v) => m.Genres = v);
            MergeList(existing, incoming, m => m.Tags, (m, v) => m.Tags = v);
            MergeList(existing, incoming, m => m.Credits, (m, v) => m.Credits = v);
            MergeList(existing, incoming, m => m.Characters, (m, v) => m.Characters = v);
            MergeList(existing, incoming, m => m.Teams, (m, v) => m.Teams = v);
            MergeList(existing, incoming, m => m.Locations, (m, v) => m.Locations = v);
            MergeList(existing, incoming, m => m.Arcs, (m, v) => m.Arcs = v);
            MergeList(existing, incoming, m => m.Urls, (m, v) => m.Urls = v);
        }

        private static void KeepCreditIds(List<MetronInfoCredit> existing, List<MetronInfoCredit> incoming)
        {
            KeepIds(existing, incoming, c => c.Creator?.Value, c => c.Creator?.Id, (c, id) => c.Creator.Id = id);

            incoming?.ForEach(credit =>
            {
                var match = existing?.FirstOrDefault(e => e.Creator?.Value == credit.Creator?.Value);
                KeepIds(match?.Roles, credit.Roles, r => r.Name, r => r.Id, (r, id) => r.Id = id);
            });
        }

        private static void KeepIds<TItem, TKey>(List<TItem> existing, List<TItem> incoming, Func<TItem, TKey> key, Func<TItem, string> getId, Action<TItem, string> setId)
        {
            var withIds = existing?.Where(e => getId(e) != null).ToList() ?? [];

            incoming?.Where(i => getId(i) == null).ToList().ForEach(i =>
            {
                var match = withIds.FirstOrDefault(e => EqualityComparer<TKey>.Default.Equals(key(e), key(i)));

                if (match != null)
                {
                    withIds.Remove(match);
                    setId(i, getId(match));
                }
            });
        }

        private static string Merge(string existing, string incoming) =>
            incoming.IsNotNullOrWhiteSpace() ? incoming : existing;

        private static void MergeList<TModel, TItem>(TModel existing, TModel incoming, Func<TModel, List<TItem>> getter, Action<TModel, List<TItem>> setter)
        {
            var incomingList = getter(incoming);

            if (incomingList?.Count > 0)
            {
                setter(existing, incomingList);
            }
        }

        public void ApplyMarkers(ComicTag targetTags, ComicMarkers markers, string seriesTranslator, ComicTag existing, MetronInfoModel existingMetronInfo)
        {
            if (markers.TranslationType == TranslationType.Unknown)
            {
                markers.TranslationType = TranslationParser.ParseTranslationType(existing?.ScanInformation) is var fromScan and not TranslationType.Unknown
                    ? fromScan
                    : TranslationParser.ParseTranslationType(existingMetronInfo?.Notes);
            }

            markers.ReleaseGroup = ComicMarkers.ParseReleaseGroup(existing?.ScanInformation) ??
                                   ComicMarkers.ParseReleaseGroup(existingMetronInfo?.Notes) ??
                                   markers.ReleaseGroup;

            var fileTranslator = existing?.Translator.IsNotNullOrWhiteSpace() == true
                ? existing.Translator
                : _comicTagMapper.FromMetronInfo(existingMetronInfo)?.Translator;

            targetTags.ScanInformation = markers.AddTo(markers.ReplaceReleaseGroup(targetTags.ScanInformation));
            targetTags.Translator = fileTranslator.IsNotNullOrWhiteSpace() ? fileTranslator : markers.AddTranslator(null) ?? seriesTranslator;
        }

        public MetronInfoModel BuildChangedMetronInfo(string path, ComicTag targetTag, ComicTagSeries tagSeries, ComicMarkers markers, bool scrub, MetronInfoModel existingMetronInfo, bool force)
        {
            try
            {
                var existingXml = existingMetronInfo == null ? null : _metronInfoXmlWriter.Write(existingMetronInfo);
                var target = _comicTagMapper.ToMetronInfo(targetTag, tagSeries.Series);

                if (target != null && !scrub && existingMetronInfo != null)
                {
                    MergeMetronInfo(existingMetronInfo, target);
                    target = existingMetronInfo;
                }

                if (target != null)
                {
                    target.Notes = markers.AddTo(target.Notes);

                    if (tagSeries.Magazines.Any())
                    {
                        target.Reprints = tagSeries.Magazines.Select(m => new MetronInfoResource { Value = m }).ToList();
                    }
                }

                return target != null && (force || _metronInfoXmlWriter.Write(target) != existingXml) ? target : null;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to build MetronInfo.xml for {0}", path);
                return null;
            }
        }
    }
}
