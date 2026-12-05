using System.Linq;
using System.Text;

namespace NzbDrone.Core.Test.MediaFiles
{
    public static class ComicTestImageExtensions
    {
        public static byte[] Repeat(this byte[] pixel, int width, int height)
        {
            var pixels = new byte[pixel.Length * width * height];

            for (var i = 0; i < pixels.Length; i += pixel.Length)
            {
                pixel.CopyTo(pixels, i);
            }

            return pixels;
        }

        public static byte[] ToPng(this byte[] pixels, int width, int height, int bands = 3)
        {
            using var image = NetVips.Image.NewFromMemory(pixels, width, height, bands, NetVips.Enums.BandFormat.Uchar);

            return image.PngsaveBuffer();
        }

        public static byte[] ToJpeg(this byte[] pixels, int width, int height, int bands = 3, int quality = 75)
        {
            using var image = NetVips.Image.NewFromMemory(pixels, width, height, bands, NetVips.Enums.BandFormat.Uchar);

            return image.JpegsaveBuffer(q: quality);
        }

        public static byte[] WithIccSegment(this byte[] jpeg)
        {
            var payload = Encoding.ASCII.GetBytes("ICC_PROFILE\0").Concat(new byte[] { 1, 1 }).Concat(Enumerable.Repeat((byte)0x41, 500)).ToArray();
            var segment = new byte[] { 0xFF, 0xE2, (byte)((payload.Length + 2) >> 8), (byte)(payload.Length + 2) }.Concat(payload);

            return jpeg.Take(2).Concat(segment).Concat(jpeg.Skip(2)).ToArray();
        }
    }
}
