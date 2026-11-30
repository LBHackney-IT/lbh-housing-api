using FluentAssertions;
using HousingRegisterApi.V1.Boundary.Request;
using HousingRegisterApi.V1.Domain;
using HousingRegisterApi.V1.Gateways;
using HousingRegisterApi.V1.Infrastructure;
using HousingRegisterApi.V1.UseCase;
using Moq;
using NUnit.Framework;
using System;

namespace HousingRegisterApi.Tests.V1.UseCase
{
    public class AddApplicationNoteUseCaseTests
    {
        private Mock<IApplicationApiGateway> _mockGateway;
        private Mock<IActivityGateway> _mockActivityGateway;
        private AddApplicationNoteUseCase _classUnderTest;
        private Guid _id;

        [SetUp]
        public void SetUp()
        {
            _mockGateway = new Mock<IApplicationApiGateway>();
            _mockActivityGateway = new Mock<IActivityGateway>();

            _classUnderTest = new AddApplicationNoteUseCase(
                _mockGateway.Object,
                _mockActivityGateway.Object);

            _id = Guid.NewGuid();
            _mockGateway
                .Setup(x => x.GetApplicationById(_id))
                .Returns(new Application { Id = _id, Status = ApplicationStatus.Submitted });
        }

        [Test]
        public void AddsANoteToTheActivityHistory()
        {
            var response = _classUnderTest.Execute(_id, new AddApplicationNoteRequest { Note = "Called the applicant" });

            response.Should().NotBeNull();
            _mockActivityGateway.Verify(
                x => x.LogActivity(
                    It.Is<Application>(a => a.Id == _id),
                    It.Is<EntityActivity<ApplicationActivityType>>(e =>
                        e.ActivityType == ApplicationActivityType.NoteAddedByUser
                        && e.NewData.ContainsValue("Called the applicant"))),
                Times.Once);
        }

        [Test]
        public void ReturnsNullWhenTheApplicationDoesNotExist()
        {
            var missing = Guid.NewGuid();
            _mockGateway.Setup(x => x.GetApplicationById(missing)).Returns((Application) null);

            var response = _classUnderTest.Execute(missing, new AddApplicationNoteRequest { Note = "Hello" });

            response.Should().BeNull();
            _mockActivityGateway.Verify(
                x => x.LogActivity(It.IsAny<Application>(), It.IsAny<EntityActivity<ApplicationActivityType>>()),
                Times.Never);
        }
    }
}
