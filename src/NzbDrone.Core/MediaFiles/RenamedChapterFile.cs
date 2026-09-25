namespace NzbDrone.Core.MediaFiles
{
    public class RenamedChapterFile
    {
        public ChapterFile ChapterFile { get; set; }
        public string PreviousPath { get; set; }
        public string PreviousRelativePath { get; set; }
    }
}
