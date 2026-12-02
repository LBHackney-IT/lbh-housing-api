using System;

namespace HousingRegisterApi.V1.Infrastructure
{
    /// <summary>
    /// Who is making the current request. <see cref="RouteAccessFilter"/> uses this to enforce a route's
    /// rule; use cases use it only for behaviour that differs by caller, never to authorise.
    /// </summary>
    public interface ICallerContext
    {
        /// <summary>Staff in the admin, manager or officer group.</summary>
        bool IsStaffWrite { get; }

        /// <summary>Staff in any group, including read-only.</summary>
        bool IsStaff { get; }

        /// <summary>True when the request carries a valid resident token for this application.</summary>
        bool IsResidentFor(Guid applicationId);
    }
}
