using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Test.Common;
using Ocularr.Http.Frontend;

namespace Ocularr.Http.Test.Frontend
{
    [TestFixture]
    public class InitializeJsonControllerFixture : TestBase<InitializeJsonController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(s => s.UrlBase).Returns("/ocularr");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(s => s.Branch).Returns("main");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(s => s.InstanceName).Returns("Ocularr");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(s => s.Theme).Returns("auto");
        }

        [Test]
        public void should_point_api_root_at_v1()
        {
            Subject.Index().ResponseContent.Should().Contain("\"apiRoot\": \"/ocularr/api/v1\",");
        }
    }
}
