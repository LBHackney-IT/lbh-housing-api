using FluentAssertions;
using HousingRegisterApi.V1.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace HousingRegisterApi.Tests.V1.Infrastructure
{
    /// <summary>
    /// A route that states who may call it, one for each case the rule has.
    /// </summary>
    [ApiController]
    [Route("stub")]
    public class StubRoutesController : ControllerBase
    {
        [HttpGet("undeclared")]
        public IActionResult Undeclared() => Ok();

        [PublicRoute]
        [HttpGet("public")]
        public IActionResult Public() => Ok();

        [AllowCallers(Callers.AnyStaff)]
        [HttpGet("staff-read")]
        public IActionResult AnyStaff() => Ok();

        [AllowCallers(Callers.StaffWrite)]
        [HttpGet("staff-write")]
        public IActionResult StaffWrite() => Ok();

        [AllowCallers(Callers.Resident)]
        [HttpGet("{id}/resident")]
        public IActionResult Resident(Guid id) => Ok();

        [AllowCallers(Callers.StaffWrite | Callers.Resident)]
        [HttpGet("{id}/staff-write-or-resident")]
        public IActionResult StaffWriteOrResident(Guid id) => Ok();

        [AllowCallers(Callers.Resident)]
        [HttpGet("resident-without-an-application")]
        public IActionResult ResidentWithoutAnApplication() => Ok();
    }

    /// <summary>
    /// Stands in for <see cref="CallerContext"/> so each test chooses who is calling.
    /// </summary>
    public class FakeCaller : ICallerContext
    {
        public bool IsStaffWrite { get; set; }
        public bool IsStaff { get; set; }
        public Guid? ResidentOf { get; set; }

        public bool IsResidentFor(Guid applicationId) => ResidentOf == applicationId;
    }

    public class RouteAccessFilterTests
    {
        private const string ThisApplication = "5f1c1b7e-2f0e-4a45-9d57-3a5c3d0f6a11";
        private const string AnotherApplication = "b3a7c4d2-8e1f-4d6a-8f21-0c9b7e5a4d33";

        private IHost _host;
        private HttpClient _client;
        private FakeCaller _caller;

        [OneTimeSetUp]
        public async Task StartHost()
        {
            _caller = new FakeCaller();

            _host = await new HostBuilder()
                .ConfigureWebHost(web => web
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services
                            .AddControllers()
                            .AddApplicationPart(typeof(StubRoutesController).Assembly);
                        services.AddRouteAccess();
                        // Registered after AddRouteAccess so this replaces the real CallerContext
                        services.AddSingleton<ICallerContext>(_caller);
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseEndpoints(endpoints => endpoints.MapControllers());
                    }))
                .StartAsync()
                .ConfigureAwait(false);

            _client = _host.GetTestClient();
        }

        [OneTimeTearDown]
        public async Task StopHost()
        {
            _client.Dispose();
            await _host.StopAsync().ConfigureAwait(false);
            _host.Dispose();
        }

        private void CallerIs(string caller)
        {
            _caller.IsStaff = false;
            _caller.IsStaffWrite = false;
            _caller.ResidentOf = null;

            switch (caller)
            {
                case "anonymous":
                    break;
                case "readOnlyStaff":
                    _caller.IsStaff = true;
                    break;
                case "writeStaff":
                    _caller.IsStaff = true;
                    _caller.IsStaffWrite = true;
                    break;
                case "residentOfThisApplication":
                    _caller.ResidentOf = Guid.Parse(ThisApplication);
                    break;
                case "residentOfAnotherApplication":
                    _caller.ResidentOf = Guid.Parse(AnotherApplication);
                    break;
                default:
                    throw new ArgumentException(caller);
            }
        }

        private async Task<HttpStatusCode> StatusOf(string route, string caller)
        {
            CallerIs(caller);
            using var response = await _client.GetAsync(new Uri(route, UriKind.Relative)).ConfigureAwait(false);
            return response.StatusCode;
        }

        // A route with no rule is closed to everyone, so a new route cannot be open by accident.
        [TestCase("anonymous", HttpStatusCode.Forbidden)]
        [TestCase("readOnlyStaff", HttpStatusCode.Forbidden)]
        [TestCase("writeStaff", HttpStatusCode.Forbidden)]
        [TestCase("residentOfThisApplication", HttpStatusCode.Forbidden)]
        public async Task ARouteWithNoRuleIsRefusedToEveryone(string caller, HttpStatusCode expected)
        {
            (await StatusOf("/stub/undeclared", caller).ConfigureAwait(false)).Should().Be(expected);
        }

        [TestCase("anonymous")]
        [TestCase("readOnlyStaff")]
        [TestCase("writeStaff")]
        [TestCase("residentOfThisApplication")]
        public async Task APublicRouteIsOpenToEveryone(string caller)
        {
            (await StatusOf("/stub/public", caller).ConfigureAwait(false)).Should().Be(HttpStatusCode.OK);
        }

        [TestCase("anonymous", HttpStatusCode.Forbidden)]
        [TestCase("readOnlyStaff", HttpStatusCode.OK)]
        [TestCase("writeStaff", HttpStatusCode.OK)]
        [TestCase("residentOfThisApplication", HttpStatusCode.Forbidden)]
        public async Task AnyStaffRouteIsOpenToStaffInAnyGroup(string caller, HttpStatusCode expected)
        {
            (await StatusOf("/stub/staff-read", caller).ConfigureAwait(false)).Should().Be(expected);
        }

        [TestCase("anonymous", HttpStatusCode.Forbidden)]
        [TestCase("readOnlyStaff", HttpStatusCode.Forbidden)]
        [TestCase("writeStaff", HttpStatusCode.OK)]
        [TestCase("residentOfThisApplication", HttpStatusCode.Forbidden)]
        public async Task StaffWriteRouteIsOpenToStaffWithWriteAccessOnly(string caller, HttpStatusCode expected)
        {
            (await StatusOf("/stub/staff-write", caller).ConfigureAwait(false)).Should().Be(expected);
        }

        [TestCase("anonymous", HttpStatusCode.Forbidden)]
        [TestCase("readOnlyStaff", HttpStatusCode.Forbidden)]
        [TestCase("writeStaff", HttpStatusCode.Forbidden)]
        [TestCase("residentOfThisApplication", HttpStatusCode.OK)]
        [TestCase("residentOfAnotherApplication", HttpStatusCode.Forbidden)]
        public async Task ResidentRouteIsOpenToTheResidentOfThatApplicationOnly(string caller, HttpStatusCode expected)
        {
            (await StatusOf($"/stub/{ThisApplication}/resident", caller).ConfigureAwait(false)).Should().Be(expected);
        }

        [TestCase("anonymous", HttpStatusCode.Forbidden)]
        [TestCase("readOnlyStaff", HttpStatusCode.Forbidden)]
        [TestCase("writeStaff", HttpStatusCode.OK)]
        [TestCase("residentOfThisApplication", HttpStatusCode.OK)]
        [TestCase("residentOfAnotherApplication", HttpStatusCode.Forbidden)]
        public async Task CombinedRulesAllowEitherKindOfCaller(string caller, HttpStatusCode expected)
        {
            (await StatusOf($"/stub/{ThisApplication}/staff-write-or-resident", caller).ConfigureAwait(false)).Should().Be(expected);
        }

        // A resident rule is about one application, so a route with no application cannot be reached by a resident.
        [Test]
        public async Task ResidentRuleOnARouteWithNoApplicationIsRefused()
        {
            (await StatusOf("/stub/resident-without-an-application", "residentOfThisApplication").ConfigureAwait(false))
                .Should().Be(HttpStatusCode.Forbidden);
        }

        [Test]
        public async Task RefusalExplainsItselfWithoutRevealingAnything()
        {
            CallerIs("anonymous");

            using var response = await _client.GetAsync(new Uri($"/stub/{ThisApplication}/resident", UriKind.Relative)).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            body.Should().Contain("not allowed");
            body.Should().NotContain(ThisApplication);
        }
    }
}
