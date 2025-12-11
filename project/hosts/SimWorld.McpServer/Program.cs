using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using SimWorld.Abstractions.Generated;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SimWorld.McpServer;

internal static class Program
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        // Build generic host for configuration and (optional) logging.
        // We clear logging providers to avoid writing anything to stdout,
        // since stdout is reserved for MCP JSON-RPC responses.
        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.ClearProviders();

        using var host = builder.Build();
        var configuration = host.Services.GetRequiredService<IConfiguration>();

        // Prefer SIMWORLD_API_HOST when set (as configured by SimWorld.Aspire),
        // otherwise fall back to SimWorld:ApiHost/SimWorld:ApiPort or a hardcoded default.
        var apiBase = configuration["SIMWORLD_API_HOST"];
        if (string.IsNullOrWhiteSpace(apiBase))
        {
            var apiHost = configuration["SimWorld:ApiHost"] ?? "127.0.0.1";
            var apiPort = configuration.GetValue("SimWorld:ApiPort", 5005);
            apiBase = $"http://{apiHost}:{apiPort}";
        }

        if (!apiBase.EndsWith("/", StringComparison.Ordinal))
        {
            apiBase += "/";
        }

        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri(apiBase)
        };

        await RunAsync(httpClient).ConfigureAwait(false);
        return 0;
    }

    private static async Task RunAsync(HttpClient httpClient)
    {
        while (true)
        {
            var line = await Console.In.ReadLineAsync().ConfigureAwait(false);
            if (line == null)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            JsonDocument? doc = null;
            try
            {
                doc = JsonDocument.Parse(line);
            }
            catch
            {
                continue;
            }

            var root = doc.RootElement;

            if (!root.TryGetProperty("method", out var methodElement) || methodElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var method = methodElement.GetString();
            if (string.IsNullOrEmpty(method))
            {
                continue;
            }

            var hasId = root.TryGetProperty("id", out var idElement);
            JsonElement? @params = null;
            if (root.TryGetProperty("params", out var paramsElement))
            {
                @params = paramsElement;
            }

            JsonObject? response;
            try
            {
                response = await HandleRequestAsync(httpClient, method, @params, hasId ? idElement : (JsonElement?)null).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (!hasId)
                {
                    continue;
                }

                response = CreateErrorResponse(idElement, -32001, $"Internal server error: {ex.Message}");
            }

            if (response != null)
            {
                var json = response.ToJsonString(SerializerOptions);
                await Console.Out.WriteLineAsync(json).ConfigureAwait(false);
                await Console.Out.FlushAsync().ConfigureAwait(false);
            }
        }
    }

    private static async Task<JsonObject?> HandleRequestAsync(HttpClient httpClient, string method, JsonElement? @params, JsonElement? id)
    {
        switch (method)
        {
            case "initialize":
                return CreateSuccessResponse(id, BuildInitializeResult());

            case "tools/list":
                return CreateSuccessResponse(id, BuildToolsListResult());

            case "tools/call":
                return await HandleToolsCallAsync(httpClient, @params, id).ConfigureAwait(false);

            case "resources/list":
                return CreateSuccessResponse(id, BuildResourcesListResult());

            case "resources/read":
                return await HandleResourcesReadAsync(httpClient, @params, id).ConfigureAwait(false);

            default:
                if (id == null)
                {
                    return null;
                }
                return CreateErrorResponse(id.Value, -32601, $"Method not found: {method}");
        }
    }

    private static JsonNode BuildInitializeResult()
    {
        var result = new JsonObject
        {
            ["protocolVersion"] = "2025-03-26",
            ["capabilities"] = new JsonObject
            {
                ["tools"] = new JsonObject(),
                ["resources"] = new JsonObject(),
                ["prompts"] = new JsonObject()
            },
            ["serverInfo"] = new JsonObject
            {
                ["name"] = "simworld-mcp-server",
                ["version"] = "0.1.0"
            }
        };

        return result;
    }

    private static JsonNode BuildToolsListResult()
    {
        var tools = new JsonArray
        {
            new JsonObject
            {
                ["name"] = "get-world-diagnostics",
                ["description"] = "Get diagnostics for the current SimWorld world from the API host.",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject()
                }
            },
            new JsonObject
            {
                ["name"] = "get-world-health",
                ["description"] = "Get health/liveness information for the SimWorld API host.",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject()
                }
            },
            new JsonObject
            {
                ["name"] = "list-worlds",
                ["description"] = "List available SimWorld worlds (placeholder data).",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject()
                }
            },
            new JsonObject
            {
                ["name"] = "get-current-world",
                ["description"] = "Get details for the current placeholder SimWorld world.",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject()
                }
            },
            new JsonObject
            {
                ["name"] = "get-current-world-events",
                ["description"] = "Get recent events for the current placeholder SimWorld world.",
                ["inputSchema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["properties"] = new JsonObject()
                }
            }
        };

        var result = new JsonObject
        {
            ["tools"] = tools
        };

        return result;
    }

    private static async Task<JsonObject?> HandleToolsCallAsync(HttpClient httpClient, JsonElement? @params, JsonElement? id)
    {
        if (id == null)
        {
            return null;
        }

        if (@params == null || @params.Value.ValueKind != JsonValueKind.Object)
        {
            return CreateErrorResponse(id.Value, -32602, "Invalid params for tools/call");
        }

        if (!@params.Value.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String)
        {
            return CreateErrorResponse(id.Value, -32602, "Tool name is required");
        }

        var name = nameElement.GetString();
        if (string.IsNullOrEmpty(name))
        {
            return CreateErrorResponse(id.Value, -32602, "Tool name must not be empty");
        }

        if (string.Equals(name, "get-world-diagnostics", StringComparison.OrdinalIgnoreCase))
        {
            return await CallTypedApiAndWrapAsync<WorldDiagnosticsDto>(httpClient, "diagnostics/world", id.Value, "get-world-diagnostics").ConfigureAwait(false);
        }

        if (string.Equals(name, "get-world-health", StringComparison.OrdinalIgnoreCase))
        {
            return await CallTypedApiAndWrapAsync<ServiceHealthDto>(httpClient, "health", id.Value, "get-world-health").ConfigureAwait(false);
        }

        if (string.Equals(name, "list-worlds", StringComparison.OrdinalIgnoreCase))
        {
            return await CallTypedApiAndWrapAsync<WorldListViewDto>(httpClient, "worlds", id.Value, "list-worlds").ConfigureAwait(false);
        }

        if (string.Equals(name, "get-current-world", StringComparison.OrdinalIgnoreCase))
        {
            return await CallTypedApiAndWrapAsync<WorldSummaryDto>(httpClient, "worlds/current", id.Value, "get-current-world").ConfigureAwait(false);
        }

        if (string.Equals(name, "get-current-world-events", StringComparison.OrdinalIgnoreCase))
        {
            return await CallTypedApiAndWrapAsync<WorldEventsViewDto>(httpClient, "worlds/current/events", id.Value, "get-current-world-events").ConfigureAwait(false);
        }

        return CreateErrorResponse(id.Value, -32601, $"Tool not found: {name}");
    }

    private static async Task<JsonObject?> CallApiAndWrapAsync(HttpClient httpClient, string relativePath, JsonElement id, string logicalName)
    {
        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.GetAsync(relativePath).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            var errorText = $"Failed to call SimWorld API endpoint '{logicalName}' at {httpClient.BaseAddress}{relativePath}: {ex.Message}";
            return CreateErrorResponse(id, -32002, errorText);
        }

        var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorText = $"SimWorld API endpoint '{logicalName}' returned {(int)httpResponse.StatusCode} {httpResponse.StatusCode}: {body}";
            return CreateErrorResponse(id, -32003, errorText);
        }

        var contentArray = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = body
            }
        };

        var result = new JsonObject
        {
            ["content"] = contentArray
        };

        return CreateSuccessResponse(id, result);
    }

    private static async Task<JsonObject?> CallTypedApiAndWrapAsync<TDto>(HttpClient httpClient, string relativePath, JsonElement id, string logicalName)
    {
        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.GetAsync(relativePath).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            var errorText = $"Failed to call SimWorld API endpoint '{logicalName}' at {httpClient.BaseAddress}{relativePath}: {ex.Message}";
            return CreateErrorResponse(id, -32002, errorText);
        }

        var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorText = $"SimWorld API endpoint '{logicalName}' returned {(int)httpResponse.StatusCode} {httpResponse.StatusCode}: {body}";
            return CreateErrorResponse(id, -32003, errorText);
        }

        TDto dto;
        try
        {
            dto = JsonSerializer.Deserialize<TDto>(body, SerializerOptions)!;
        }
        catch (Exception ex)
        {
            var errorText = $"SimWorld API endpoint '{logicalName}' returned payload that could not be deserialized to {typeof(TDto).Name}: {ex.Message}";
            return CreateErrorResponse(id, -32004, errorText);
        }

        var jsonText = JsonSerializer.Serialize(dto, SerializerOptions);

        var contentArray = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = jsonText
            }
        };

        var result = new JsonObject
        {
            ["content"] = contentArray
        };

        return CreateSuccessResponse(id, result);
    }

    private static JsonNode BuildResourcesListResult()
    {
        var resources = new JsonArray
        {
            new JsonObject
            {
                ["uri"] = "world://current-state",
                ["name"] = "Current SimWorld diagnostics",
                ["description"] = "Summary diagnostics for the currently generated SimWorld world from the API host.",
                ["mimeType"] = "application/json"
            }
        };

        var result = new JsonObject
        {
            ["resources"] = resources
        };

        return result;
    }

    private static async Task<JsonObject?> HandleResourcesReadAsync(HttpClient httpClient, JsonElement? @params, JsonElement? id)
    {
        if (id == null)
        {
            return null;
        }

        if (@params == null || @params.Value.ValueKind != JsonValueKind.Object)
        {
            return CreateErrorResponse(id.Value, -32602, "Invalid params for resources/read");
        }

        if (!@params.Value.TryGetProperty("uri", out var uriElement) || uriElement.ValueKind != JsonValueKind.String)
        {
            return CreateErrorResponse(id.Value, -32602, "Resource URI is required");
        }

        var uri = uriElement.GetString();
        if (!string.Equals(uri, "world://current-state", StringComparison.OrdinalIgnoreCase))
        {
            return CreateErrorResponse(id.Value, -32601, $"Resource not found: {uri}");
        }

        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.GetAsync("diagnostics/world").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            var errorText = $"Failed to call SimWorld diagnostics endpoint at {httpClient.BaseAddress}diagnostics/world: {ex.Message}";
            return CreateErrorResponse(id.Value, -32002, errorText);
        }

        var body = await httpResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorText = $"SimWorld diagnostics endpoint returned {(int)httpResponse.StatusCode} {httpResponse.StatusCode}: {body}";
            return CreateErrorResponse(id.Value, -32003, errorText);
        }

        var contentArray = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = body
            }
        };

        var result = new JsonObject
        {
            ["content"] = contentArray
        };

        return CreateSuccessResponse(id.Value, result);
    }

    private static JsonObject CreateSuccessResponse(JsonElement? id, JsonNode result)
    {
        var obj = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["result"] = result
        };

        if (id.HasValue)
        {
            obj["id"] = JsonNode.Parse(id.Value.GetRawText());
        }

        return obj;
    }

    private static JsonObject CreateErrorResponse(JsonElement id, int code, string message)
    {
        var error = new JsonObject
        {
            ["code"] = code,
            ["message"] = message
        };

        var obj = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = JsonNode.Parse(id.GetRawText()),
            ["error"] = error
        };

        return obj;
    }
}
