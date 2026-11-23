using System;
using System.Collections.Generic;
using System.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicPageColor
    {
        private const int BlockSize = 4;
        private const int MinimumBlocks = 8;
        private const double MinimumTint = 1;
        private const double OffTintDistance = 4;
        private const double TintSaturationCap = 40;
        private const double GrayscaleShare = 2;
        private const double ColorShare = 6;

        public static ComicColorProfile Classify(Image<Rgba32> image)
        {
            var share = GetOffTintShare(image);

            if (share == null)
            {
                return ComicColorProfile.Unknown;
            }

            return share < GrayscaleShare ? ComicColorProfile.Grayscale : share >= ColorShare ? ComicColorProfile.StandardRGB : ComicColorProfile.Unknown;
        }

        public static ComicColorProfile Summarize(IReadOnlyCollection<ComicColorProfile> pages)
        {
            var gray = pages.Count(p => p == ComicColorProfile.Grayscale);
            var color = pages.Count(p => p == ComicColorProfile.StandardRGB);

            if (pages.Count == 0 || (gray + color) * 2 < pages.Count)
            {
                return ComicColorProfile.Unknown;
            }

            if (color * 4 < gray + color)
            {
                return ComicColorProfile.Grayscale;
            }

            return color * 4 > (gray + color) * 3 ? ComicColorProfile.StandardRGB : ComicColorProfile.PartialColor;
        }

        private static double? GetOffTintShare(Image<Rgba32> image)
        {
            var block = image.Width / BlockSize < MinimumBlocks || image.Height / BlockSize < MinimumBlocks ? 1 : BlockSize;
            var columns = image.Width / block;
            var rows = image.Height / block;
            var cb = new double[columns * rows];
            var cr = new double[columns * rows];
            var count = 0;

            image.ProcessPixelRows(accessor =>
            {
                var red = new long[columns];
                var green = new long[columns];
                var blue = new long[columns];
                var opaque = new int[columns];

                for (var row = 0; row < rows; row++)
                {
                    Array.Clear(red);
                    Array.Clear(green);
                    Array.Clear(blue);
                    Array.Clear(opaque);

                    for (var y = row * block; y < (row + 1) * block; y++)
                    {
                        var span = accessor.GetRowSpan(y);

                        for (var x = 0; x < columns * block; x++)
                        {
                            var pixel = span[x];

                            if (pixel.A > 0)
                            {
                                var column = x / block;
                                red[column] += pixel.R;
                                green[column] += pixel.G;
                                blue[column] += pixel.B;
                                opaque[column]++;
                            }
                        }
                    }

                    for (var column = 0; column < columns; column++)
                    {
                        if (opaque[column] == 0)
                        {
                            continue;
                        }

                        var r = (double)red[column] / opaque[column];
                        var g = (double)green[column] / opaque[column];
                        var b = (double)blue[column] / opaque[column];
                        var luma = (0.299 * r) + (0.587 * g) + (0.114 * b);

                        cb[count] = 0.564 * (b - luma);
                        cr[count] = 0.713 * (r - luma);
                        count++;
                    }
                }
            });

            if (count == 0)
            {
                return null;
            }

            double meanCb = 0;
            double meanCr = 0;

            for (var i = 0; i < count; i++)
            {
                meanCb += cb[i];
                meanCr += cr[i];
            }

            meanCb /= count;
            meanCr /= count;

            var tint = Math.Sqrt((meanCb * meanCb) + (meanCr * meanCr));
            var directionCb = tint < MinimumTint ? 0 : meanCb / tint;
            var directionCr = tint < MinimumTint ? 0 : meanCr / tint;
            var off = 0;

            for (var i = 0; i < count; i++)
            {
                var along = Math.Clamp((cb[i] * directionCb) + (cr[i] * directionCr), 0, TintSaturationCap);
                var distanceCb = cb[i] - (along * directionCb);
                var distanceCr = cr[i] - (along * directionCr);

                if ((distanceCb * distanceCb) + (distanceCr * distanceCr) > OffTintDistance * OffTintDistance)
                {
                    off++;
                }
            }

            return 100.0 * off / count;
        }
    }
}
