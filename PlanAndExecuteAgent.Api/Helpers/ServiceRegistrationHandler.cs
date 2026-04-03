using PlanAndExecuteAgent.Api.Interfaces;
using PlanAndExecuteAgent.Api.Services;

namespace PlanAndExecuteAgent.Api.Helpers;

public static class ServiceRegistrationHandler
{
    public static void RegisterServices(this IServiceCollection services)
    {
        services.AddHttpClient<IOllamaChatService, OllamaChatService>(
            client => client.BaseAddress = new Uri("http://127.0.0.1:11434"));

        services.AddTransient<IPlanAndExecuteService, PlanAndExecuteService>();
    }
}
