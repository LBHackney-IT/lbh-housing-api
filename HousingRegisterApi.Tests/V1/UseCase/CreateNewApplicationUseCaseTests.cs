using AutoFixture;
using FluentAssertions;
using HousingRegisterApi.V1;
using HousingRegisterApi.V1.Boundary.Request;
using HousingRegisterApi.V1.Boundary.Response;
using HousingRegisterApi.V1.Boundary.Response.Exceptions;
using HousingRegisterApi.V1.Domain;
using HousingRegisterApi.V1.Factories;
using HousingRegisterApi.V1.Gateways;
using HousingRegisterApi.V1.UseCase;
using Moq;
using NUnit.Framework;
using System;

namespace HousingRegisterApi.Tests.V1.UseCase
{
    public class CreateNewApplicationUseCaseTests
    {
        private Mock<IApplicationApiGateway> _mockGateway;
        private Mock<IActivityGateway> _mockActivityGateway;
        private CreateNewApplicationUseCase _classUnderTest;
        private Fixture _fixture;

        [SetUp]
        public void SetUp()
        {
            _mockGateway = new Mock<IApplicationApiGateway>();
            _mockActivityGateway = new Mock<IActivityGateway>();
            _classUnderTest = new CreateNewApplicationUseCase(
                _mockGateway.Object,
                _mockActivityGateway.Object);
            _fixture = new Fixture();
        }

        [Test]
        public void CreateNewApplicationCallsGateway()
        {
            var application = _fixture.Create<Application>();
            _mockGateway
                .Setup(x => x.CreateNewApplication(It.IsAny<CreateApplicationRequest>()))
                .Returns(application);

            var response = _classUnderTest.Execute(new CreateApplicationRequest());

            _mockGateway.Verify(x => x.CreateNewApplication(It.IsAny<CreateApplicationRequest>()));
            _mockGateway.Verify(x => x.GetApplicationsByEmail(It.IsAny<string>()), Times.Never);
            response.Should().BeEquivalentTo(application.ToResponse());
        }

        [Test]
        public void CreateNewApplicationLowercasesEmailAndCreatesWhenNoExistingApplication()
        {
            var application = _fixture.Create<Application>();
            _mockGateway
                .Setup(x => x.GetApplicationsByEmail("resident@hackney.gov.uk"))
                .Returns(Array.Empty<Application>());
            _mockGateway
                .Setup(x => x.CreateNewApplication(It.IsAny<CreateApplicationRequest>()))
                .Returns(application);

            var request = new CreateApplicationRequest
            {
                MainApplicant = new Applicant
                {
                    ContactInformation = new ContactInformation
                    {
                        EmailAddress = "  Resident@Hackney.gov.uk "
                    }
                }
            };

            var response = _classUnderTest.Execute(request);

            request.MainApplicant.ContactInformation.EmailAddress.Should().Be("resident@hackney.gov.uk");
            _mockGateway.Verify(x => x.GetApplicationsByEmail("resident@hackney.gov.uk"), Times.Once);
            _mockGateway.Verify(x => x.CreateNewApplication(request), Times.Once);
            response.Should().BeEquivalentTo(application.ToResponse());
        }

        [Test]
        public void CreateNewApplicationThrowsWhenEmailAlreadyExists()
        {
            var existing = _fixture.Create<Application>();
            _mockGateway
                .Setup(x => x.GetApplicationsByEmail("resident@hackney.gov.uk"))
                .Returns(new[] { existing });

            var request = new CreateApplicationRequest
            {
                MainApplicant = new Applicant
                {
                    ContactInformation = new ContactInformation
                    {
                        EmailAddress = "Resident@Hackney.gov.uk"
                    }
                }
            };

            Action act = () => _classUnderTest.Execute(request);

            act.Should().Throw<DuplicateApplicationEmailException>()
                .Which.ApplicationIds.Should().Contain(existing.Id);
            _mockGateway.Verify(
                x => x.CreateNewApplication(It.IsAny<CreateApplicationRequest>()),
                Times.Never);
        }

        [Test]
        public void CreateNewApplicationExceptionIsThrown()
        {

            var exception = new ApplicationException("Test exception");
            _mockGateway
                .Setup(x => x.CreateNewApplication(It.IsAny<CreateApplicationRequest>()))
                .Throws(exception);

            Func<ApplicationResponse> func = () => _classUnderTest.Execute(new CreateApplicationRequest());

            func.Should().Throw<ApplicationException>().WithMessage(exception.Message);
        }
    }
}
