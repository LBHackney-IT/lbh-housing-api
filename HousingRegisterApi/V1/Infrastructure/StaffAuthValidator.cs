using Hackney.Core.Http;
using Hackney.Core.JWT;
using HousingRegisterApi.V1;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HousingRegisterApi.V1.Infrastructure
{
    /// <remarks>
    /// The staff token is read, not verified: <see cref="ITokenFactory"/> does not check its signature.
    /// </remarks>
    public static class StaffAuthValidator
    {
        /// <summary>
        /// True when the request carries a staff token in one of the groups that may
        /// write applications (admin, manager or officer). Read-only staff, residents (who
        /// reach this API without an Authorization header) and unparseable tokens are not.
        /// </summary>
        public static bool IsStaffWithWriteAccess(
            HttpContext context,
            IHttpContextWrapper contextWrapper,
            ITokenFactory tokenFactory,
            ApiOptions apiOptions)
        {
            return IsInAnyGroup(context, contextWrapper, tokenFactory, apiOptions.GetStaffGroupsAllowedToCreateApplications());
        }

        /// <summary>
        /// True when the request carries a staff token in any staff group, including read-only.
        /// </summary>
        public static bool IsStaff(
            HttpContext context,
            IHttpContextWrapper contextWrapper,
            ITokenFactory tokenFactory,
            ApiOptions apiOptions)
        {
            return IsInAnyGroup(context, contextWrapper, tokenFactory, apiOptions.GetAllStaffGroups());
        }

        private static bool IsInAnyGroup(
            HttpContext context,
            IHttpContextWrapper contextWrapper,
            ITokenFactory tokenFactory,
            IEnumerable<string> groups)
        {
            var allowedGroups = groups.ToList();
            if (!allowedGroups.Any())
            {
                return false;
            }

            if (!TryGetStaffToken(context, contextWrapper, tokenFactory, out var token))
            {
                return false;
            }

            return token.Groups != null &&
                token.Groups.Any(group => allowedGroups.Contains(group, StringComparer.OrdinalIgnoreCase));
        }

        private static bool TryGetStaffToken(
            HttpContext context,
            IHttpContextWrapper contextWrapper,
            ITokenFactory tokenFactory,
            out Token token)
        {
            token = null;

            try
            {
                token = tokenFactory.Create(contextWrapper.GetContextRequestHeaders(context));
            }
            catch (ArgumentException)
            {
                return false;
            }

            return token != null;
        }
    }
}
