using HousingRegisterApi.V1.Boundary.Request;
using HousingRegisterApi.V1.Boundary.Response;
using HousingRegisterApi.V1.Boundary.Response.Exceptions;
using HousingRegisterApi.V1.UseCase;
using HousingRegisterApi.V1.UseCase.Interfaces;
using HousingRegisterApi.V1.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;

namespace HousingRegisterApi.V1.Controllers
{
    [ApiController]
    [Route("api/v1/auth")]
    [Produces("application/json")]
    [ApiVersion("1.0")]
    public class AuthApiController : BaseController
    {
        private readonly ICreateAuthUseCase _createAuthUseCase;
        private readonly IVerifyAuthUseCase _verifyAuthUseCase;

        public AuthApiController(
            ICreateAuthUseCase createAuthUseCase,
            IVerifyAuthUseCase verifyAuthUseCase)
        {
            _createAuthUseCase = createAuthUseCase;
            _verifyAuthUseCase = verifyAuthUseCase;
        }

        /// <summary>
        /// Generate a verify code for an existing application
        /// </summary>
        /// <response code="200">Success</response>
        /// <response code="400">Invalid email address</response>
        /// <response code="404">Application not found</response>
        /// <response code="500">Internal server error</response>
        [PublicRoute]
        [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Route("generate")]
        public IActionResult GenerateCode([FromBody] CreateAuthRequest request)
        {
            try
            {
                var result = _createAuthUseCase.Execute(request);
                return Ok(result);
            }
            catch (InvalidAuthEmailException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (AuthGenerateBlockedException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Verfies and email and verification code belong to an application
        /// </summary>
        /// <response code="200">Success</response>
        /// <response code="400">Invalid email address</response>
        /// <response code="404">Application not found</response>
        /// <response code="500">Internal server error</response>
        [PublicRoute]
        [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [HttpPost]
        [Route("verify")]
        public IActionResult VerifyCode([FromBody] VerifyAuthRequest request)
        {
            try
            {
                var result = _verifyAuthUseCase.Execute(request);
                if (result == null) return NotFound();

                return Ok(result);
            }
            catch (InvalidAuthEmailException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
