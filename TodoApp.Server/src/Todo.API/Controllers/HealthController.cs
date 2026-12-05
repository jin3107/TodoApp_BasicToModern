using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Todo.API.Controllers
{
    [Route("healthz")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        /// <summary>
        /// Liveness probe for uptime pingers and the hosting platform (GET and HEAD). Anonymous and does not touch the database.
        /// </summary>
        /// <returns>200 with a small JSON body while the process is serving requests.</returns>
        [HttpGet]
        [HttpHead]
        [AllowAnonymous]
        public IActionResult Get() => Ok(new { status = "ok" });
    }
}
