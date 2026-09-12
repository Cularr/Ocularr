using System;
using System.Data;
using System.Globalization;
using Dapper;
using NzbDrone.Core.Indexers;

namespace NzbDrone.Core.Datastore.Converters
{
    public class DownloadProtocolConverter : SqlMapper.TypeHandler<DownloadProtocol>
    {
        public override DownloadProtocol Parse(object value)
        {
            if (value == null || value is DBNull)
            {
                return DownloadProtocol.Unknown;
            }

            return DownloadProtocol.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out var protocol)
                ? protocol
                : DownloadProtocol.Unknown;
        }

        public override void SetValue(IDbDataParameter parameter, DownloadProtocol value)
        {
            parameter.DbType = DbType.String;
            parameter.Value = value.Id;
        }
    }
}
