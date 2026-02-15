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

namespace NzbDrone.Core.DecisionEngine
{
    public class DownloadDecisionComparer : IComparer<DownloadDecision>
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;

        public delegate int CompareDelegate(DownloadDecision x, DownloadDecision y);
        public delegate int CompareDelegate<TSubject, TValue>(DownloadDecision x, DownloadDecision y);

        public DownloadDecisionComparer(IConfigService configService, IDelayProfileService delayProfileService)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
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
            var xIsSplit = x.RemoteChapter.ParsedChapterInfo?.IsSplitChapter ?? false;
            var yIsSplit = y.RemoteChapter.ParsedChapterInfo?.IsSplitChapter ?? false;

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
            return CompareByReverse(x.RemoteChapter.Release, y.RemoteChapter.Release, release => release.IndexerPriority);
        }

        private int CompareQuality(DownloadDecision x, DownloadDecision y)
        {
            if (_configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotPrefer)
            {
                return CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.Series.QualityProfile.Value.GetIndex(remoteChapter.ParsedChapterInfo.Quality.Quality));
            }

            return CompareAll(
                CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.Series.QualityProfile.Value.GetIndex(remoteChapter.ParsedChapterInfo.Quality.Quality)),
                CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.ParsedChapterInfo.Quality.Revision));
        }

        private int CompareCustomFormatScore(DownloadDecision x, DownloadDecision y)
        {
            return CompareBy(x.RemoteChapter, y.RemoteChapter, remoteMovie => remoteMovie.CustomFormatScore);
        }

        private int CompareProtocol(DownloadDecision x, DownloadDecision y)
        {
            var result = CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter =>
            {
                var delayProfile = _delayProfileService.BestForTags(remoteChapter.Series.Tags);
                var downloadProtocol = remoteChapter.Release.DownloadProtocol;
                return downloadProtocol == delayProfile.PreferredProtocol;
            });

            return result;
        }

        private int CompareChapterCount(DownloadDecision x, DownloadDecision y)
        {
            var volumePackCompare = CompareBy(x.RemoteChapter,
                y.RemoteChapter,
                remoteChapter => remoteChapter.ParsedChapterInfo.FullVolume);

            if (volumePackCompare != 0)
            {
                return volumePackCompare;
            }

            if (x.RemoteChapter.Series.Ordering == Order.Sequential &
                y.RemoteChapter.Series.Ordering == Order.Sequential)
            {
                return CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.Chapters.Count);
            }

            return CompareByReverse(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.Chapters.Count);
        }

        private int CompareChapterNumber(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteChapter, y.RemoteChapter, remoteChapter => remoteChapter.Chapters.Select(e => e.ChapterNumber).MinOrDefault());
        }

        private int ComparePeersIfTorrent(DownloadDecision x, DownloadDecision y)
        {
            // Different protocols should get caught when checking the preferred protocol,
            // since we're dealing with the same series in our comparisons
            if (x.RemoteChapter.Release.DownloadProtocol != DownloadProtocol.Torrent ||
                y.RemoteChapter.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return 0;
            }

            return CompareAll(
                CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter =>
                {
                    var seeders = TorrentInfo.GetSeeders(remoteChapter.Release);

                    return seeders.HasValue && seeders.Value > 0 ? Math.Round(Math.Log10(seeders.Value)) : 0;
                }),
                CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter =>
                {
                    var peers = TorrentInfo.GetPeers(remoteChapter.Release);

                    return peers.HasValue && peers.Value > 0 ? Math.Round(Math.Log10(peers.Value)) : 0;
                }));
        }

        private int CompareAgeIfUsenet(DownloadDecision x, DownloadDecision y)
        {
            if (x.RemoteChapter.Release.DownloadProtocol != DownloadProtocol.Usenet ||
                y.RemoteChapter.Release.DownloadProtocol != DownloadProtocol.Usenet)
            {
                return 0;
            }

            return CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter =>
            {
                var ageHours = remoteChapter.Release.AgeHours;
                var age = remoteChapter.Release.Age;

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
            var sizeCompare =  CompareBy(x.RemoteChapter, y.RemoteChapter, remoteChapter =>
            {
                var qualityProfile = remoteChapter.Series.QualityProfile.Value;
                var qualityIndex = qualityProfile.GetIndex(remoteChapter.ParsedChapterInfo.Quality.Quality, true);
                var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
                var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;
                var preferredSize = item.PreferredSize;
                var pageCount = GetPageCount(remoteChapter);

                // If no value for preferred it means unlimited so fallback to sort largest is best
                if (preferredSize.HasValue && pageCount > 0)
                {
                    var preferredReleaseSize = pageCount * preferredSize.Value.Megabytes();

                    // Calculate closest to the preferred size
                    return Math.Abs((remoteChapter.Release.Size - preferredReleaseSize).Round(200.Megabytes())) * (-1);
                }
                else
                {
                    return remoteChapter.Release.Size.Round(200.Megabytes());
                }
            });

            return sizeCompare;
        }

        private static int GetPageCount(RemoteChapter remoteChapter)
        {
            if (remoteChapter.Chapters.Count == 0)
            {
                return remoteChapter.Series.PagesPerChapter;
            }

            return remoteChapter.Chapters.Sum(chapter => chapter.PageCount > 0 ? chapter.PageCount : remoteChapter.Series.PagesPerChapter);
        }
    }
}
