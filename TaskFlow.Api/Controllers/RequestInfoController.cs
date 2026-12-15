using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.Api.Controllers
{
    [ApiController]
    [Route("/api/info")]
    public class RequestInfoController : ControllerBase
    {
        [HttpGet]
        public ActionResult Get() {
			return Ok(new
			{
				Method = HttpContext.Request.Method,
				Path = HttpContext.Request.Path.Value,
				QueryString = HttpContext.Request.QueryString.Value,
				Hostname = HttpContext.Request.Host.Value,
				Scheme = HttpContext.Request.Scheme,
				TraceIdentifier = HttpContext.TraceIdentifier
			});
		}
    }
}
