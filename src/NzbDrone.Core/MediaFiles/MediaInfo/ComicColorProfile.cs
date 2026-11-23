namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public enum ComicColorProfile
    {
        Unknown = 0,
        StandardRGB = 1,    // sRGB
        Grayscale = 2,      // black & white
        CMYK = 3,           // print-optimized scan
        AdobeRGB = 4,       // wide gamut professional scan
        WideGamut = 5,      // DCI-P3 or similar
        PartialColor = 6
    }
}
