namespace NzbDrone.Core.MediaFiles
{
    public class DeletedWorkFile
    {
        public string RecycleBinPath { get; set; }
        public WorkFile WorkFile { get; set; }

        public DeletedWorkFile(WorkFile workFile, string recycleBinPath)
        {
            WorkFile = workFile;
            RecycleBinPath = recycleBinPath;
        }
    }
}
