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
        public static Quality WebRipCAM => new Quality(1, "WebRip CAM", QualitySource.WebRip, ResolutionTier.CAM);
        public static Quality WebRipSD => new Quality(2, "WebRip SD", QualitySource.WebRip, ResolutionTier.SD);
        public static Quality WebRipHD => new Quality(3, "WebRip HD", QualitySource.WebRip, ResolutionTier.HD);
        public static Quality WebRipFHD => new Quality(4, "WebRip FHD", QualitySource.WebRip, ResolutionTier.FHD);
        public static Quality ScanCAM => new Quality(10, "Scan CAM", QualitySource.Scan, ResolutionTier.CAM);
        public static Quality ScanSD => new Quality(11, "Scan SD", QualitySource.Scan, ResolutionTier.SD);
        public static Quality ScanHD => new Quality(12, "Scan HD", QualitySource.Scan, ResolutionTier.HD);
        public static Quality ScanFHD => new Quality(13, "Scan FHD", QualitySource.Scan, ResolutionTier.FHD);
        public static Quality ScanUHD => new Quality(14, "Scan UHD", QualitySource.Scan, ResolutionTier.UHD);
        public static Quality RetailSD => new Quality(30, "Retail SD", QualitySource.Retail, ResolutionTier.SD);
        public static Quality RetailHD => new Quality(31, "Retail HD", QualitySource.Retail, ResolutionTier.HD);
        public static Quality RetailFHD => new Quality(32, "Retail FHD", QualitySource.Retail, ResolutionTier.FHD);
        public static Quality RetailUHD => new Quality(33, "Retail UHD", QualitySource.Retail, ResolutionTier.UHD);
        public static Quality HybridSD => new Quality(35, "Hybrid SD", QualitySource.Hybrid, ResolutionTier.SD);
        public static Quality HybridHD => new Quality(36, "Hybrid HD", QualitySource.Hybrid, ResolutionTier.HD);
        public static Quality HybridFHD => new Quality(37, "Hybrid FHD", QualitySource.Hybrid, ResolutionTier.FHD);
        public static Quality HybridUHD => new Quality(38, "Hybrid UHD", QualitySource.Hybrid, ResolutionTier.UHD);
        public static Quality DigitalSD => new Quality(40, "Digital SD", QualitySource.Digital, ResolutionTier.SD);
        public static Quality DigitalHD => new Quality(41, "Digital HD", QualitySource.Digital, ResolutionTier.HD);
        public static Quality DigitalFHD => new Quality(42, "Digital FHD", QualitySource.Digital, ResolutionTier.FHD);
        public static Quality DigitalUHD => new Quality(43, "Digital UHD", QualitySource.Digital, ResolutionTier.UHD);
        public static Quality DigitalVector => new Quality(44, "Digital Vector", QualitySource.Digital, ResolutionTier.Vector);
        public static Quality Master => new Quality(90, "Master", QualitySource.Master, ResolutionTier.UHD);
        public static Quality MasterVector => new Quality(91, "Master Vector", QualitySource.Master, ResolutionTier.Vector);

        static Quality()
        {
            All = new List<Quality>
            {
                Unknown,
                WebRipCAM,
                WebRipSD,
                WebRipHD,
                WebRipFHD,
                ScanCAM,
                ScanSD,
                ScanHD,
                ScanFHD,
                ScanUHD,
                RetailSD,
                RetailHD,
                RetailFHD,
                RetailUHD,
                HybridSD,
                HybridHD,
                HybridFHD,
                HybridUHD,
                DigitalSD,
                DigitalHD,
                DigitalFHD,
                DigitalUHD,
                DigitalVector,
                Master,
                MasterVector
            };

            AllLookup = All.ToDictionary(q => q.Id, q => q);

            DefaultQualityDefinitions = new HashSet<QualityDefinition>
            {
                new QualityDefinition(Quality.Unknown) { Weight = 1,  MinSize = 1, MaxSize = 500, PreferredSize = 50 },
                new QualityDefinition(Quality.WebRipCAM) { Weight = 2,  MinSize = 2,   MaxSize = 15,   PreferredSize = 8,   GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanCAM)   { Weight = 5,  MinSize = 3,   MaxSize = 20,   PreferredSize = 10,  GroupName = "Scan" },
                new QualityDefinition(Quality.WebRipSD)  { Weight = 10, MinSize = 5,   MaxSize = 30,   PreferredSize = 15,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanSD)    { Weight = 12, MinSize = 10,  MaxSize = 50,   PreferredSize = 25,  GroupName = "Scan" },
                new QualityDefinition(Quality.RetailSD)  { Weight = 14, MinSize = 15,  MaxSize = 80,   PreferredSize = 40,  GroupName = "Retail" },
                new QualityDefinition(Quality.HybridSD)  { Weight = 16, MinSize = 20,  MaxSize = 100,  PreferredSize = 50,  GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalSD)     { Weight = 18, MinSize = 10,  MaxSize = 60,   PreferredSize = 30,  GroupName = "Digital" },
                new QualityDefinition(Quality.WebRipHD)  { Weight = 20, MinSize = 10,  MaxSize = 60,   PreferredSize = 30,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanHD)    { Weight = 22, MinSize = 25,  MaxSize = 100,  PreferredSize = 60,  GroupName = "Scan" },
                new QualityDefinition(Quality.RetailHD)  { Weight = 24, MinSize = 30,  MaxSize = 150,  PreferredSize = 80,  GroupName = "Retail" },
                new QualityDefinition(Quality.HybridHD)  { Weight = 26, MinSize = 40,  MaxSize = 200,  PreferredSize = 100, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalHD)     { Weight = 28, MinSize = 25,  MaxSize = 120,  PreferredSize = 60,  GroupName = "Digital" },
                new QualityDefinition(Quality.WebRipFHD) { Weight = 30, MinSize = 20,  MaxSize = 100,  PreferredSize = 50,  GroupName = "WebRip" },
                new QualityDefinition(Quality.ScanFHD)   { Weight = 32, MinSize = 50,  MaxSize = 200,  PreferredSize = 120, GroupName = "Scan" },
                new QualityDefinition(Quality.RetailFHD) { Weight = 34, MinSize = 60,  MaxSize = 300,  PreferredSize = 150, GroupName = "Retail" },
                new QualityDefinition(Quality.HybridFHD) { Weight = 36, MinSize = 80,  MaxSize = 400,  PreferredSize = 200, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalFHD)    { Weight = 38, MinSize = 50,  MaxSize = 250,  PreferredSize = 120, GroupName = "Digital" },
                new QualityDefinition(Quality.ScanUHD)   { Weight = 40, MinSize = 100, MaxSize = 400,  PreferredSize = 250, GroupName = "Scan" },
                new QualityDefinition(Quality.RetailUHD) { Weight = 42, MinSize = 120, MaxSize = 600,  PreferredSize = 300, GroupName = "Retail" },
                new QualityDefinition(Quality.HybridUHD) { Weight = 44, MinSize = 150, MaxSize = 800,  PreferredSize = 400, GroupName = "Hybrid" },
                new QualityDefinition(Quality.DigitalUHD)    { Weight = 46, MinSize = 100, MaxSize = 500,  PreferredSize = 250, GroupName = "Digital" },
                new QualityDefinition(Quality.DigitalVector) { Weight = 55, MinSize = 5,   MaxSize = 100,  PreferredSize = 30,  GroupName = "Digital" },
                new QualityDefinition(Quality.Master)       { Weight = 90, MinSize = 200, MaxSize = null, PreferredSize = 600 },
                new QualityDefinition(Quality.MasterVector) { Weight = 95, MinSize = 20,  MaxSize = null, PreferredSize = 100 }
            };
        }

        public static class HeightThresholds
        {
            public const int CAM_Max = 799;    // < 800px
            public const int SD_Max = 1399;    // 800 - 1399px
            public const int HD_Max = 2199;    // 1400 - 2199px
            public const int FHD_Max = 3199;   // 2200 - 3199px
            public const int UHD_Max = 7499;   // 3200 - 7499px
        }

        public static class WidthThresholds
        {
            public const int CAM_Max = 599;    // < 600px
            public const int SD_Max = 1099;    // 600 - 1099px
            public const int HD_Max = 1699;    // 1100 - 1699px
            public const int FHD_Max = 2499;   // 1700 - 2499px
            public const int UHD_Max = 5999;   // 2500-5999px
        }

        public static ResolutionTier GetTierFromHeight(int pixelHeight) => pixelHeight switch
        {
            <= HeightThresholds.CAM_Max => ResolutionTier.CAM,
            <= HeightThresholds.SD_Max => ResolutionTier.SD,
            <= HeightThresholds.HD_Max => ResolutionTier.HD,
            <= HeightThresholds.FHD_Max => ResolutionTier.FHD,
            <= HeightThresholds.UHD_Max => ResolutionTier.UHD,
            _ => ResolutionTier.Unknown
        };

        public static ResolutionTier GetTierFromWidth(int pixelWidth) => pixelWidth switch
        {
            <= WidthThresholds.CAM_Max => ResolutionTier.CAM,
            <= WidthThresholds.SD_Max => ResolutionTier.SD,
            <= WidthThresholds.HD_Max => ResolutionTier.HD,
            <= WidthThresholds.FHD_Max => ResolutionTier.FHD,
            <= WidthThresholds.UHD_Max => ResolutionTier.UHD,
            _ => ResolutionTier.Unknown
        };

        public static (int Min, int Max) GetHeightRangeForTier(ResolutionTier tier) => tier switch
        {
            ResolutionTier.CAM => (0, HeightThresholds.CAM_Max),
            ResolutionTier.SD => (HeightThresholds.CAM_Max + 1, HeightThresholds.SD_Max),
            ResolutionTier.HD => (HeightThresholds.SD_Max + 1, HeightThresholds.HD_Max),
            ResolutionTier.FHD => (HeightThresholds.HD_Max + 1, HeightThresholds.FHD_Max),
            ResolutionTier.UHD => (HeightThresholds.FHD_Max + 1, 9999),
            ResolutionTier.Vector => (0, 0),
            _ => (0, 9999)
        };

        public static (int Min, int Max) GetWidthRangeForTier(ResolutionTier tier) => tier switch
        {
            ResolutionTier.CAM => (0, WidthThresholds.CAM_Max),
            ResolutionTier.SD => (WidthThresholds.CAM_Max + 1, WidthThresholds.SD_Max),
            ResolutionTier.HD => (WidthThresholds.SD_Max + 1, WidthThresholds.HD_Max),
            ResolutionTier.FHD => (WidthThresholds.HD_Max + 1, WidthThresholds.FHD_Max),
            ResolutionTier.UHD => (WidthThresholds.FHD_Max + 1, 9999),
            ResolutionTier.Vector => (0, 0),
            _ => (0, 9999)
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
