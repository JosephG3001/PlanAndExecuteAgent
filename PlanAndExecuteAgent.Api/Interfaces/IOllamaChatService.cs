using PlanAndExecuteAgent.Api.Models;
using PlanAndExecuteAgent.Api.Schema;

namespace PlanAndExecuteAgent.Api.Interfaces;

public interface IOllamaChatService
{
    Task<ChatResponse> ChatAsync(OllamaConversation ollamaConversation);
}
