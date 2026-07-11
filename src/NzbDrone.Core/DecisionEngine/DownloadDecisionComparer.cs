using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine
{
    public class DownloadDecisionComparer : IComparer<DownloadDecision>
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly SeriesWorks _seriesWorks;

        public delegate int CompareDelegate(DownloadDecision x, DownloadDecision y);
        public delegate int CompareDelegate<TSubject, TValue>(DownloadDecision x, DownloadDecision y);

        public DownloadDecisionComparer(IConfigService configService, IDelayProfileService delayProfileService, SeriesWorks seriesWorks = null)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
            _seriesWorks = seriesWorks ?? new SeriesWorks();
        }

        public int Compare(DownloadDecision x, DownloadDecision y)
        {
            var comparers = new List<CompareDelegate>
            {
                CompareQuality,
                CompareCustomFormatScore,
                CompareProtocol,
                CompareSplitChapter,
                CompareChapterCount,
                CompareChapterNumber,
                CompareIndexerPriority,
                ComparePeersIfTorrent,
                CompareAgeIfUsenet,
                CompareSize
            };

            return comparers.Select(comparer => comparer(x, y)).FirstOrDefault(result => result != 0);
        }

        private int CompareSplitChapter(DownloadDecision x, DownloadDecision y)
        {
            var xIsSplit = x.RemoteWork.ParsedWorkInfo?.IsSplitChapter ?? false;
            var yIsSplit = y.RemoteWork.ParsedWorkInfo?.IsSplitChapter ?? false;

            return xIsSplit == yIsSplit ? 0 : xIsSplit ? -1 : 1;
        }

        private int CompareBy<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            var leftValue = funcValue(left);
            var rightValue = funcValue(right);

            return leftValue.CompareTo(rightValue);
        }

        private int CompareByReverse<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            return CompareBy(left, right, funcValue) * -1;
        }

        private int CompareAll(params int[] comparers)
        {
            return comparers.Select(comparer => comparer).FirstOrDefault(result => result != 0);
        }

        private int CompareIndexerPriority(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteWork.Release, y.RemoteWork.Release, release => release.IndexerPriority);
        }

        private int CompareQuality(DownloadDecision x, DownloadDecision y)
        {
            if (_configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotPrefer)
            {
                return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Series.QualityProfile.Value.GetIndex(remoteWork.ParsedWorkInfo.Quality.Quality));
            }

            return CompareAll(
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Series.QualityProfile.Value.GetIndex(remoteWork.ParsedWorkInfo.Quality.Quality)),
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.ParsedWorkInfo.Quality.Revision));
        }

        private int CompareCustomFormatScore(DownloadDecision x, DownloadDecision y)
        {
            return CompareBy(x.RemoteWork, y.RemoteWork, remoteMovie => remoteMovie.CustomFormatScore);
        }

        private int CompareProtocol(DownloadDecision x, DownloadDecision y)
        {
            var result = CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
            {
                var delayProfile = _delayProfileService.BestForTags(remoteWork.Series.Tags);
                var downloadProtocol = remoteWork.Release.DownloadProtocol;
                return downloadProtocol == delayProfile.PreferredProtocol;
            });

            return result;
        }

        private int CompareChapterCount(DownloadDecision x, DownloadDecision y)
        {
            var volumePackCompare = CompareBy(x.RemoteWork,
                y.RemoteWork,
                remoteWork => remoteWork.ParsedWorkInfo.FullVolume);

            if (volumePackCompare != 0)
            {
                return volumePackCompare;
            }

            if (x.RemoteWork.Series.Ordering == Order.Sequential &
                y.RemoteWork.Series.Ordering == Order.Sequential)
            {
                return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Works.Count);
            }

            return CompareByReverse(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Works.Count);
        }

        private int CompareChapterNumber(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Works.Select(e => e.Number ?? 0).DefaultIfEmpty().Min());
        }

        private int ComparePeersIfTorrent(DownloadDecision x, DownloadDecision y)
        {
            // Different protocols should get caught when checking the preferred protocol,
            // since we're dealing with the same series in our comparisons
            if (x.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Torrent ||
                y.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return 0;
            }

            return CompareAll(
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
                {
                    var seeders = TorrentInfo.GetSeeders(remoteWork.Release);

                    return seeders.HasValue && seeders.Value > 0 ? Math.Round(Math.Log10(seeders.Value)) : 0;
                }),
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
                {
                    var peers = TorrentInfo.GetPeers(remoteWork.Release);

                    return peers.HasValue && peers.Value > 0 ? Math.Round(Math.Log10(peers.Value)) : 0;
                }));
        }

        private int CompareAgeIfUsenet(DownloadDecision x, DownloadDecision y)
        {
            if (x.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Usenet ||
                y.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Usenet)
            {
                return 0;
            }

            return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
            {
                var ageHours = remoteWork.Release.AgeHours;
                var age = remoteWork.Release.Age;

                if (ageHours < 1)
                {
                    return 1000;
                }

                if (ageHours <= 24)
                {
                    return 100;
                }

                if (age <= 7)
                {
                    return 10;
                }

                return Math.Round(Math.Log10(age)) * -1;
            });
        }

        private int CompareSize(DownloadDecision x, DownloadDecision y)
        {
            var sizeCompare =  CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
            {
                var qualityProfile = remoteWork.Series.QualityProfile.Value;
                var qualityIndex = qualityProfile.GetIndex(remoteWork.ParsedWorkInfo.Quality.Quality, true);
                var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
                var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;
                var preferredSize = item.PreferredSize;
                var pageCount = GetPageCount(remoteWork);

                // If no value for preferred it means unlimited so fallback to sort largest is best
                if (preferredSize.HasValue && pageCount > 0)
                {
                    var preferredReleaseSize = pageCount * preferredSize.Value.Megabytes();

                    // Calculate closest to the preferred size
                    return Math.Abs((remoteWork.Release.Size - preferredReleaseSize).Round(10.Megabytes())) * (-1);
                }
                else
                {
                    return remoteWork.Release.Size.Round(10.Megabytes());
                }
            });

            return sizeCompare;
        }

        private int GetPageCount(RemoteWork remoteWork)
        {
            return remoteWork.Works.Count == 0
                ? remoteWork.Series.PagesPerChapter
                : _seriesWorks.GetExpectedPageCount(remoteWork.Works, remoteWork.Series.PagesPerChapter);
        }
    }
}
