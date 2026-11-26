namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public class ComicPageSampleModel
    {
        public int PageIndex { get; set; }      // 0-based
        public string EntryName { get; set; }   // filename inside archive
        public string ImageFormat { get; set; } // "JPEG", "PNG", "WebP"
        public int Width { get; set; }
        public int Height { get; set; }
        public long FileSize { get; set; }
        public ComicColorProfile ColorProfile { get; set; }
        public int? JpegQuality { get; set; }
        public bool IsCover { get; set; }
        public byte[] TopEdge { get; set; }
        public byte[] BottomEdge { get; set; }
    }
}
