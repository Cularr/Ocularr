using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetronInfoLanguageFixture : CoreTest<ComicTagMapper>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMarkdownTextConverter>(new MarkdownTextConverter());
        }

        [Test]
        public void should_write_undetermined_language_when_unknown()
        {
            var xml = new MetronInfoXmlWriter().Write(new MetronInfoModel { Series = new MetronInfoSeries { Name = "Saga" } });

            XDocument.Parse(xml).Root.Element("Series").Attribute("lang").Value.Should().Be("und");
        }

        [Test]
        public void should_read_undetermined_language_as_unknown()
        {
            var metronInfo = new MetronInfoXmlParser(TestLogger).Parse("<MetronInfo><Series lang=\"und\"><Name>Saga</Name><AlternativeNames><AlternativeName lang=\"und\">Saga</AlternativeName></AlternativeNames></Series></MetronInfo>");

            metronInfo.Series.Language.Should().BeNull();
            metronInfo.Series.AlternativeNames.Single().Language.Should().BeNull();
            Subject.FromMetronInfo(metronInfo).LanguageISO.Should().BeNull();
        }

        [Test]
        public void should_write_stories_and_alternative_names_of_tag()
        {
            var tag = new ComicTag
            {
                Series = "One Piece",
                Title = "Volume 1",
                CollectionTitle = "Romance Dawn",
                Stories = new List<string> { "Romance Dawn", "They Call Him Straw Hat Luffy" },
                AlternativeNames = new List<ComicTagName> { new("ワンピース", "ja") }
            };

            var metronInfo = Subject.ToMetronInfo(tag, new Series());

            metronInfo.Stories.Select(s => s.Title).Should().Equal("Romance Dawn", "They Call Him Straw Hat Luffy");
            metronInfo.CollectionTitle.Should().Be("Romance Dawn");
            metronInfo.Series.AlternativeNames.Should().ContainSingle(n => n.Name == "ワンピース" && n.Language == "ja");
        }

        [Test]
        public void should_read_stories_and_alternative_names()
        {
            var metronInfo = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "One Piece", AlternativeNames = new List<MetronInfoAlternativeName> { new() { Name = "ワンピース", Language = "ja" } } },
                Stories = new List<MetronInfoStory> { new() { Title = "Romance Dawn" } },
                CollectionTitle = "Romance Dawn"
            };

            var tag = Subject.FromMetronInfo(metronInfo);

            tag.Stories.Should().Equal("Romance Dawn");
            tag.CollectionTitle.Should().Be("Romance Dawn");
            tag.AlternativeNames.Should().BeEquivalentTo(new[] { new ComicTagName("ワンピース", "ja") });
        }
    }
}
