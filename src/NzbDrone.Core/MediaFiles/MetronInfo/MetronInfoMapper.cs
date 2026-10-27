using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles.MetronInfo
{
    public interface IMetronInfoMapper
    {
        MetronInfoModel ConvertFromComicInfo(ComicInfoModel comicInfo, Series series = null);
        ComicInfoModel ConvertToComicInfo(MetronInfoModel metronInfo);
    }

    public class MetronInfoMapper : IMetronInfoMapper
    {
        public MetronInfoModel ConvertFromComicInfo(ComicInfoModel comicInfo, Series series = null)
        {
            if (comicInfo == null)
            {
                return null;
            }

            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries
                {
                    Name = comicInfo.Series,
                    Language = GetLanguageCode(comicInfo.LanguageISO),
                    Volume = IsRightToLeft(comicInfo) ? null : comicInfo.Volume,
                    Format = MapComicInfoFormat(comicInfo.Format),
                    StartYear = series?.FirstReleased?.Year ?? (series?.Year > 0 ? series.Year : null),
                    EndYear = series?.Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled ? series.LastReleased?.Year : null,
                    Status = GetSeriesStatus(series?.Status),
                    IssueCount = comicInfo.Count > 0 ? comicInfo.Count : null,
                    Summary = series?.Overview
                },
                MangaVolume = IsRightToLeft(comicInfo) ? comicInfo.Volume?.ToString(CultureInfo.InvariantCulture) : null,
                Number = comicInfo.Number,
                AlternativeNumber = comicInfo.AlternateNumber?.ToString(CultureInfo.InvariantCulture),
                Summary = comicInfo.Summary,
                Notes = comicInfo.Notes,
                PageCount = comicInfo.PageCount,
                ISBN = IsUpc(comicInfo.GTIN) ? null : comicInfo.GTIN,
                UPC = IsUpc(comicInfo.GTIN) ? comicInfo.GTIN : null,
                AgeRating = MapComicInfoAgeRating(comicInfo.AgeRating),
                CommunityRating = comicInfo.CommunityRating is >= 0 and <= 5 ? new MetronInfoCommunityRating { AverageRating = comicInfo.CommunityRating.Value } : null
            };

            if (comicInfo.Publisher.IsNotNullOrWhiteSpace())
            {
                model.Publisher = new MetronInfoPublisher
                {
                    Name = comicInfo.Publisher
                };

                if (comicInfo.Imprint.IsNotNullOrWhiteSpace())
                {
                    model.Publisher.Imprint = new MetronInfoResource
                    {
                        Value = comicInfo.Imprint
                    };
                }
            }

            if (comicInfo.Year.HasValue)
            {
                var month = comicInfo.Month ?? 1;
                var day = comicInfo.Day ?? 1;

                try
                {
                    model.CoverDate = new DateTime(comicInfo.Year.Value, month, day);
                }
                catch
                {
                    // Invalid date, skip
                }
            }

            if (comicInfo.Title.IsNotNullOrWhiteSpace())
            {
                model.Stories.Add(new MetronInfoStory { Title = comicInfo.Title });
            }

            if (comicInfo.Characters.IsNotNullOrWhiteSpace())
            {
                model.Characters = ParseCommaSeparated(comicInfo.Characters);
            }

            if (comicInfo.Teams.IsNotNullOrWhiteSpace())
            {
                model.Teams = ParseCommaSeparated(comicInfo.Teams);
            }

            if (comicInfo.Locations.IsNotNullOrWhiteSpace())
            {
                model.Locations = ParseCommaSeparated(comicInfo.Locations);
            }

            if (comicInfo.Genre.IsNotNullOrWhiteSpace())
            {
                model.Genres = ParseCommaSeparated(comicInfo.Genre);
            }

            if (comicInfo.Tags.IsNotNullOrWhiteSpace())
            {
                model.Tags = ParseCommaSeparated(comicInfo.Tags);
            }

            if (comicInfo.StoryArc.IsNotNullOrWhiteSpace())
            {
                model.Arcs.Add(new MetronInfoArc
                {
                    Name = comicInfo.StoryArc,
                    Number = comicInfo.StoryArcNumber
                });
            }

            if (comicInfo.Web.IsNotNullOrWhiteSpace())
            {
                model.Urls.Add(new MetronInfoUrl
                {
                    Url = comicInfo.Web,
                    IsPrimary = true
                });
            }

            MapComicInfoCredits(comicInfo, model);

            return model;
        }

        public ComicInfoModel ConvertToComicInfo(MetronInfoModel metronInfo)
        {
            if (metronInfo == null)
            {
                return null;
            }

            var model = new ComicInfoModel
            {
                Series = metronInfo.Series?.Name,
                Volume = metronInfo.MangaVolumeNumber ?? metronInfo.Series?.Volume,
                Count = metronInfo.Series?.IssueCount,
                Number = metronInfo.Number,
                AlternateNumber = int.TryParse(metronInfo.AlternativeNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var alternateNumber) ? alternateNumber : null,
                CommunityRating = metronInfo.CommunityRating?.AverageRating,
                Summary = metronInfo.Summary,
                Notes = metronInfo.Notes,
                PageCount = metronInfo.PageCount,
                GTIN = metronInfo.ISBN ?? metronInfo.UPC,
                AgeRating = MapMetronAgeRating(metronInfo.AgeRating),
                Format = metronInfo.Series?.Format
            };

            if (metronInfo.Publisher != null)
            {
                model.Publisher = metronInfo.Publisher.Name;
                model.Imprint = metronInfo.Publisher.Imprint?.Value;
            }

            if (metronInfo.CoverDate.HasValue)
            {
                model.Year = metronInfo.CoverDate.Value.Year;
                model.Month = metronInfo.CoverDate.Value.Month;
                model.Day = metronInfo.CoverDate.Value.Day;
            }

            if (metronInfo.Stories?.Count > 0)
            {
                model.Title = metronInfo.Stories.First().Title;
            }

            if (metronInfo.Characters?.Count > 0)
            {
                model.Characters = string.Join(", ", metronInfo.Characters.Select(c => c.Value));
            }

            if (metronInfo.Teams?.Count > 0)
            {
                model.Teams = string.Join(", ", metronInfo.Teams.Select(t => t.Value));
            }

            if (metronInfo.Locations?.Count > 0)
            {
                model.Locations = string.Join(", ", metronInfo.Locations.Select(l => l.Value));
            }

            if (metronInfo.Genres?.Count > 0)
            {
                model.Genre = string.Join(", ", metronInfo.Genres.Select(g => g.Value));
            }

            if (metronInfo.Tags?.Count > 0)
            {
                model.Tags = string.Join(", ", metronInfo.Tags.Select(t => t.Value));
            }

            if (metronInfo.Arcs?.Count > 0)
            {
                model.StoryArc = string.Join(", ", metronInfo.Arcs.Select(a => a.Name));
                model.StoryArcNumber = metronInfo.Arcs.First().Number;
            }

            if (metronInfo.MangaVolume.IsNotNullOrWhiteSpace())
            {
                model.Manga = "YesAndRightToLeft";
            }

            if (metronInfo.Urls?.Count > 0)
            {
                var primaryUrl = metronInfo.Urls.FirstOrDefault(u => u.IsPrimary) ?? metronInfo.Urls.First();
                model.Web = primaryUrl.Url;
            }

            MapMetronCreditsToComicInfo(metronInfo, model);

            if ((metronInfo.Series?.Language).IsNotNullOrWhiteSpace())
            {
                model.LanguageISO = metronInfo.Series.Language;
            }

            return model;
        }

        private void MapComicInfoCredits(ComicInfoModel comicInfo, MetronInfoModel metronInfo)
        {
            AddCreditsFromField(metronInfo, comicInfo.Writer, MetronRoleValues.Writer);
            AddCreditsFromField(metronInfo, comicInfo.Penciller, MetronRoleValues.Penciller);
            AddCreditsFromField(metronInfo, comicInfo.Inker, MetronRoleValues.Inker);
            AddCreditsFromField(metronInfo, comicInfo.Colorist, MetronRoleValues.Colorist);
            AddCreditsFromField(metronInfo, comicInfo.Letterer, MetronRoleValues.Letterer);
            AddCreditsFromField(metronInfo, comicInfo.CoverArtist, MetronRoleValues.Cover);
            AddCreditsFromField(metronInfo, comicInfo.Editor, MetronRoleValues.Editor);
            AddCreditsFromField(metronInfo, comicInfo.Translator, MetronRoleValues.Translator);
        }

        private void AddCreditsFromField(MetronInfoModel model, string fieldValue, string roleName)
        {
            if (fieldValue.IsNullOrWhiteSpace())
            {
                return;
            }

            var creators = fieldValue.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var creator in creators)
            {
                var creatorName = creator.Trim();

                if (creatorName.IsNullOrWhiteSpace())
                {
                    continue;
                }

                var existingCredit = model.Credits.FirstOrDefault(c =>
                    c.Creator.Value.Equals(creatorName, StringComparison.OrdinalIgnoreCase));

                if (existingCredit != null)
                {
                    if (!existingCredit.Roles.Any(r => r.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
                    {
                        existingCredit.Roles.Add(new MetronInfoRole { Name = roleName });
                    }
                }
                else
                {
                    model.Credits.Add(new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = creatorName },
                        Roles = new List<MetronInfoRole> { new MetronInfoRole { Name = roleName } }
                    });
                }
            }
        }

        public static void MapMetronCreditsToComicInfo(MetronInfoModel metronInfo, ComicInfoModel comicInfo)
        {
            if (metronInfo.Credits == null || metronInfo.Credits.Count == 0)
            {
                return;
            }

            var writers = new List<string>();
            var pencillers = new List<string>();
            var inkers = new List<string>();
            var colorists = new List<string>();
            var letterers = new List<string>();
            var coverArtists = new List<string>();
            var editors = new List<string>();
            var translators = new List<string>();

            foreach (var credit in metronInfo.Credits)
            {
                var creatorName = credit.Creator?.Value;

                if (creatorName.IsNullOrWhiteSpace())
                {
                    continue;
                }

                foreach (var role in credit.Roles ?? Enumerable.Empty<MetronInfoRole>())
                {
                    switch (role.Name)
                    {
                        case MetronRoleValues.Writer:
                        case MetronRoleValues.Script:
                        case MetronRoleValues.Story:
                        case MetronRoleValues.Plot:
                            if (!writers.Contains(creatorName))
                            {
                                writers.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Penciller:
                        case MetronRoleValues.Artist:
                        case MetronRoleValues.Illustrator:
                        case MetronRoleValues.Breakdowns:
                        case MetronRoleValues.Layouts:
                            if (!pencillers.Contains(creatorName))
                            {
                                pencillers.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Inker:
                        case MetronRoleValues.Embellisher:
                        case MetronRoleValues.Finishes:
                        case MetronRoleValues.InkAssists:
                            if (!inkers.Contains(creatorName))
                            {
                                inkers.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Colorist:
                        case MetronRoleValues.ColorSeparations:
                        case MetronRoleValues.ColorAssists:
                        case MetronRoleValues.ColorFlats:
                        case MetronRoleValues.DigitalArtTechnician:
                        case MetronRoleValues.GrayTone:
                            if (!colorists.Contains(creatorName))
                            {
                                colorists.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Letterer:
                            if (!letterers.Contains(creatorName))
                            {
                                letterers.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Cover:
                            if (!coverArtists.Contains(creatorName))
                            {
                                coverArtists.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Editor:
                        case MetronRoleValues.ConsultingEditor:
                        case MetronRoleValues.AssistantEditor:
                        case MetronRoleValues.AssociateEditor:
                        case MetronRoleValues.GroupEditor:
                        case MetronRoleValues.SeniorEditor:
                        case MetronRoleValues.ManagingEditor:
                        case MetronRoleValues.CollectionEditor:
                        case MetronRoleValues.SupervisingEditor:
                        case MetronRoleValues.ExecutiveEditor:
                        case MetronRoleValues.EditorInChief:
                            if (!editors.Contains(creatorName))
                            {
                                editors.Add(creatorName);
                            }

                            break;

                        case MetronRoleValues.Translator:
                            if (!translators.Contains(creatorName))
                            {
                                translators.Add(creatorName);
                            }

                            break;
                    }
                }
            }

            comicInfo.Writer = writers.Count > 0 ? string.Join(", ", writers) : null;
            comicInfo.Penciller = pencillers.Count > 0 ? string.Join(", ", pencillers) : null;
            comicInfo.Inker = inkers.Count > 0 ? string.Join(", ", inkers) : null;
            comicInfo.Colorist = colorists.Count > 0 ? string.Join(", ", colorists) : null;
            comicInfo.Letterer = letterers.Count > 0 ? string.Join(", ", letterers) : null;
            comicInfo.CoverArtist = coverArtists.Count > 0 ? string.Join(", ", coverArtists) : null;
            comicInfo.Editor = editors.Count > 0 ? string.Join(", ", editors) : null;
            comicInfo.Translator = translators.Count > 0 ? string.Join(", ", translators) : null;
        }

        private static string GetLanguageCode(string isoCode)
        {
            if (isoCode.IsNullOrWhiteSpace())
            {
                return null;
            }

            var code = isoCode.Trim();

            if (code.Contains('-') && MetronInfoXmlWriter.LanguageCode.IsMatch(code))
            {
                return code;
            }

            var prefix = code.Split('-', '_')[0].ToLowerInvariant();

            return IsoLanguages.Find(code)?.TwoLetterCode ?? (prefix.Length == 2 && prefix.All(char.IsAsciiLetterLower) ? prefix : null);
        }

        private static string GetSeriesStatus(SeriesStatusType? status)
        {
            return status switch
            {
                SeriesStatusType.Ongoing => MetronSeriesStatus.Ongoing,
                SeriesStatusType.Completed => MetronSeriesStatus.Completed,
                SeriesStatusType.Cancelled => MetronSeriesStatus.Cancelled,
                SeriesStatusType.Hiatus => MetronSeriesStatus.Hiatus,
                _ => null
            };
        }

        private static bool IsRightToLeft(ComicInfoModel comicInfo)
        {
            return string.Equals(comicInfo.Manga, "YesAndRightToLeft", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsUpc(string gtin)
        {
            return gtin?.Length == 12 && gtin.All(char.IsAsciiDigit);
        }

        private MetronAgeRating MapComicInfoAgeRating(string rating)
        {
            if (rating.IsNullOrWhiteSpace())
            {
                return MetronAgeRating.Unknown;
            }

            var normalizedRating = rating.ToLowerInvariant().Trim();

            return normalizedRating switch
            {
                "everyone" or "all ages" or "g" or "kids" or "e" => MetronAgeRating.Everyone,
                "teen" or "t" or "pg" or "12+" => MetronAgeRating.Teen,
                "teen plus" or "t+" or "15+" or "ma15+" or "pg-13" => MetronAgeRating.TeenPlus,
                "mature" or "mature 17+" or "m" or "17+" or "r" => MetronAgeRating.Mature,
                "explicit" or "x" or "nc-17" => MetronAgeRating.Explicit,
                "adult" or "adults only" or "adults only 18+" or "18+" or "xxx" => MetronAgeRating.Adult,
                _ => MetronAgeRating.Unknown
            };
        }

        private string MapMetronAgeRating(MetronAgeRating rating) => rating switch
        {
            MetronAgeRating.Everyone => "Everyone",
            MetronAgeRating.Teen => "Teen",
            MetronAgeRating.TeenPlus => "Teen Plus",
            MetronAgeRating.Mature => "Mature 17+",
            MetronAgeRating.Explicit => "Explicit",
            MetronAgeRating.Adult => "Adults Only 18+",
            _ => "Unknown"
        };

        private string MapComicInfoFormat(string format)
        {
            if (format.IsNullOrWhiteSpace())
            {
                return null;
            }

            var normalizedFormat = format.ToLowerInvariant().Trim();

            return normalizedFormat switch
            {
                "annual" => MetronSeriesFormat.Annual,
                "digital chapter" or "digital" => MetronSeriesFormat.DigitalChapter,
                "graphic novel" or "gn" => MetronSeriesFormat.GraphicNovel,
                "hardcover" or "hc" => MetronSeriesFormat.Hardcover,
                "limited series" or "limited" or "mini-series" or "maxi-series" => MetronSeriesFormat.LimitedSeries,
                "omnibus" => MetronSeriesFormat.Omnibus,
                "one-shot" or "one shot" or "oneshot" => MetronSeriesFormat.OneShot,
                "single issue" or "issue" or "ongoing" or "single" => MetronSeriesFormat.SingleIssue,
                "trade paperback" or "tpb" or "tp" => MetronSeriesFormat.TradePaperback,
                _ => format
            };
        }

        private List<MetronInfoResource> ParseCommaSeparated(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return new List<MetronInfoResource>();
            }

            return [.. value
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.IsNotNullOrWhiteSpace())
                .Select(s => new MetronInfoResource { Value = s })];
        }
    }
}
