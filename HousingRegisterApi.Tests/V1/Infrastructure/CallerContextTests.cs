using FluentAssertions;
using Hackney.Core.Http;
using Hackney.Core.JWT;
using HousingRegisterApi.V1;
using HousingRegisterApi.V1.Infrastructure;
using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Security.Claims;

namespace HousingRegisterApi.Tests.V1.Infrastructure
{
    public class CallerContextTests
    {
        private const string ResidentToken = "resident-token";

        private Mock<ITokenFactory> _mockTokenFactory;
        private Mock<ITokenGenerator> _mockTokenGenerator;
        private DefaultHttpContext _httpContext;
        private CallerContext _classUnderTest;

        [SetUp]
        public void SetUp()
        {
            _mockTokenFactory = new Mock<ITokenFactory>();
            _mockTokenGenerator = new Mock<ITokenGenerator>();
            _httpContext = new DefaultHttpContext();

            var mockContextAccessor = new Mock<IHttpContextAccessor>();
            mockContextAccessor.Setup(x => x.HttpContext).Returns(_httpContext);
            var mockContextWrapper = new Mock<IHttpContextWrapper>();
            mockContextWrapper
                .Setup(x => x.GetContextRequestHeaders(_httpContext))
                .Returns(_httpContext.Request.Headers);

            _classUnderTest = new CallerContext(
                mockContextAccessor.Object,
                mockContextWrapper.Object,
                _mockTokenFactory.Object,
                _mockTokenGenerator.Object,
                new ApiOptions
                {
                    AuthorisedAdminGroup = "admin-group",
                    AuthorisedManagerGroup = "manager-group",
                    AuthorisedOfficerGroup = "officer-group",
                    AuthorisedReadOnlyGroup = "read-only-group",
                });
        }

        private void StaffTokenWithGroups(params string[] groups)
        {
            _mockTokenFactory
                .Setup(x => x.Create(It.IsAny<IHeaderDictionary>(), It.IsAny<string>()))
                .Returns(new Token { Groups = groups });
        }

        // Residents reach the API with no Authorization header, so there is no staff token to read.
        private void NoStaffToken()
        {
            _mockTokenFactory
                .Setup(x => x.Create(It.IsAny<IHeaderDictionary>(), It.IsAny<string>()))
                .Returns((Token) null);
        }

        // Sends the resident token header, and makes the validator return the claims for applicationId
        private void ResidentTokenFor(Guid applicationId, bool isValid = true)
        {
            _httpContext.Request.Headers[ResidentAuthValidator.ResidentTokenHeader] = ResidentToken;
            IEnumerable<Claim> claims = new[] { new Claim("application_id", applicationId.ToString()) };
            _mockTokenGenerator
                .Setup(x => x.ValidateToken(ResidentToken, out claims))
                .Returns(isValid);
        }

        [TestCase("admin-group")]
        [TestCase("manager-group")]
        [TestCase("officer-group")]
        [TestCase("OFFICER-GROUP")]
        public void StaffInAWriteGroupAreStaffWriteAndStaff(string group)
        {
            StaffTokenWithGroups(group);

            _classUnderTest.IsStaffWrite.Should().BeTrue();
            _classUnderTest.IsStaff.Should().BeTrue();
        }

        [Test]
        public void ReadOnlyStaffAreStaffButNotStaffWrite()
        {
            StaffTokenWithGroups("read-only-group");

            _classUnderTest.IsStaffWrite.Should().BeFalse();
            _classUnderTest.IsStaff.Should().BeTrue();
        }

        [Test]
        public void StaffInAnotherGroupAreNotStaff()
        {
            StaffTokenWithGroups("some-other-group");

            _classUnderTest.IsStaffWrite.Should().BeFalse();
            _classUnderTest.IsStaff.Should().BeFalse();
        }

        [Test]
        public void ATokenWithNoGroupsIsNotStaff()
        {
            _mockTokenFactory
                .Setup(x => x.Create(It.IsAny<IHeaderDictionary>(), It.IsAny<string>()))
                .Returns(new Token { Groups = null });

            _classUnderTest.IsStaffWrite.Should().BeFalse();
            _classUnderTest.IsStaff.Should().BeFalse();
        }

        [Test]
        public void NoStaffTokenIsNotStaff()
        {
            NoStaffToken();

            _classUnderTest.IsStaffWrite.Should().BeFalse();
            _classUnderTest.IsStaff.Should().BeFalse();
        }

        [Test]
        public void AnUnparseableStaffTokenIsNotStaff()
        {
            _mockTokenFactory
                .Setup(x => x.Create(It.IsAny<IHeaderDictionary>(), It.IsAny<string>()))
                .Throws(new ArgumentException("bad token"));

            _classUnderTest.IsStaffWrite.Should().BeFalse();
            _classUnderTest.IsStaff.Should().BeFalse();
        }

        [Test]
        public void ResidentTokenForTheApplicationIsTheResident()
        {
            var id = Guid.NewGuid();
            NoStaffToken();
            ResidentTokenFor(id);

            _classUnderTest.IsResidentFor(id).Should().BeTrue();
        }

        [Test]
        public void ResidentTokenForAnotherApplicationIsNotTheResident()
        {
            NoStaffToken();
            ResidentTokenFor(Guid.NewGuid());

            _classUnderTest.IsResidentFor(Guid.NewGuid()).Should().BeFalse();
        }

        [Test]
        public void ResidentTokenThatFailsValidationIsNotTheResident()
        {
            var id = Guid.NewGuid();
            NoStaffToken();
            ResidentTokenFor(id, isValid: false);

            _classUnderTest.IsResidentFor(id).Should().BeFalse();
        }

        [Test]
        public void MultipleResidentTokenHeadersAreNotTheResident()
        {
            var id = Guid.NewGuid();
            NoStaffToken();
            ResidentTokenFor(id);
            _httpContext.Request.Headers[ResidentAuthValidator.ResidentTokenHeader] =
                new Microsoft.Extensions.Primitives.StringValues(new[] { ResidentToken, "another-token" });

            _classUnderTest.IsResidentFor(id).Should().BeFalse();
        }

        [Test]
        public void NoResidentTokenIsNotTheResident()
        {
            NoStaffToken();

            _classUnderTest.IsResidentFor(Guid.NewGuid()).Should().BeFalse();
        }

        [Test]
        public void StaffAreNotTheResidentOfAnApplication()
        {
            StaffTokenWithGroups("officer-group");

            _classUnderTest.IsResidentFor(Guid.NewGuid()).Should().BeFalse();
        }
    }
}
