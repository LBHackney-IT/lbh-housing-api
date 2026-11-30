using System;

namespace HousingRegisterApi.V1.Infrastructure
{
    /// <summary>
    /// The kinds of caller a route can allow. Combine them to allow more than one, for example
    /// <c>Callers.StaffWrite | Callers.Resident</c>.
    /// </summary>
    [Flags]
    public enum Callers
    {
        None = 0,

        /// <summary>The resident of the application in the route's {id}, shown by their resident token.</summary>
        Resident = 1,

        /// <summary>Staff in any group, including read-only (the group that cannot change data).</summary>
        AnyStaff = 2,

        /// <summary>Staff in the admin, manager or officer group.</summary>
        StaffWrite = 4,
    }

    /// <summary>
    /// States who may call a route. Every route must have either this or <see cref="PublicRouteAttribute"/>:
    /// <see cref="RouteAccessFilter"/> refuses a route that has neither, so a new route is closed until its
    /// access is decided. Routes and their rules are listed in <c>RouteAccessTableTests</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class AllowCallersAttribute : Attribute
    {
        public AllowCallersAttribute(Callers callers)
        {
            Callers = callers;
        }

        public Callers Callers { get; }
    }

    /// <summary>
    /// Marks a route anyone may call, such as sign-in and health checks.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class PublicRouteAttribute : Attribute
    {
    }
}
