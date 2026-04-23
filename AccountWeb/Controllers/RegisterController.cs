using AccountWeb.Models;
using AccountWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace AccountWeb.Controllers
{
    [ApiController]
    [Route("api/account")]
    public class RegisterController : ControllerBase
    {
        private readonly AccountRegistrationService _registrationService;

        public RegisterController(AccountRegistrationService registrationService)
        {
            _registrationService = registrationService;
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterAccountRequest request)
        {
            var result = _registrationService.Register(request);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Message });
        }
    }
}
