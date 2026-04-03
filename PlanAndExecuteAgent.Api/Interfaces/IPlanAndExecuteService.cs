using PlanAndExecuteAgent.Api.Models;

namespace PlanAndExecuteAgent.Api.Interfaces;

public interface IPlanAndExecuteService
{
    Task<QueryResponse> QueryAsync(string question, CancellationToken cancellationToken);
}
