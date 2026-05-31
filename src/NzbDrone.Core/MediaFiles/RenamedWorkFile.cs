namespace NzbDrone.Core.MediaFiles
{
    public class RenamedWorkFile
    {
        public WorkFile WorkFile { get; set; }
        public string PreviousPath { get; set; }
        public string PreviousRelativePath { get; set; }
    }
}
