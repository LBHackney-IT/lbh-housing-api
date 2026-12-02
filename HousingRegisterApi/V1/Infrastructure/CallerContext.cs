using Hackney.Core.Http;
using Hackney.Core.JWT;
using Microsoft.AspNetCore.Http;
using System;

namespace HousingRegisterApi.V1.Infrastructure
{
    /// <summary>
    /// Works out who is calling from the request headers.
    ///
    /// Resident tokens are verified: they are signed with the API's own secret.
    /// Staff tokens are only decoded, not verified, because <see cref="ITokenFactory"/> does not check
    /// the signature. A staff rule therefore guards against mistakes and misuse by callers that hold the
    /// API key, not against one that forges a token.
    /// </summary>
    public class CallerContext : ICallerContext
    {
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly IHttpContextWrapper _contextWrapper;
        private readonly ITokenFactory _tokenFactory;
        private readonly ITokenGenerator _tokenGenerator;
        private readonly ApiOptions _apiOptions;

        public CallerContext(
            IHttpContextAccessor contextAccessor,
            IHttpContextWrapper contextWrapper,
            ITokenFactory tokenFactory,
            ITokenGenerator tokenGenerator,
            ApiOptions apiOptions)
        {
            _contextAccessor = contextAccessor;
            _contextWrapper = contextWrapper;
            _tokenFactory = tokenFactory;
            _tokenGenerator = tokenGenerator;
            _apiOptions = apiOptions;
        }

        public bool IsStaffWrite => StaffAuthValidator.IsStaffWithWriteAccess(
            _contextAccessor.HttpContext, _contextWrapper, _tokenFactory, _apiOptions);

        public bool IsStaff => StaffAuthValidator.IsStaff(
            _contextAccessor.HttpContext, _contextWrapper, _tokenFactory, _apiOptions);

        public bool IsResidentFor(Guid applicationId) => ResidentAuthValidator.IsResidentForApplication(
            _contextAccessor.HttpContext, _contextWrapper, _tokenGenerator, applicationId);
    }
}
