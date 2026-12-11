using System;
using System.Collections.Generic;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    public abstract class PartialChapterParsingTestBase : CoreTest<ParsingService>
    {
        private int _nextId;

        protected Series Series { get; private set; }
        protected SeriesWorks SeriesWorks { get; private set; }
        protected WorkCollection Chapters { get; private set; }

        [SetUp]
        public void SetupSeriesWorks()
        {
            Series = new Series { Id = 1, Title = "Series Title" };
            SeriesWorks = new SeriesWorks();
            _nextId = 0;
            Chapters = new WorkCollection { Id = NextId(), SeriesId = 1, Kind = WorkKind.Chapter, Language = "en", ForeignCollectionId = Guid.NewGuid() };
            SeriesWorks.Collections.Add(Chapters);
        }

        protected int NextId()
        {
            return ++_nextId;
        }

        protected Work GivenWork(decimal number, WorkCountType countType = WorkCountType.Main, WorkKind kind = WorkKind.Chapter)
        {
            var work = new Work { Id = NextId(), SeriesId = 1, Kind = kind, Number = number, CountType = countType };
            SeriesWorks.Works.Add(work);
            SeriesWorks.Members.Add(new WorkCollectionMember { CollectionId = Chapters.Id, WorkId = work.Id });

            return work;
        }

        protected Work GivenPartialChapter(Work chapter, decimal number)
        {
            var part = GivenWork(number, kind: WorkKind.PartialChapter);
            SeriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });

            return part;
        }

        protected List<Work> GetWorks(ParsedWorkInfo info)
        {
            return Subject.GetWorks(info, Series, SeriesWorks);
        }

        protected List<Work> GetWorks(string title)
        {
            return GetWorks(Parser.Parser.ParseTitle(title));
        }
    }
}
