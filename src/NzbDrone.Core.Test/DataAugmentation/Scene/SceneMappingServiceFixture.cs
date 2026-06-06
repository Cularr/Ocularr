using System.Collections.Generic;
using System.Linq;
using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DataAugmentation.Scene
{
    [TestFixture]
    public class SceneMappingServiceFixture : CoreTest<SceneMappingService>
    {
        private List<SceneMapping> _fakeMappings;

        private Mock<ISceneMappingProvider> _provider1;
        private Mock<ISceneMappingProvider> _provider2;

        [SetUp]
        public void Setup()
        {
            _fakeMappings = Builder<SceneMapping>.CreateListOfSize(5)
                                                 .All()
                                                 .With(v => v.FilterRegex = null)
                                                 .BuildListOfNew();

            _fakeMappings[0].SearchTerm = "One Piece";
            _fakeMappings[1].SearchTerm = "Naruto";
            _fakeMappings[2].SearchTerm = "Bleach";
            _fakeMappings[3].SearchTerm = "Attack on Titan";
            _fakeMappings[4].SearchTerm = "Chainsaw Man";

            _fakeMappings[0].ParseTerm = "onepiece";
            _fakeMappings[1].ParseTerm = "naruto";
            _fakeMappings[2].ParseTerm = "bleach";
            _fakeMappings[3].ParseTerm = "shingekinokyojin";
            _fakeMappings[4].ParseTerm = "chainsawman";

            _provider1 = new Mock<ISceneMappingProvider>();
            _provider1.Setup(s => s.GetSceneMappings()).Returns(_fakeMappings);

            _provider2 = new Mock<ISceneMappingProvider>();
            _provider2.Setup(s => s.GetSceneMappings()).Returns(_fakeMappings);

            Mocker.GetMock<ISceneMappingRepository>()
                  .Setup(c => c.GetAllByType(It.IsAny<string>()))
                  .Returns(new List<SceneMapping>());
        }

        private void GivenProviders(IEnumerable<Mock<ISceneMappingProvider>> providers)
        {
            Mocker.SetConstant<IEnumerable<ISceneMappingProvider>>(providers.Select(s => s.Object));
        }

        [Test]
        public void should_purge_existing_mapping_and_add_new_ones()
        {
            GivenProviders(new[] { _provider1 });

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(_fakeMappings);

            Subject.Execute(new UpdateSceneMappingCommand());

            AssertMappingUpdated();
        }

        [Test]
        public void should_not_delete_if_fetch_fails()
        {
            GivenProviders(new[] { _provider1 });

            _provider1.Setup(c => c.GetSceneMappings()).Throws(new WebException());

            Subject.Execute(new UpdateSceneMappingCommand());

            AssertNoUpdate();

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_delete_if_fetch_returns_empty_list()
        {
            GivenProviders(new[] { _provider1 });

            _provider1.Setup(c => c.GetSceneMappings()).Returns(new List<SceneMapping>());

            Subject.Execute(new UpdateSceneMappingCommand());

            AssertNoUpdate();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_get_mappings_for_all_providers()
        {
            GivenProviders(new[] { _provider1, _provider2 });

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(_fakeMappings);

            Subject.Execute(new UpdateSceneMappingCommand());

            _provider1.Verify(c => c.GetSceneMappings(), Times.Once());
            _provider2.Verify(c => c.GetSceneMappings(), Times.Once());
        }

        [Test]
        public void should_refresh_cache_if_cache_is_empty_when_looking_for_baka_id()
        {
            Subject.FindBakaId("One Piece", null, -1);

            Mocker.GetMock<ISceneMappingRepository>()
                .Verify(v => v.All(), Times.Once());
        }

        [Test]
        public void should_not_refresh_cache_if_cache_is_not_empty_when_looking_for_baka_id()
        {
            GivenProviders(new[] { _provider1 });

            Mocker.GetMock<ISceneMappingRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<SceneMapping>.CreateListOfSize(1).Build());

            Subject.Execute(new UpdateSceneMappingCommand());

            Mocker.GetMock<ISceneMappingRepository>()
                  .Verify(v => v.All(), Times.Once());

            Subject.FindBakaId("title", null, -1);

            Mocker.GetMock<ISceneMappingRepository>()
                  .Verify(v => v.All(), Times.Once());
        }

        [Test]
        public void should_not_add_mapping_with_blank_title()
        {
            GivenProviders(new[] { _provider1 });

            var fakeMappings = Builder<SceneMapping>.CreateListOfSize(2)
                .TheLast(1)
                .With(m => m.Title = null)
                .Build()
                .ToList();

            _provider1.Setup(s => s.GetSceneMappings()).Returns(fakeMappings);

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(_fakeMappings);

            Subject.Execute(new UpdateSceneMappingCommand());

            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.InsertMany(It.Is<IList<SceneMapping>>(m => !m.Any(s => s.Title.IsNullOrWhiteSpace()))), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_add_mapping_with_blank_search_title()
        {
            GivenProviders(new[] { _provider1 });

            var fakeMappings = Builder<SceneMapping>.CreateListOfSize(2)
                .TheLast(1)
                .With(m => m.SearchTerm = null)
                .Build()
                .ToList();

            _provider1.Setup(s => s.GetSceneMappings()).Returns(fakeMappings);

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(_fakeMappings);

            Subject.Execute(new UpdateSceneMappingCommand());

            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.InsertMany(It.Is<IList<SceneMapping>>(m => !m.Any(s => s.SearchTerm.IsNullOrWhiteSpace()))), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("One Piece: East Blue", "One Piece: East Blue", 1)]
        [TestCase("One Piece: Alabasta", "One Piece: Alabasta", 2)]
        [TestCase("One Piece: Water 7", "One Piece: Water 7", 3)]
        [TestCase("One Piece: Dressrosa", "One Piece: Dressrosa", 4)]
        public void should_return_single_match(string parseTitle, string title, int expectedVolumeNumber)
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "One Piece: East Blue", ParseTerm = "onepieceeastblue", SearchTerm = "One Piece: East Blue", BakaId = 100, SceneVolumeNumber = 1 },
                new SceneMapping { Title = "One Piece: Alabasta", ParseTerm = "onepiecealabasta", SearchTerm = "One Piece: Alabasta", BakaId = 100, SceneVolumeNumber = 2 },
                new SceneMapping { Title = "One Piece: Water 7", ParseTerm = "onepiecewater7", SearchTerm = "One Piece: Water 7", BakaId = 100, SceneVolumeNumber = 3 },
                new SceneMapping { Title = "One Piece: Dressrosa", ParseTerm = "onepiecedressrosa", SearchTerm = "One Piece: Dressrosa", BakaId = 100, SceneVolumeNumber = 4 },
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var bakaId = Subject.FindBakaId(parseTitle, null, -1);
            var volumeNumber = Subject.GetSceneVolumeNumber(parseTitle, null);

            bakaId.Should().Be(100);
            volumeNumber.Should().Be(expectedVolumeNumber);
        }

        [Test]
        public void should_return_alternate_title_for_global_volume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Chainsaw Man 1", ParseTerm = "chainsawman1", SearchTerm = "Chainsaw Man 1", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = null, TitleType = TitleType.Scene },
                new SceneMapping { Title = "Chainsaw Man 2", ParseTerm = "chainsawman2", SearchTerm = "Chainsaw Man 2", BakaId = 100, VolumeNumber = -1, SceneVolumeNumber = null, TitleType = TitleType.Scene },
                new SceneMapping { Title = "Chainsaw Man 3", ParseTerm = "chainsawman3", SearchTerm = "Chainsaw Man 3", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = -1, TitleType = TitleType.Scene },
                new SceneMapping { Title = "Chainsaw Man 4", ParseTerm = "chainsawman4", SearchTerm = "Chainsaw Man 4", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = -1, TitleType = TitleType.Scene },
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int> { 10 }, new List<int> { 10 });
            names.Should().HaveCount(4);
        }

        [Test]
        public void should_return_series_wide_alternate_titles_except_native()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Shingeki no Kyojin", ParseTerm = "shingekinokyojin", SearchTerm = "Shingeki no Kyojin", BakaId = 100, TitleType = TitleType.Romanized },
                new SceneMapping { Title = "Attack on Titan", ParseTerm = "attackontitan", SearchTerm = "Attack on Titan", BakaId = 100, TitleType = TitleType.Alternative },
                new SceneMapping { Title = "Kyojin", ParseTerm = "kyojin", SearchTerm = "Kyojin", BakaId = 100, TitleType = TitleType.Native }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int>(), new List<int>());
            names.Should().BeEquivalentTo("Shingeki no Kyojin", "Attack on Titan");
        }

        [Test]
        public void should_return_alternate_title_for_volume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Chainsaw Man", ParseTerm = "chainsawman", SearchTerm = "Chainsaw Man", BakaId = 100, VolumeNumber = 1, SceneVolumeNumber = null }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int> { 1 }, new List<int> { 10 });
            names.Should().HaveCount(1);
        }

        [Test]
        public void should_not_return_alternate_title_for_volume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Chainsaw Man", ParseTerm = "chainsawman", SearchTerm = "Chainsaw Man", BakaId = 100, VolumeNumber = 1, SceneVolumeNumber = null }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int> { 2 }, new List<int> { 10 });
            names.Should().BeEmpty();
        }

        [Test]
        public void should_return_alternate_title_for_scenevolume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Chainsaw Man", ParseTerm = "chainsawman", SearchTerm = "Chainsaw Man", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = 1 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int> { 10 }, new List<int> { 1 });
            names.Should().HaveCount(1);
        }

        [Test]
        public void should_not_return_alternate_title_for_scenevolume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Chainsaw Man", ParseTerm = "chainsawman", SearchTerm = "Chainsaw Man", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = 1 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            var names = Subject.GetSceneNames(100, new List<int> { 10 }, new List<int> { 2 });
            names.Should().BeEmpty();
        }

        [Test]
        public void should_return_alternate_title_for_fairy_tail()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Jujutsu Kaisen Arc 2", ParseTerm = "jujutsukaisens2", SearchTerm = "Jujutsu Kaisen Arc 2", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = 2 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            Subject.GetSceneNames(100, new List<int> { 4 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 5 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 6 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 7 }, new List<int> { 20 }).Should().BeEmpty();

            Subject.GetSceneNames(100, new List<int> { 20 }, new List<int> { 1 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 20 }, new List<int> { 2 }).Should().NotBeEmpty();
            Subject.GetSceneNames(100, new List<int> { 20 }, new List<int> { 3 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 20 }, new List<int> { 4 }).Should().BeEmpty();
        }

        [Test]
        public void should_return_alternate_title_for_fudanshi()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Spy x Family", ParseTerm = "spyxfamily", SearchTerm = "Spy x Family", BakaId = 100, VolumeNumber = null, SceneVolumeNumber = 1 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            Subject.GetSceneNames(100, new List<int> { 1 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 2 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 3 }, new List<int> { 20 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 4 }, new List<int> { 20 }).Should().BeEmpty();

            Subject.GetSceneNames(100, new List<int> { 1 }, new List<int> { 1 }).Should().NotBeEmpty();
            Subject.GetSceneNames(100, new List<int> { 2 }, new List<int> { 2 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 3 }, new List<int> { 3 }).Should().BeEmpty();
            Subject.GetSceneNames(100, new List<int> { 4 }, new List<int> { 4 }).Should().BeEmpty();
        }

        [Test]
        public void should_filter_by_regex()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 100 },
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 101, FilterRegex = "-MangaPlus$" }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);
            Subject.FindBakaId("Demon Slayer", "Demon.Slayer.Ch.001-ScanGroup-MangaPlus", -1).Should().Be(101);
            Subject.FindBakaId("Demon Slayer", "Demon.Slayer.Ch.001-ScanGroup-DMO", -1).Should().Be(100);
        }

        [Test]
        public void should_throw_if_multiple_mappings()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 100 },
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 101 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            Assert.Throws<InvalidSceneMappingException>(() => Subject.FindBakaId("Demon Slayer", "Demon.Slayer.Ch.001-ScanGroup-MangaPlus", -1));
        }

        [Test]
        public void should_not_throw_if_multiple_mappings_with_same_bakaid()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 100 },
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", BakaId = 100 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            Subject.FindBakaId("Demon Slayer", "Demon.Slayer.Ch.001-ScanGroup-MangaPlus", -1).Should().Be(100);
        }

        [Test]
        public void should_pick_best_volume()
        {
            var mappings = new List<SceneMapping>
            {
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", SceneVolumeNumber = 2, VolumeNumber = 3, BakaId = 100 },
                new SceneMapping { Title = "Demon Slayer", ParseTerm = "demonslayer", SearchTerm = "Demon Slayer", SceneVolumeNumber = 3, VolumeNumber = 3, BakaId = 101 }
            };

            Mocker.GetMock<ISceneMappingRepository>().Setup(c => c.All()).Returns(mappings);

            Subject.FindBakaId("Demon Slayer", "Demon.Slayer.Ch.001-ScanGroup-MangaPlus", 4).Should().Be(101);
        }

        private void AssertNoUpdate()
        {
            _provider1.Verify(c => c.GetSceneMappings(), Times.Once());
            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.InsertMany(It.IsAny<IList<SceneMapping>>()), Times.Never());
            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.UpdateMany(It.IsAny<IList<SceneMapping>>()), Times.Never());
            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.DeleteMany(It.IsAny<List<SceneMapping>>()), Times.Never());
        }

        private void AssertMappingUpdated()
        {
            _provider1.Verify(c => c.GetSceneMappings(), Times.Once());
            Mocker.GetMock<ISceneMappingRepository>().Verify(c => c.InsertMany(It.IsAny<IList<SceneMapping>>()), Times.Once());

            foreach (var sceneMapping in _fakeMappings)
            {
                Subject.GetSceneNames(sceneMapping.BakaId, _fakeMappings.Select(m => m.VolumeNumber.Value).Distinct().ToList(), new List<int>()).Should().Contain(sceneMapping.SearchTerm);
                Subject.FindBakaId(sceneMapping.ParseTerm, null, sceneMapping.SceneVolumeNumber ?? -1).Should().Be(sceneMapping.BakaId);
            }
        }

        [Test]
        public void should_replace_alternate_titles_of_series()
        {
            var existing = new List<SceneMapping>
            {
                new SceneMapping { Id = 1, BakaId = 10, Title = "Old", ProviderName = "Gutter" },
                new SceneMapping { Id = 2, BakaId = 20, Title = "Other", ProviderName = "Gutter" }
            };

            Mocker.GetMock<ISceneMappingRepository>()
                  .Setup(s => s.GetAllByType("Gutter"))
                  .Returns(existing);

            var titles = new List<SceneMapping>
            {
                new SceneMapping { Title = "Shingeki no Kyojin", TitleType = TitleType.Romanized },
                new SceneMapping { Title = "" }
            };

            Subject.UpdateMappings(10, titles);

            Mocker.GetMock<ISceneMappingRepository>()
                  .Verify(v => v.DeleteMany(It.Is<List<SceneMapping>>(l => l.Single().Id == 1)), Times.Once());

            Mocker.GetMock<ISceneMappingRepository>()
                  .Verify(v => v.InsertMany(It.Is<IList<SceneMapping>>(l => IsStoredTitle(l))), Times.Once());
        }

        private static bool IsStoredTitle(IList<SceneMapping> mappings)
        {
            return mappings.Count == 1 &&
                   mappings[0].BakaId == 10 &&
                   mappings[0].ParseTerm == "shingekinokyojin" &&
                   mappings[0].SearchTerm == "Shingeki no Kyojin" &&
                   mappings[0].ProviderName == "Gutter";
        }
    }
}
