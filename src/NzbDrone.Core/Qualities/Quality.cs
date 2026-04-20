using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Qualities
{
    public class Quality : IEmbeddedDocument, IEquatable<Quality>
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public QualitySource Source { get; set; }
        public ResolutionTier Tier { get; set; }

        public Quality()
        {
        }

        private Quality(int id, string name, QualitySource source, ResolutionTier tier)
        {
            Id = id;
            Name = name;
            Source = source;
            Tier = tier;
        }

        public override string ToString()
        {
            return Name;
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }

        public bool Equals(Quality other)
        {
            if (ReferenceEquals(null, other))
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Id.Equals(other.Id);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj))
            {
                return false;
            }

            if (ReferenceEquals(this, obj))
            {
                return true;
            }

            return Equals(obj as Quality);
        }

        public static bool operator ==(Quality left, Quality right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(Quality left, Quality right)
        {
            return !Equals(left, right);
        }

        public static Quality Unknown => new Quality(0, "Unknown", QualitySource.Unknown, ResolutionTier.Unknown);
        public static Quality CamELQ => new Quality(10, "Cam ELQ", QualitySource.Cam, ResolutionTier.ELQ);
        public static Quality CamLQ => new Quality(11, "Cam LQ", QualitySource.Cam, ResolutionTier.LQ);
        public static Quality CamMQ => new Quality(12, "Cam MQ", QualitySource.Cam, ResolutionTier.MQ);
        public static Quality WebRipELQ => new Quality(20, "WebRip ELQ", QualitySource.WebRip, ResolutionTier.ELQ);
        public static Quality WebRipLQ => new Quality(21, "WebRip LQ", QualitySource.WebRip, ResolutionTier.LQ);
        public static Quality WebRipMQ => new Quality(22, "WebRip MQ", QualitySource.WebRip, ResolutionTier.MQ);
        public static Quality WebRipHQ => new Quality(23, "WebRip HQ", QualitySource.WebRip, ResolutionTier.HQ);
        public static Quality ScanELQ => new Quality(30, "Scan ELQ", QualitySource.Scan, ResolutionTier.ELQ);
        public static Quality ScanLQ => new Quality(31, "Scan LQ", QualitySource.Scan, ResolutionTier.LQ);
        public static Quality ScanMQ => new Quality(32, "Scan MQ", QualitySource.Scan, ResolutionTier.MQ);
        public static Quality ScanHQ => new Quality(33, "Scan HQ", QualitySource.Scan, ResolutionTier.HQ);
        public static Quality ScanUHQ => new Quality(34, "Scan UHQ", QualitySource.Scan, ResolutionTier.UHQ);
        public static Quality RetailLQ => new Quality(41, "Retail LQ", QualitySource.Retail, ResolutionTier.LQ);
        public static Quality RetailMQ => new Quality(42, "Retail MQ", QualitySource.Retail, ResolutionTier.MQ);
        public static Quality RetailHQ => new Quality(43, "Retail HQ", QualitySource.Retail, ResolutionTier.HQ);
        public static Quality RetailUHQ => new Quality(44, "Retail UHQ", QualitySource.Retail, ResolutionTier.UHQ);
        public static Quality HybridLQ => new Quality(51, "Hybrid LQ", QualitySource.Hybrid, ResolutionTier.LQ);
        public static Quality HybridMQ => new Quality(52, "Hybrid MQ", QualitySource.Hybrid, ResolutionTier.MQ);
        public static Quality HybridHQ => new Quality(53, "Hybrid HQ", QualitySource.Hybrid, ResolutionTier.HQ);
        public static Quality HybridUHQ => new Quality(54, "Hybrid UHQ", QualitySource.Hybrid, ResolutionTier.UHQ);
        public static Quality DigitalLQ => new Quality(61, "Digital LQ", QualitySource.Digital, ResolutionTier.LQ);
        public static Quality DigitalMQ => new Quality(62, "Digital MQ", QualitySource.Digital, ResolutionTier.MQ);
        public static Quality DigitalHQ => new Quality(63, "Digital HQ", QualitySource.Digital, ResolutionTier.HQ);
        public static Quality DigitalUHQ => new Quality(64, "Digital UHQ", QualitySource.Digital, ResolutionTier.UHQ);
        public static Quality DigitalVector => new Quality(65, "Digital Vector", QualitySource.Digital, ResolutionTier.Vector);
        public static Quality Master => new Quality(74, "Master", QualitySource.Master, ResolutionTier.UHQ);
        public static Quality MasterVector => new Quality(75, "Master Vector", QualitySource.Master, ResolutionTier.Vector);

        static Quality()
        {
            All = new List<Quality>
            {
                Unknown,
                CamELQ,
                CamLQ,
                CamMQ,
                WebRipELQ,
                WebRipLQ,
                WebRipMQ,
                WebRipHQ,
                ScanELQ,
                ScanLQ,
                ScanMQ,
                ScanHQ,
                ScanUHQ,
                RetailLQ,
                RetailMQ,
                RetailHQ,
                RetailUHQ,
                HybridLQ,
                HybridMQ,
                HybridHQ,
                HybridUHQ,
                DigitalLQ,
                DigitalMQ,
                DigitalHQ,
                DigitalUHQ,
                DigitalVector,
                Master,
                MasterVector
            };

            AllLookup = All.ToDictionary(q => q.Id, q => q);

            DefaultQualityDefinitions = new HashSet<QualityDefinition>
            {
                new QualityDefinition(Quality.Unknown)       { Weight = 1,  MinSize = 1,   MaxSize = 500,  PreferredSize = 50 },
                new QualityDefinition(Quality.CamELQ)        { Weight = 10,  MinSize = 2,   MaxSize = 15,   PreferredSize = 8,   GroupName = "Camera" },
                new QualityDefinition(Quality.WebRipELQ)     { Weight = 11,  MinSize = 2,   MaxSize = 15,   PreferredSize = 8,   GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanELQ)       { Weight = 12,  MinSize = 3,   MaxSize = 20,   PreferredSize = 10,  GroupName = "Scan" },
                new QualityDefinition(Quality.CamLQ)         { Weight = 20, MinSize = 5,   MaxSize = 30,   PreferredSize = 15,  GroupName = "Camera" },
                new QualityDefinition(Quality.WebRipLQ)      { Weight = 21, MinSize = 5,   MaxSize = 30,   PreferredSize = 15,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanLQ)        { Weight = 22, MinSize = 10,  MaxSize = 50,   PreferredSize = 25,  GroupName = "Scan" },
                new QualityDefinition(Quality.RetailLQ)      { Weight = 23, MinSize = 15,  MaxSize = 80,   PreferredSize = 40,  GroupName = "Retail" },
                new QualityDefinition(Quality.HybridLQ)      { Weight = 24, MinSize = 20,  MaxSize = 100,  PreferredSize = 50,  GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalLQ)     { Weight = 25, MinSize = 10,  MaxSize = 60,   PreferredSize = 30,  GroupName = "Digital" },
                new QualityDefinition(Quality.CamMQ)         { Weight = 30, MinSize = 10,  MaxSize = 60,   PreferredSize = 30,  GroupName = "Camera" },
                new QualityDefinition(Quality.WebRipMQ)      { Weight = 31, MinSize = 10,  MaxSize = 60,   PreferredSize = 30,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanMQ)        { Weight = 32, MinSize = 25,  MaxSize = 100,  PreferredSize = 60,  GroupName = "Scan" },
                new QualityDefinition(Quality.RetailMQ)      { Weight = 33, MinSize = 30,  MaxSize = 150,  PreferredSize = 80,  GroupName = "Retail" },
                new QualityDefinition(Quality.HybridMQ)      { Weight = 34, MinSize = 40,  MaxSize = 200,  PreferredSize = 100, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalMQ)     { Weight = 35, MinSize = 25,  MaxSize = 120,  PreferredSize = 60,  GroupName = "Digital" },
                new QualityDefinition(Quality.WebRipHQ)      { Weight = 41, MinSize = 20,  MaxSize = 100,  PreferredSize = 50,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanHQ)        { Weight = 42, MinSize = 50,  MaxSize = 200,  PreferredSize = 120, GroupName = "Scan" },
                new QualityDefinition(Quality.RetailHQ)      { Weight = 43, MinSize = 60,  MaxSize = 300,  PreferredSize = 150, GroupName = "Retail" },
                new QualityDefinition(Quality.HybridHQ)      { Weight = 44, MinSize = 80,  MaxSize = 400,  PreferredSize = 200, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalHQ)     { Weight = 45, MinSize = 50,  MaxSize = 250,  PreferredSize = 120, GroupName = "Digital" },
                new QualityDefinition(Quality.ScanUHQ)       { Weight = 52, MinSize = 100, MaxSize = 400,  PreferredSize = 250, GroupName = "Scan" },
                new QualityDefinition(Quality.RetailUHQ)     { Weight = 53, MinSize = 120, MaxSize = 600,  PreferredSize = 300, GroupName = "Retail" },
                new QualityDefinition(Quality.HybridUHQ)     { Weight = 54, MinSize = 150, MaxSize = 800,  PreferredSize = 400, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalUHQ)    { Weight = 55, MinSize = 100, MaxSize = 800,  PreferredSize = 250, GroupName = "Digital" },
                new QualityDefinition(Quality.Master)        { Weight = 56, MinSize = 200, MaxSize = null, PreferredSize = 600,  GroupName = "Master" },
                new QualityDefinition(Quality.DigitalVector) { Weight = 65, MinSize = 5,   MaxSize = 200,  PreferredSize = 100,  GroupName = "Digital" },
                new QualityDefinition(Quality.MasterVector)  { Weight = 66, MinSize = 5,  MaxSize = null, PreferredSize = 100,  GroupName = "Master" }
            };
        }

        public static class HeightThresholds
        {
            public const int ELQ_Max = 799;    // < 800px
            public const int LQ_Max = 1399;    // 800 - 1399px
            public const int MQ_Max = 2199;    // 1400 - 2199px
            public const int HQ_Max = 3199;    // 2200 - 3199px
            public const int UHQ_Max = 7499;   // 3200 - 7499px
        }

        public static class WidthThresholds
        {
            public const int ELQ_Max = 599;    // < 600px
            public const int LQ_Max = 1099;    // 600 - 1099px
            public const int MQ_Max = 1699;    // 1100 - 1699px
            public const int HQ_Max = 2499;    // 1700 - 2499px
            public const int UHQ_Max = 5999;   // 2500-5999px
        }

        public static ResolutionTier GetTierFromHeight(int pixelHeight) => pixelHeight switch
        {
            <= HeightThresholds.ELQ_Max => ResolutionTier.ELQ,
            <= HeightThresholds.LQ_Max => ResolutionTier.LQ,
            <= HeightThresholds.MQ_Max => ResolutionTier.MQ,
            <= HeightThresholds.HQ_Max => ResolutionTier.HQ,
            <= HeightThresholds.UHQ_Max => ResolutionTier.UHQ,
            _ => ResolutionTier.Unknown
        };

        public static ResolutionTier GetTierFromWidth(int pixelWidth) => pixelWidth switch
        {
            <= WidthThresholds.ELQ_Max => ResolutionTier.ELQ,
            <= WidthThresholds.LQ_Max => ResolutionTier.LQ,
            <= WidthThresholds.MQ_Max => ResolutionTier.MQ,
            <= WidthThresholds.HQ_Max => ResolutionTier.HQ,
            <= WidthThresholds.UHQ_Max => ResolutionTier.UHQ,
            _ => ResolutionTier.Unknown
        };

        public static DimensionRange GetHeightRangeForTier(ResolutionTier tier) => tier switch
        {
            ResolutionTier.ELQ => new DimensionRange(0, HeightThresholds.ELQ_Max),
            ResolutionTier.LQ => new DimensionRange(HeightThresholds.ELQ_Max + 1, HeightThresholds.LQ_Max),
            ResolutionTier.MQ => new DimensionRange(HeightThresholds.LQ_Max + 1, HeightThresholds.MQ_Max),
            ResolutionTier.HQ => new DimensionRange(HeightThresholds.MQ_Max + 1, HeightThresholds.HQ_Max),
            ResolutionTier.UHQ => new DimensionRange(HeightThresholds.HQ_Max + 1, 9999),
            ResolutionTier.Vector => new DimensionRange(0, 0),
            _ => new DimensionRange(0, 9999)
        };

        public static DimensionRange GetWidthRangeForTier(ResolutionTier tier) => tier switch
        {
            ResolutionTier.ELQ => new DimensionRange(0, WidthThresholds.ELQ_Max),
            ResolutionTier.LQ => new DimensionRange(WidthThresholds.ELQ_Max + 1, WidthThresholds.LQ_Max),
            ResolutionTier.MQ => new DimensionRange(WidthThresholds.LQ_Max + 1, WidthThresholds.MQ_Max),
            ResolutionTier.HQ => new DimensionRange(WidthThresholds.MQ_Max + 1, WidthThresholds.HQ_Max),
            ResolutionTier.UHQ => new DimensionRange(WidthThresholds.HQ_Max + 1, 9999),
            ResolutionTier.Vector => new DimensionRange(0, 0),
            _ => new DimensionRange(0, 9999)
        };

        public static bool ShouldMeasureAgainstHeight(Series series, int height, int width)
        {
            // TODO: Replace with explicit ReadingDirection/Format field once MangaBaka exposes
            // it in the API. Webtoon (vertical scroll) format will then be a Format marker.
            // Webtoon/vertical-strip pages have extreme height:width ratios (typically > 3:1).
            if (width > 0 && height > 0 && height > width * 3)
            {
                return false;
            }

            return true;
        }

        public static readonly List<Quality> All;

        public static readonly Dictionary<int, Quality> AllLookup;

        public static readonly HashSet<QualityDefinition> DefaultQualityDefinitions;

        public static Quality FindById(int id)
        {
            if (id == 0)
            {
                return Unknown;
            }

            if (!AllLookup.TryGetValue(id, out var quality))
            {
                throw new ArgumentException("ID does not match a known quality", nameof(id));
            }

            return quality;
        }

        public static explicit operator Quality(int id)
        {
            return FindById(id);
        }

        public static explicit operator int(Quality quality)
        {
            return quality.Id;
        }
    }
}
