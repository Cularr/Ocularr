using System.IO;
using System.Text;
using ICSharpCode.SharpZipLib.Zip;

namespace NzbDrone.Core.MediaFiles
{
    public class ZipXmlDataSource : IStaticDataSource
    {
        private readonly byte[] _bytes;

        public ZipXmlDataSource(string xml)
        {
            _bytes = Encoding.UTF8.GetBytes(xml);
        }

        public Stream GetSource()
        {
            return new MemoryStream(_bytes);
        }
    }
}
