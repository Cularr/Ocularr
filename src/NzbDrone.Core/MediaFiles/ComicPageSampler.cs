using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicPageSampler
    {
        public const int MaxSamples = 48;

        private const int SamplePairs = MaxSamples / 2;
        private const int MinimumSkipCount = 4;
        private const int MaxFrontSkip = 5;
        private const int MaxBackSkip = 3;

        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(ComicPageSampler));
        private static readonly int Parallelism = Math.Min(4, Environment.ProcessorCount);

        public static List<int> GetSampleIndices(int count)
        {
            var skip = count < MinimumSkipCount ? 0 : (count + 19) / 20;
            var first = Math.Min(skip, MaxFrontSkip);
            var end = count - Math.Min(skip, MaxBackSkip);
            var window = end - first;

            if (window <= MaxSamples)
            {
                return Enumerable.Range(first, Math.Max(0, window)).ToList();
            }

            var indices = new List<int>();

            for (var i = 0; i < SamplePairs; i++)
            {
                var anchor = first + (int)((long)i * (window - 2) / (SamplePairs - 1));
                indices.Add(anchor);
                indices.Add(anchor + 1);
            }

            return indices;
        }

        public static List<ComicPageSampleModel> Collect(string source, int count, Func<int, ComicPageSampleModel> read)
        {
            var samples = new List<ComicPageSampleModel>();

            foreach (var index in GetSampleIndices(count))
            {
                try
                {
                    var sample = read(index);

                    if (sample != null)
                    {
                        sample.PageIndex = index;
                        samples.Add(sample);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Debug(ex, "Failed to sample {0} image {1}", source, index);
                }
            }

            return samples;
        }

        public static IEnumerable<ComicPageData> ReadPages(string source, IEnumerable<int> indices, Func<int, Stream> open)
        {
            foreach (var index in indices)
            {
                var data = ReadPage(source, index, open);

                if (data != null)
                {
                    yield return new ComicPageData(index, data);
                }
            }
        }

        public static List<ComicPageSampleModel> Decode(IVipsImageService vipsImageService, string source, IEnumerable<ComicPageData> pages)
        {
            var samples = new ConcurrentBag<ComicPageSampleModel>();

            try
            {
                Parallel.ForEach(Partitioner.Create(pages, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = Parallelism }, page =>
                {
                    using var data = page.Data;

                    try
                    {
                        var sample = vipsImageService.ReadPage(data);
                        sample.PageIndex = page.Index;
                        samples.Add(sample);
                    }
                    catch (Exception ex)
                    {
                        Logger.Debug(ex, "Failed to sample {0} image {1}", source, page.Index);
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Failed to read {0} images", source);
            }

            return samples.OrderBy(s => s.PageIndex).ToList();
        }

        public static void SampleArchive(IComicReadCache cache, IComicArchiveService archiveService, IVipsImageService vipsImageService, string archivePath, ComicMediaInfoModel model, List<ComicPageInfo> pages, ComicMediaInfoModel previous)
        {
            var entries = cache.GetImageEntries(archiveService, archivePath);
            model.PageCount = entries.Count;
            model.IsUpscaled |= entries.Any(UpscaleParser.IsUpscaledPage);

            if (Reuse(previous, model))
            {
                return;
            }

            var positions = GetSampleIndices(entries.Count).DistinctBy(i => entries[i]).ToDictionary(i => entries[i], StringComparer.Ordinal);
            var samples = Decode(vipsImageService, "archive", archiveService.ReadEntries(archivePath, positions.Keys)
                .Where(e => positions.ContainsKey(e.Entry))
                .Select(e => new ComicPageData(positions[e.Entry], e.Data)));

            foreach (var sample in samples)
            {
                sample.IsCover = pages?.Any(p => p.Image == sample.PageIndex && p.Type is ComicPageType.FrontCover or ComicPageType.BackCover or ComicPageType.InnerCover) == true;
            }

            ProcessSamples(samples, model);
        }

        public static bool Reuse(ComicMediaInfoModel previous, ComicMediaInfoModel model)
        {
            if (previous == null || previous.SchemaRevision != model.SchemaRevision || previous.PageCount == 0 || previous.PageCount != model.PageCount)
            {
                return false;
            }

            model.ImageFormat = previous.ImageFormat;
            model.ImageWidth = previous.ImageWidth;
            model.ImageHeight = previous.ImageHeight;
            model.ColorProfile = previous.ColorProfile;
            model.IsWebtoon = previous.IsWebtoon;
            model.JpegQuality = previous.JpegQuality;

            return true;
        }

        public static void ProcessSamples(List<ComicPageSampleModel> samples, ComicMediaInfoModel model)
        {
            if (samples.Count == 0)
            {
                return;
            }

            var story = samples.Where(s => !s.IsCover).ToList();

            if (story.Count == 0)
            {
                story = samples;
            }

            model.IsWebtoon = ComicPageLayout.IsWebtoon(story);

            var winningTier = story.GroupBy(s => ComicPageLayout.GetTier(s.Height, s.Width, model.IsWebtoon))
                .OrderByDescending(g => g.Count()).First();
            var dim = winningTier.OrderBy(s => (long)s.Width * s.Height).ToList().Median();
            model.ImageWidth = dim.Width;
            model.ImageHeight = dim.Height;
            model.ImageFormat = story.GroupBy(s => s.ImageFormat).OrderByDescending(g => g.Count()).First().Key;
            model.ColorProfile = ComicPageColor.Summarize(story.Select(s => s.ColorProfile).ToList());

            var qualities = story.Where(s => s.JpegQuality.HasValue).Select(s => s.JpegQuality.Value).OrderBy(q => q).ToList();
            model.JpegQuality = qualities.Count * 2 > story.Count ? qualities.Median() : null;
        }

        private static MemoryStream ReadPage(string source, int index, Func<int, Stream> open)
        {
            try
            {
                using var stream = open(index);

                return stream == null ? null : LimitedRead.ToImage(stream, stream.CanSeek ? stream.Length - stream.Position : 0, ComicImageReader.MaxSampleBytes, $"{source} image {index}");
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "Failed to sample {0} image {1}", source, index);
                return null;
            }
        }
    }
}
