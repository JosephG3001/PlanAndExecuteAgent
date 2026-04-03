using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlanAndExecuteAgent.Api.Interfaces;
using PlanAndExecuteAgent.Api.Models;

namespace PlanAndExecuteAgent.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class QueryController(
    IPlanAndExecuteService planAndExecuteService) : ControllerBase
{
    [HttpPost()]
    public async Task<IActionResult> Query([FromBody] QueryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest();
        }

        var result = await planAndExecuteService.QueryAsync(request.Question, cancellationToken);
        return Ok(result);
    }
}
