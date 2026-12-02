using FluentAssertions;
using HousingRegisterApi.V1.Controllers;
using HousingRegisterApi.V1.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HousingRegisterApi.Tests.V1.Infrastructure
{
    /// <summary>
    /// Lists who may call each route of the API. Changing who may call a route means changing this table,
    /// so the change is visible in review. A route that is not in the table, or has no rule, fails.
    /// </summary>
    public class RouteAccessTableTests
    {
        private const Callers Resident = Callers.Resident;
        private const Callers AnyStaff = Callers.AnyStaff;
        private const Callers StaffWrite = Callers.StaffWrite;

        // null means a public route, anyone may call it
        private static readonly Dictionary<string, Callers?> _expectedAccess = new Dictionary<string, Callers?>
        {
            // Sign in
            ["AuthApi.GenerateCode"] = null,
            ["AuthApi.VerifyCode"] = null,

            // Platform
            ["HealthCheck.HealthCheck"] = null,
            ["HealthCheck.ThrowError"] = null,
            ["Exception.HandlerException"] = null,

            // Lists, search and counts are for staff
            ["ApplicationsApi.ListApplications"] = AnyStaff,
            ["ApplicationsApi.ListApplicationsByStatus"] = AnyStaff,
            ["ApplicationsApi.ListApplicationsByAssignedTo"] = AnyStaff,
            ["ApplicationsApi.ListApplicationsByReference"] = AnyStaff,
            ["ApplicationsApi.SearchApplications"] = AnyStaff,
            ["ApplicationsApi.ApplicationBreakdownByStatus"] = AnyStaff,
            ["ApplicationsApi.ViewingApplication"] = AnyStaff,

            // One application: staff, or the resident it belongs to
            ["ApplicationsApi.ViewApplication"] = AnyStaff | Resident,
            ["ApplicationsApi.CalculateBedrooms"] = AnyStaff | Resident,
            ["ApplicationsApi.UpdateApplication"] = StaffWrite | Resident,
            ["ApplicationsApi.CompleteApplication"] = StaffWrite | Resident,

            // The resident asks for their own evidence request
            ["ApplicationsApi.CreateEvidenceRequest"] = Resident,

            // Staff write
            ["ApplicationsApi.CreateNewApplication"] = StaffWrite,
            ["ApplicationsApi.ImportApplication"] = StaffWrite,
            ["ApplicationsApi.ReCalculateBedrooms"] = StaffWrite,
            ["ApplicationsApi.AddApplicationNote"] = StaffWrite,
            ["ReportingApi.DownloadReport"] = StaffWrite,
            ["ReportingApi.ViewNovaletExportFiles"] = StaffWrite,
            ["ReportingApi.DownloadNovaletExport"] = StaffWrite,
            ["ReportingApi.GenerateNovaletExport"] = StaffWrite,
            ["ReportingApi.GenerateNovaletExportExtended"] = StaffWrite,
            ["ReportingApi.UploadNovaletExport"] = StaffWrite,
            ["ReportingApi.ApproveNovaletExport"] = StaffWrite,
        };

        private static async Task<List<ControllerActionDescriptor>> RoutesOfTheApi()
        {
            using var host = await new HostBuilder()
                .ConfigureWebHost(web => web
                    .UseTestServer()
                    .ConfigureServices(services => services
                        .AddControllers()
                        .AddApplicationPart(typeof(ApplicationsApiController).Assembly))
                    .Configure(app => { }))
                .StartAsync()
                .ConfigureAwait(false);

            return host.Services
                .GetRequiredService<IActionDescriptorCollectionProvider>()
                .ActionDescriptors.Items
                .OfType<ControllerActionDescriptor>()
                .Where(route => route.ControllerTypeInfo.Assembly == typeof(ApplicationsApiController).Assembly)
                .ToList();
        }

        private static string Name(ControllerActionDescriptor route) => $"{route.ControllerName}.{route.ActionName}";

        private static Callers? AccessOf(ControllerActionDescriptor route)
        {
            var isPublic = route.EndpointMetadata.OfType<PublicRouteAttribute>().Any();
            var rule = route.EndpointMetadata.OfType<AllowCallersAttribute>().SingleOrDefault();

            (isPublic && rule != null).Should().BeFalse($"{Name(route)} must not be both public and restricted");

            return isPublic ? (Callers?) null : rule?.Callers ?? Callers.None;
        }

        [Test]
        public async Task EveryRouteStatesWhoMayCallIt()
        {
            var routes = await RoutesOfTheApi().ConfigureAwait(false);

            var withoutARule = routes
                .Where(route => AccessOf(route) == Callers.None)
                .Select(Name)
                .ToList();

            withoutARule.Should().BeEmpty("a route without a rule is refused to everyone");
        }

        [Test]
        public async Task EachRouteIsOpenToTheCallersInTheTable()
        {
            var routes = await RoutesOfTheApi().ConfigureAwait(false);

            var actual = routes.ToDictionary(Name, AccessOf);

            actual.Should().Equal(_expectedAccess);
        }
    }
}
