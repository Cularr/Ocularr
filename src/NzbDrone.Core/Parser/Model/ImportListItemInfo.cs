using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Parser.Model
{
    public class ImportListItemInfo : ModelBase
    {
        public ImportListItemInfo()
        {
            Volumes = new List<Volume>();
        }

        public int ImportListId { get; set; }
        public string ImportList { get; set; }
        public string Title { get; set; }
        public int Year { get; set; }
        public int BakaId { get; set; }

        // TODO: user external links
        public int TmdbId { get; set; }
        public string ImdbId { get; set; }
        public int MalId { get; set; }
        public int AniListId { get; set; }
        public DateTime ReleaseDate { get; set; }
        public List<Volume> Volumes { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", ReleaseDate, Title);
        }
    }
}
