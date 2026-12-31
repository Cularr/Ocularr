using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Options;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.Configuration;
using NzbDrone.Test.Common;
using Ocularr.Http.Authentication;

namespace Ocularr.Http.Test.Authentication
{
    [TestFixture]
    public class AuthenticationServiceFixture : TestBase<AuthenticationService>
    {
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());

            Mocker.GetMock<IConfigFileProvider>()
                .SetupGet(c => c.AuthenticationMethod)
                .Returns(AuthenticationType.Forms);

            Mocker.GetMock<IUserService>()
                .Setup(c => c.FindUser())
                .Returns(new User { Username = "ocularr" });

            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions());

            _request = new DefaultHttpContext().Request;
            _request.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        }

        [Test]
        public void should_issue_a_token_of_the_expected_length()
        {
            Subject.RequestPasswordReset(_request).Length.Should().Be(20);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_reset_password_with_a_valid_token()
        {
            var token = Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, token, "ocularr", "newpassword").Should().BeTrue();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert("ocularr", "newpassword"), Times.Once());

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_use_the_supplied_username_when_provided()
        {
            var token = Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, token, "renamed", "newpassword").Should().BeTrue();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert("renamed", "newpassword"), Times.Once());

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_reject_an_incorrect_token()
        {
            Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, "NotTheToken", "ocularr", "newpassword").Should().BeFalse();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_reject_a_reused_token()
        {
            var token = Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, token, "ocularr", "newpassword").Should().BeTrue();
            Subject.ResetPassword(_request, token, "ocularr", "anotherpassword").Should().BeFalse();

            ExceptionVerification.ExpectedWarns(3);
        }

        [Test]
        public void should_reject_when_no_token_was_requested()
        {
            Subject.ResetPassword(_request, "AnyTokenAtAll", "ocularr", "newpassword").Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_reject_a_blank_username()
        {
            var token = Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, token, string.Empty, "newpassword").Should().BeFalse();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_not_issue_a_token_when_authentication_is_not_forms()
        {
            Mocker.GetMock<IConfigFileProvider>()
                .SetupGet(c => c.AuthenticationMethod)
                .Returns(AuthenticationType.None);

            Subject.RequestPasswordReset(_request).Should().BeNull();
        }

        [Test]
        public void should_not_issue_a_second_token_while_one_is_active()
        {
            Subject.RequestPasswordReset(_request).Should().NotBeNull();

            _request.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.11");

            Subject.RequestPasswordReset(_request).Should().BeNull();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_reset_password_when_no_user_exists()
        {
            Mocker.GetMock<IUserService>()
                .Setup(c => c.FindUser())
                .Returns((User)null);

            var token = Subject.RequestPasswordReset(_request);

            Subject.ResetPassword(_request, token, "ocularr", "newpassword").Should().BeTrue();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert("ocularr", "newpassword"), Times.Once());

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_throttle_repeated_requests_from_the_same_address()
        {
            var first = Subject.RequestPasswordReset(_request);
            var second = Subject.RequestPasswordReset(_request);

            first.Should().NotBeNull();
            second.Should().BeNull();

            Subject.ResetPassword(_request, first, "ocularr", "newpassword").Should().BeTrue();

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_accept_a_configured_reset_token_in_place_of_a_generated_token()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            Subject.ResetPassword(_request, "abcdefghijklmnopqrst", "ocularr", "newpassword").Should().BeTrue();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert("ocularr", "newpassword"), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_accept_the_configured_reset_token_without_a_token_ever_being_requested()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            Subject.ResetPassword(_request, "abcdefghijklmnopqrst", "ocularr", "newpassword").Should().BeTrue();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_allow_the_configured_reset_token_to_be_reused()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            Subject.ResetPassword(_request, "abcdefghijklmnopqrst", "ocularr", "newpassword").Should().BeTrue();
            Subject.ResetPassword(_request, "abcdefghijklmnopqrst", "ocularr", "anotherpassword").Should().BeFalse();

            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_ignore_a_configured_reset_token_that_is_too_short()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "tooshort" });

            Subject.ResetPassword(_request, "tooshort", "ocularr", "newpassword").Should().BeFalse();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_reject_a_wrong_value_when_a_reset_token_is_configured()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            Subject.ResetPassword(_request, "NotTheToken", "ocularr", "newpassword").Should().BeFalse();

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_consume_a_reset_token_once_under_concurrent_resets()
        {
            var token = Subject.RequestPasswordReset(_request);
            var successes = 0;

            Parallel.For(0, 16, _ =>
            {
                if (Subject.ResetPassword(_request, token, "ocularr", "newpassword"))
                {
                    Interlocked.Increment(ref successes);
                }
            });

            successes.Should().Be(1);

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert("ocularr", "newpassword"), Times.Once());

            ExceptionVerification.ExpectedWarns(17);
        }

        [Test]
        public void should_count_every_concurrent_failed_attempt()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            var subject = Subject;

            for (var i = 1; i <= 20; i++)
            {
                var request = new DefaultHttpContext().Request;
                request.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse($"192.0.2.{100 + i}");

                Parallel.For(0, 5, _ => subject.ResetPassword(request, "NotTheToken", "ocularr", "newpassword"));

                subject.ResetPassword(request, "abcdefghijklmnopqrst", "ocularr", "newpassword").Should().BeFalse();
            }

            Mocker.GetMock<IUserService>()
                .Verify(c => c.Upsert(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(120);
        }

        [Test]
        public void should_consume_the_configured_reset_token_once_under_concurrent_resets()
        {
            Mocker.GetMock<IOptions<AuthOptions>>()
                .Setup(c => c.Value)
                .Returns(new AuthOptions { ResetToken = "abcdefghijklmnopqrst" });

            var subject = Subject;
            var successes = 0;

            Parallel.For(0, 16, i =>
            {
                var request = new DefaultHttpContext().Request;
                request.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse($"198.51.100.{i + 1}");

                if (subject.ResetPassword(request, "abcdefghijklmnopqrst", "ocularr", "newpassword"))
                {
                    Interlocked.Increment(ref successes);
                }
            });

            successes.Should().Be(1);

            ExceptionVerification.ExpectedWarns(16);
        }
    }
}
