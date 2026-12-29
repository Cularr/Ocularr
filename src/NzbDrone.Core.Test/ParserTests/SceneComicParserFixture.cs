using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SceneComicParserFixture : CoreTest
    {
        [TestCase("Yen.Press.Series.Title.Vol.07.2026.Retail.Comic.eBook-ReleaseGroup-FTP", "Series Title", 7)]
        [TestCase("DC.Comics.Series.Title.Vol.07.2026.HYBRID.COMIC.eBook-ReleaseGroup-FTP", "Series Title", 7)]
        [TestCase("Yen.Press.-.Series.Title.Vol.07.2026.Retail.Comic.eBook-ReleaseGroup [827b695c3]", "Series Title", 7)]
        [TestCase("Kodansha.-.Series.Title.Vol.07.2021.Hybrid.Comic.eBook-ReleaseGroup-5yU1", "Series Title", 7)]
        [TestCase("TOKYOPOP.Series.Title.Vol.07.2026.HYBRID.MANGA.eBook-ReleaseGroup", "Series Title", 7)]
        [TestCase("Titan.Comics.Series.Title.Vol.07.2026.Retail.Comic.eBook-ReleaseGroup", "Series Title", 7)]
        [TestCase("Series.Title.No.8.T05.2021.FRENCH.HYBRiD.MANGA.eBook-ReleaseGroup", "Series Title No 8", 5)]
        [TestCase("Kodansha.-.Series.Title.7.2021.Hybrid.Comic.eBook-ReleaseGroup", "Series Title", 7)]
        [TestCase("Kodansha.-.Series.Title.12.2021.Hybrid.Comic.eBook-ReleaseGroup", "Series Title", 12)]
        [TestCase("Publisher.-.Series.Title.Book.2.2013.Retail.Comic.eBook-ReleaseGroup", "Series Title", 2)]
        [TestCase("Publisher.-.Series.Title.Book.6.Volume.Title.2018.Retail.Comic.eBook-ReleaseGroup", "Series Title", 6)]
        [TestCase("Image.Comics.-.Series.Title.Compendium.3.2022.HYBRID.COMIC.eBook-ReleaseGroup", "Series Title Compendium", 3)]
        public void should_parse_scene_volume(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(volume);
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Series.Title.N4468-4469.2023.FRENCH.HYBRiD.MAGAZiNE.COMiC.CBZ.eBook-Group", 4468, 4469)]
        [TestCase("Series.Title.No.18-19.2025.SWEDiSH.HYBRiD.COMiC.eBook-Group-FTP", 18, 19)]
        public void should_parse_scene_issue_range(string title, int first, int last)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(first, last);
        }

        [TestCase("Publisher.-.Series.Title.3.Issue.Title.2022.Hybrid.Comic.eBook-Group", "Series Title", 3)]
        [TestCase("Cross.Cult.Series.Title.2.2022.German.Hybrid.Comic.eBook-ReleaseGroup", "Series Title", 2)]
        [TestCase("Series.Title.N19.2025.FRENCH.HYBRiD.MAGAZiNE.eBook-ReleaseGroup", "Series Title", 19)]
        [TestCase("DC.Comics.-.Series.Title.1999-2001.No.12.2011.HYBRID.COMIC.eBook-ReleaseGroup", "Series Title", 12)]
        [TestCase("Series.Title.No.01.2025.HYBRID.MANGA.eBook-ReleaseGroup1", "Series Title", 1)]
        [TestCase("Rapture.Productions.Series.Title.No.01.2025.HYBRID.MANGA.eBook-ReleaseGroup1-FTP", "Series Title", 1)]
        [TestCase("Series Title V1 452", "Series Title", 452)]
        [TestCase("Series Title V2 009(2014)(4 covers)(Digital)(ReleaseGroup-HD)", "Series Title", 9)]
        [TestCase("Series Title v2 001 1984 Publisher c2c ReleaseGroup", "Series Title", 1)]
        [TestCase("Series Title v1 04 Issue Title (2007) (Digital) (ReleaseGroup)", "Series Title", 4)]
        [TestCase("Series Title v2 - 006 (2020) (digital) (ReleaseGroup)", "Series Title", 6)]
        [TestCase("(2001-12) - Series Title - v2 - 042 - 544", "Series Title", 42)]
        [TestCase("Series Title v2 - 07", "Series Title", 7)]
        [TestCase("Series Title v2 - 15", "Series Title", 15)]
        [TestCase("Series Title 34(2013)(Digital)(C9-ReleaseGroup)", "Series Title", 34)]
        [TestCase("Series Title 9(c2c)(2013)(ReleaseGroup)", "Series Title", 9)]
        [TestCase("COMIC Series Title 15 - Issue Title cbr", "Series Title", 15)]
        [TestCase("Series.Title.2006.Nro.13.Comic.FiNNiSH.eBook-Group", "Series Title", 13)]
        public void should_parse_comic_issue(string postTitle, string title, int issue)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)issue);
        }

        [TestCase("Series.Title.Vol.07.2026.Retail.Comic.eBook-BitBook-FTP", "BitBook")]
        [TestCase("Series.Title.Vol.07.2026.Retail.Comic.eBook-ReleaseGroup-5yU1", "ReleaseGroup")]
        [TestCase("Series.Title.Vol.07.2026.HYBRID.COMIC.eBook-ReleaseGroup [ad47b671f]", "ReleaseGroup")]
        public void should_ignore_repost_suffix(string postTitle, string group)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var original = Parser.Parser.ParseTitle(postTitle[..(postTitle.IndexOf(group) + group.Length)]);

            result.ReleaseGroup.Should().Be(group);
            result.Quality.Quality.Should().Be(original.Quality.Quality);
        }

        [TestCase("Marvel.-.Series.Title.2023.Hybrid.Comic.eBook-ReleaseGroup", "Series Title", 2023)]
        [TestCase("Publisher.-.Series.Title.Part.2023.Hybrid.Comic.eBook-ReleaseGroup", "Series Title Part", 2023)]
        [TestCase("Oni.Press.Series.Title.2024.Retail.Comic.eBook-ReleaseGroup-FTP", "Series Title", 2024)]
        [TestCase("Series.Title.2025.FRENCH.HYBRiD.COMiC.CBZ.eBook-ReleaseGroup", "Series Title", 2025)]
        [TestCase("DC.Comics.-.Series.Title.1998-2009.Volume.Title.Omnibus.2021.HYBRID.COMIC.INTERNAL.eBook-ReleaseGroup", "Series Title Volume Title Omnibus", 2021)]
        [TestCase("Series Title! (FCBD 2015) (c2c) (ReleaseGroup-HD)", "Series Title!", 2015)]
        [TestCase("Series Title - Subtitle 2007 Digital Group", "Series Title - Subtitle", 2007)]
        [TestCase("Series Title 2014 scan Group resized", "Series Title", 2014)]
        public void should_parse_year_without_number_as_volume_title(string postTitle, string title, int year)
        {
            Parser.Parser.ParseTitle(postTitle).Should().BeNull();

            var result = Parser.Parser.ParseVolumeTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.SeriesTitleInfo.Year.Should().Be(year);
        }
    }
}
