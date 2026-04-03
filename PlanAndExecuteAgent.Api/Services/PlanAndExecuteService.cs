using PlanAndExecuteAgent.Api.Interfaces;
using PlanAndExecuteAgent.Api.Models;
using PlanAndExecuteAgent.Api.Schema;

namespace PlanAndExecuteAgent.Api.Services;

public class PlanAndExecuteService(
    IOllamaChatService ollamaChatService) : IPlanAndExecuteService
{
    private enum StringTools
    {
        CapitaliseTool,
        RemoveSpacesTool,
        ReverseStringTool,
    }

    private static readonly string _toolNames = string.Join(",", Enum.GetValues<StringTools>()).TrimEnd(',');
    private static readonly List<OllamaTool> _tools = new List<OllamaTool>();

    static PlanAndExecuteService()
    {
        var toolsSchema = new Dictionary<StringTools, string>
        {
            { StringTools.CapitaliseTool, "Changes the casing of a string to uppercase" },
            { StringTools.RemoveSpacesTool, "Removes the spaces of a string" },
            { StringTools.ReverseStringTool, "Reverses the string" },
        };

        foreach (var toolSchema in toolsSchema)
        {
            var function = new OllamaFunction
            {
                Description = toolSchema.Value,
                Name = toolSchema.Key.ToString(),
                Parameters = new OllamaFunctionParameters 
                {
                    Type = "object",
                    Required = ["input"],
                    Properties = new 
                    {
                        input = new 
                        { 
                            type = "string",
                            description = "The user's input",
                        }
                    }
                }
            };

            _tools.Add(new OllamaTool 
            {
                Type = "function",
                Function = function,
            });
        }
    }

    public async Task<QueryResponse> QueryAsync(string question, CancellationToken cancellationToken)
    {
        var conversation = new OllamaConversation 
        {
            Model = "qwen2.5:3b",
            Tools = _tools,
            Stream = false,
            Messages = 
            [
                new OllamaMessage
                {
                    Role = "system",
                    Content =   "You are a helpful assistant. Before answering, plan ALL the tools you need and return all tool calls at once. " +                                
                                "Do not answer until you have called all necessary tools. " +
                                "Do not return any internal monologue, reasoning, or phrases like \"The final answer is\". Return the actual final answer only.",
                },
                new OllamaMessage
                {
                    Role = "user",
                    Content = question,
                },
            ]
        };

        var chatResponse = await ollamaChatService.ChatAsync(conversation);
        if (!chatResponse.IsSuccess)
        {
            return new QueryResponse(false, chatResponse.ErrorMessage);
        }

        var assistantMessage = chatResponse.Result?["message"];
        var toolCalls = assistantMessage?["tool_calls"]?.AsArray();

        if (toolCalls == null || toolCalls.Count == 0)
        {
            return new QueryResponse(true, assistantMessage?["content"]?.GetValue<string>() ?? "No Response");
        }

        // Add the full plan to the conversation
        conversation.Messages.Add(new OllamaMessage
        {
            Role = "assistant",
            Content = assistantMessage?["content"]?.GetValue<string>() ?? "",
            ToolCalls = toolCalls,
        });

        for (int t = 0; t < toolCalls.Count; t++)
        {
            var toolName = toolCalls[t]?["function"]?["name"]?.GetValue<string>();
            if (!Enum.TryParse<StringTools>(toolName, out var stringTool))
            {
                return new QueryResponse(false, $"Invalid tool returned from LLM: {toolName}");
            }

            switch (stringTool)
            {
                case StringTools.CapitaliseTool:
                    question = question.ToUpper();

                    conversation.Messages.Add(new OllamaMessage
                    {
                        Role = "tool",
                        Content = question,
                    });
                    break;

                case StringTools.RemoveSpacesTool:
                    question = question.Replace(" ", "");

                    conversation.Messages.Add(new OllamaMessage
                    {
                        Role = "tool",
                        Content = question,
                    });
                    break;

                case StringTools.ReverseStringTool:
                    question = new string(question.Reverse().ToArray());

                    conversation.Messages.Add(new OllamaMessage
                    {
                        Role = "tool",
                        Content = question,
                    });
                    break;

                default:
                    break;
            }
        }

        // Generate final answer
        var finalResponse = await ollamaChatService.ChatAsync(conversation);
        if (!finalResponse.IsSuccess)
        {
            return new QueryResponse(false, finalResponse.ErrorMessage);
        }

        return new QueryResponse(true, finalResponse.Result?["message"]?["content"]?.GetValue<string>() ?? "No Final Response");
    }
}
