using Microsoft.AspNetCore.Mvc;

namespace RestServiceB.Controllers
{
    [ApiController]
    [Route("api/data")]
    public class DataController : ControllerBase
    {
        private const string FilePath = "data/messages.txt";

        [HttpGet]
        public IActionResult Get()
        {
            if (!System.IO.File.Exists(FilePath))
                return Ok(Array.Empty<string>());

            string[] lines = System.IO.File.ReadAllLines(FilePath);
            return Ok(lines);
        }
    }
}
