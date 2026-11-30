using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Globalization;
using System.Linq;

namespace HousingRegisterApi.V1.Infrastructure
{
    /// <summary>
    /// The one place a route's access is enforced. It runs before every action and applies the route's
    /// <see cref="AllowCallersAttribute"/> or <see cref="PublicRouteAttribute"/>. A route with neither is refused.
    /// </summary>
    public class RouteAccessFilter : IAuthorizationFilter
    {
        private readonly ICallerContext _caller;
        private readonly ILogger<RouteAccessFilter> _logger;

        public RouteAccessFilter(ICallerContext caller, ILogger<RouteAccessFilter> logger)
        {
            _caller = caller;
            _logger = logger;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var metadata = context.ActionDescriptor.EndpointMetadata;

            if (metadata.OfType<PublicRouteAttribute>().Any())
            {
                return;
            }

            var rule = metadata.OfType<AllowCallersAttribute>().LastOrDefault();
            if (rule == null)
            {
                _logger.LogError("Refused {Route}: it declares no access rule", context.ActionDescriptor.DisplayName);
                context.Result = Refused();
                return;
            }

            if (!IsAllowed(rule.Callers, context))
            {
                _logger.LogWarning("Refused {Route}: the caller is not one of {Callers}", context.ActionDescriptor.DisplayName, rule.Callers);
                context.Result = Refused();
            }
        }

        private bool IsAllowed(Callers allowed, AuthorizationFilterContext context)
        {
            if (allowed.HasFlag(Callers.StaffWrite) && _caller.IsStaffWrite)
            {
                return true;
            }

            if (allowed.HasFlag(Callers.AnyStaff) && _caller.IsStaff)
            {
                return true;
            }

            return allowed.HasFlag(Callers.Resident)
                && TryGetApplicationId(context, out var applicationId)
                && _caller.IsResidentFor(applicationId);
        }

        // A resident's rule is about one application, so it needs the {id} in the route.
        private static bool TryGetApplicationId(AuthorizationFilterContext context, out Guid applicationId)
        {
            applicationId = Guid.Empty;

            return context.RouteData.Values.TryGetValue("id", out var value)
                && Guid.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out applicationId);
        }

        private static ObjectResult Refused()
        {
            return new ObjectResult(new { message = "This caller is not allowed to use this route." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }

    public static class RouteAccessServiceCollectionExtensions
    {
        /// <summary>
        /// Applies <see cref="RouteAccessFilter"/> to every route.
        /// </summary>
        public static IServiceCollection AddRouteAccess(this IServiceCollection services)
        {
            services.AddScoped<ICallerContext, CallerContext>();
            services.Configure<MvcOptions>(options => options.Filters.Add<RouteAccessFilter>());

            return services;
        }
    }
}
