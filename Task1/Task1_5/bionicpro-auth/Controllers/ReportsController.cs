using Microsoft.AspNetCore.Mvc;

namespace Bionic.Auth.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var token = HttpContext.Items["AccessToken"];
        if (token == null)
            return Unauthorized();

        return Ok("AUTHORIZED");
    }
}