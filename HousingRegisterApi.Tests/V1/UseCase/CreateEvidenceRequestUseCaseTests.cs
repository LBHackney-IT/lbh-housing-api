using FluentAssertions;
using HousingRegisterApi.V1.Boundary.Request;
using HousingRegisterApi.V1.Boundary.Response;
using HousingRegisterApi.V1.Boundary.Response.Exceptions;
using HousingRegisterApi.V1.Domain;
using HousingRegisterApi.V1.Gateways;
using HousingRegisterApi.V1.UseCase;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HousingRegisterApi.Tests.V1.UseCase
{
    public class CreateEvidenceRequestUseCaseTests
    {
        private Mock<IApplicationApiGateway> _mockGateway;
        private Mock<IEvidenceApiGateway> _mockEvidenceGateway;
        private CreateEvidenceRequestUseCase _classUnderTest;
        private Guid _id;

        [SetUp]
        public void SetUp()
        {
            _mockGateway = new Mock<IApplicationApiGateway>();
            _mockEvidenceGateway = new Mock<IEvidenceApiGateway>();

            _classUnderTest = new CreateEvidenceRequestUseCase(
                _mockGateway.Object,
                _mockEvidenceGateway.Object);

            _id = Guid.NewGuid();
            _mockEvidenceGateway
                .Setup(x => x.CreateEvidenceRequest(It.IsAny<CreateEvidenceRequest>()))
                .ReturnsAsync(new EvidenceRequestResponse { Id = Guid.NewGuid() });
        }

        private void SetupApplication(string status)
        {
            _mockGateway.Setup(x => x.GetApplicationById(_id)).Returns(new Application
            {
                Id = _id,
                Status = status,
                MainApplicant = new Applicant
                {
                    Person = new Person { FirstName = "Ada", Surname = "Lovelace" },
                    ContactInformation = new ContactInformation { EmailAddress = "ada@example.test" },
                },
            });
        }

        // Sends the resident token header, and makes the token validator return the claims for applicationId
        private static CreateEvidenceRequestBase Request() =>
            new CreateEvidenceRequestBase { DocumentTypes = new List<string> { "proof-of-id" } };

        [TestCase(ApplicationStatus.New)]
        [TestCase(ApplicationStatus.ManualDraft)]
        [TestCase(ApplicationStatus.Cancelled)]
        [TestCase(ApplicationStatus.Disqualified)]
        [TestCase(ApplicationStatus.Active)]
        public async Task ThrowsAndSendsNothingWhenTheApplicationHasNotBeenSubmitted(string status)
        {
            SetupApplication(status);

            Func<Task> act = () => _classUnderTest.ExecuteAsync(_id, Request());

            await act.Should().ThrowAsync<EvidenceRequestNotAllowedException>().ConfigureAwait(false);
            _mockEvidenceGateway.Verify(x => x.CreateEvidenceRequest(It.IsAny<CreateEvidenceRequest>()), Times.Never);
        }

        [Test]
        public async Task RequestsEvidenceForTheResidentOfASubmittedApplication()
        {
            SetupApplication(ApplicationStatus.Submitted);

            var response = await _classUnderTest.ExecuteAsync(_id, Request()).ConfigureAwait(false);

            response.Should().HaveCount(1);
            _mockEvidenceGateway.Verify(x => x.CreateEvidenceRequest(It.Is<CreateEvidenceRequest>(r =>
                r.DocumentTypes.Contains("proof-of-id") &&
                r.Resident.Email == "ada@example.test" &&
                r.Resident.Name == "Ada Lovelace")), Times.Once);
        }

        [Test]
        public async Task ReturnsNullWhenTheApplicationDoesNotExist()
        {
            _mockGateway.Setup(x => x.GetApplicationById(_id)).Returns((Application) null);

            var response = await _classUnderTest.ExecuteAsync(_id, Request()).ConfigureAwait(false);

            response.Should().BeNull();
            _mockEvidenceGateway.Verify(x => x.CreateEvidenceRequest(It.IsAny<CreateEvidenceRequest>()), Times.Never);
        }

    }
}
