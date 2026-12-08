using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenUISharp.Avalonia.Chat.Services;

/// <summary>
/// Built-in agent tools mirroring `openui/examples/agent-frameworks/vercel-ai-sdk/src/lib/tools.ts`:
/// `get_weather`, `get_stock_price`, and `search_web`.
/// </summary>
public static class DemoTools
{
    private static readonly Dictionary<string, int> KnownTemps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tokyo"] = 22,
        ["san francisco"] = 18,
        ["london"] = 14,
        ["new york"] = 25,
        ["paris"] = 19,
        ["sydney"] = 27,
        ["mumbai"] = 33,
        ["berlin"] = 16,
        ["shanghai"] = 21,
        ["beijing"] = 17
    };

    private static readonly string[] WeatherConditions =
        ["Sunny", "Partly Cloudy", "Cloudy", "Light Rain", "Clear Skies"];

    private static readonly Dictionary<string, double> KnownPrices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AAPL"] = 189.84,
        ["GOOGL"] = 141.80,
        ["TSLA"] = 248.42,
        ["MSFT"] = 378.91,
        ["AMZN"] = 178.25,
        ["NVDA"] = 875.28,
        ["META"] = 485.58
    };

    public static JsonArray GetOpenAIToolDefinitions() => new(
        BuildToolSchema(
            "get_weather",
            "Get current weather and 2-day forecast for a location.",
            new JsonObject
            {
                ["location"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "City name, e.g. Tokyo"
                }
            },
            ["location"]),
        BuildToolSchema(
            "get_stock_price",
            "Get current stock price, daily change, volume, and high/low range for a ticker symbol.",
            new JsonObject
            {
                ["symbol"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Ticker symbol, e.g. AAPL"
                }
            },
            ["symbol"]),
        BuildToolSchema(
            "search_web",
            "Search the web for up-to-date information on a topic.",
            new JsonObject
            {
                ["query"] = new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Search query"
                }
            },
            ["query"])
    );

    public static async Task<string> ExecuteAsync(string toolName, string argumentsJson, CancellationToken ct)
    {
        JsonObject? args = null;
        try
        {
            args = JsonNode.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson) as JsonObject;
        }
        catch
        {
            args = new JsonObject();
        }

        switch (toolName)
        {
            case "get_weather":
            {
                await Task.Delay(450, ct);
                var location = args?["location"]?.GetValue<string>() ?? "Tokyo";
                var temp = KnownTemps.TryGetValue(location.Trim(), out var known)
                    ? known
                    : Random.Shared.Next(8, 32);
                var condition = WeatherConditions[Random.Shared.Next(WeatherConditions.Length)];
                var payload = new
                {
                    location,
                    temperature_celsius = temp,
                    temperature_fahrenheit = (int)Math.Round(temp * 1.8 + 32),
                    condition,
                    humidity_percent = Random.Shared.Next(40, 80),
                    wind_speed_kmh = Random.Shared.Next(6, 28),
                    forecast = new[]
                    {
                        new { day = "Tomorrow", high = temp + 2, low = temp - 4, condition = "Partly Cloudy" },
                        new { day = "Day After", high = temp + 1, low = temp - 3, condition = "Sunny" }
                    }
                };
                return JsonSerializer.Serialize(payload);
            }

            case "get_stock_price":
            {
                await Task.Delay(350, ct);
                var symbol = (args?["symbol"]?.GetValue<string>() ?? "AAPL").Trim().ToUpperInvariant();
                var basePrice = KnownPrices.TryGetValue(symbol, out var known)
                    ? known
                    : Math.Round(Random.Shared.NextDouble() * 420 + 30, 2);
                var change = Math.Round(Random.Shared.NextDouble() * 8 - 4, 2);
                var price = Math.Round(basePrice + change, 2);
                var payload = new
                {
                    symbol,
                    price,
                    change,
                    change_percent = Math.Round(change / basePrice * 100, 2),
                    volume = $"{Math.Round(Random.Shared.NextDouble() * 45 + 12, 1)}M",
                    day_high = Math.Round(price + Math.Abs(change) + 1.5, 2),
                    day_low = Math.Round(price - Math.Abs(change) - 1.2, 2)
                };
                return JsonSerializer.Serialize(payload);
            }

            case "search_web":
            {
                await Task.Delay(500, ct);
                var query = args?["query"]?.GetValue<string>() ?? string.Empty;
                var payload = new
                {
                    query,
                    results = new[]
                    {
                        new { title = $"Top result for \"{query}\"", snippet = $"Comprehensive overview of {query} with the latest information." },
                        new { title = $"{query} - Latest News", snippet = $"Recent developments and updates related to {query}." },
                        new { title = $"Understanding {query}", snippet = $"An in-depth guide explaining key details about {query}." }
                    }
                };
                return JsonSerializer.Serialize(payload);
            }

            default:
                return JsonSerializer.Serialize(new { error = $"Unknown tool `{toolName}`" });
        }
    }

    private static JsonObject BuildToolSchema(
        string name,
        string description,
        JsonObject properties,
        string[] required)
    {
        var reqArr = new JsonArray();
        foreach (var r in required) reqArr.Add(r);

        return new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = name,
                ["description"] = description,
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = properties,
                    ["required"] = reqArr
                }
            }
        };
    }
}
