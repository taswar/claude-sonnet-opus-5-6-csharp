// Claude Sonnet 5.6 and Opus 5.6 from C# with the Anthropic SDK.
// The key, the endpoint and the model names are settings, so the same code can call Anthropic or a cloud platform.
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Bedrock;
using Anthropic.Core;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Configuration;

// Settings come from .NET user secrets, which live outside the project folder. Environment variables override them.
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

string? Setting(string name) => config[name] is { Length: > 0 } value ? value.Trim() : null;

var apiKey = Setting("CLAUDE_API_KEY")
    ?? throw new InvalidOperationException("Set your key: dotnet user-secrets set \"CLAUDE_API_KEY\" \"<your-key>\"");

// The base URL, without /v1/messages. Leave it unset to call Anthropic directly.
var endpoint = (Setting("CLAUDE_ENDPOINT") ?? "https://api.anthropic.com").TrimEnd('/');
if (endpoint.EndsWith("/v1/messages")) endpoint = endpoint[..^"/v1/messages".Length];
var host = new Uri(endpoint).Host;

var isAnthropic = host == "api.anthropic.com";
var isAwsPlatform = host.StartsWith("aws-external-anthropic.");
var isBedrockRuntime = host.StartsWith("bedrock-runtime.");

// Each platform has its own model names. Set these to the names yours uses.
var Sonnet = Setting("CLAUDE_SONNET_MODEL") ?? "claude-sonnet-5-6";
var Opus = Setting("CLAUDE_OPUS_MODEL") ?? "claude-opus-5-6";

var client = CreateClient();

const string BugTask = """
    This C# method sometimes throws InvalidOperationException in production, and sometimes returns the wrong total.
    Find every bug, then give the corrected method. Keep the answer short.

    private readonly Dictionary<string, decimal> _cache = new();

    public async Task<decimal> TotalAsync(IEnumerable<Order> orders)
    {
        decimal total = 0;
        var tasks = orders.Select(async order =>
        {
            if (!_cache.ContainsKey(order.Currency))
                _cache.Add(order.Currency, await _rates.GetAsync(order.Currency));
            total += order.Amount * _cache[order.Currency];
        });
        await Task.WhenAll(tasks);
        return Math.Round(total);
    }
    """;

try
{
    switch (args.FirstOrDefault() ?? "check")
    {
        case "check": await CheckAsync(); break;
        case "compare": await CompareAsync(); break;
        case "effort": await EffortAsync(); break;
        case "vision": await VisionAsync(args.ElementAtOrDefault(1) ?? "checkout-error.png"); break;
        case "handoff": await HandoffAsync(); break;
        case "progress": await ProgressAsync(); break;
        default: Console.WriteLine("Usage: dotnet run -- [check | compare | effort | vision <file.png> | handoff | progress]"); break;
    }
}
catch (AnthropicUnauthorizedException)
{
    Console.WriteLine("401: the key is wrong, disabled or expired. Create a new one and set the secret again.");
}
catch (AnthropicForbiddenException e)
{
    Console.WriteLine($"403: the key is valid but isn't allowed to do this. Check its workspace and role. {e.Message}");
}
catch (AnthropicRateLimitException)
{
    Console.WriteLine("429: rate limited, after the SDK's own retries. Wait and run it again.");
}
catch (AnthropicApiException e)
{
    Console.WriteLine($"API error: {e.Message}");
}

// ------------------------------------------------------------------ 0. Do the key, endpoint and model names work?

async Task CheckAsync()
{
    Console.WriteLine($"Endpoint: {endpoint}");
    foreach (var id in new[] { Sonnet, Opus })
    {
        if (isAnthropic || isAwsPlatform)
        {
            // Reads the model record. No tokens used.
            var model = await client.Models.Retrieve(id);
            Console.WriteLine($"OK  {model.ID}  context {model.MaxInputTokens:N0}  max output {model.MaxTokens:N0}");
        }
        else
        {
            // Bedrock and Foundry have no Models API, so send a very small request instead. It costs a little.
            var reply = await client.Beta.Messages.Create(Request(id, Effort.Low,
                [new BetaUserMessageParam { Content = "Reply with OK." }]));
            Console.WriteLine($"OK  {id}  stop_reason {reply.StopReason?.Raw()}");
        }
    }
}

// ------------------------------------------------------------------ 1. 5.5 against 5.6

async Task CompareAsync()
{
    // The 5.5 names are known for Anthropic. Elsewhere, set them as secrets or the run shows 5.6 only.
    var oldSonnet = Setting("CLAUDE_OLD_SONNET_MODEL") ?? (isAnthropic ? "claude-sonnet-5-5" : null);
    var oldOpus = Setting("CLAUDE_OLD_OPUS_MODEL") ?? (isAnthropic ? "claude-opus-5-5" : null);

    var rows = new List<string>();
    foreach (var model in new[] { oldSonnet, Sonnet, oldOpus, Opus }.OfType<string>())
    {
        rows.Add(await RunAsync(model, Effort.Medium, model));
    }
    PrintTable("model", rows);
}

// ------------------------------------------------------------------ 2. Effort is the dial now

async Task EffortAsync()
{
    var rows = new List<string>();
    foreach (var effort in new[] { Effort.Low, Effort.Medium, Effort.High })
    {
        rows.Add(await RunAsync(Sonnet, effort, effort.ToString().ToLowerInvariant()));
    }
    PrintTable("effort", rows);
}

async Task<string> RunAsync(string model, Effort effort, string label)
{
    var timer = Stopwatch.StartNew();
    var response = await client.Beta.Messages.Create(Request(model, effort,
        [new BetaUserMessageParam { Content = BugTask }]));
    timer.Stop();

    Console.WriteLine($"###################### {model} / effort {effort.ToString().ToLowerInvariant()} ######################");
    Console.WriteLine(TextOf(response));
    return $"{label,-36} {response.Usage.InputTokens,7} {response.Usage.OutputTokens,7} {timer.Elapsed.TotalSeconds,7:F1} {Cost(response),10:F5}";
}

// ------------------------------------------------------------------ 3. A screenshot into a typed record

async Task VisionAsync(string path)
{
    var image = Convert.ToBase64String(await File.ReadAllBytesAsync(path));
    var request = Request(Sonnet, Effort.Low, [
        new BetaUserMessageParam
        {
            Content = new List<BetaContentBlockParam>
            {
                new BetaImageBlockParam { Source = new BetaBase64ImageSource { Data = image, MediaType = MediaType.ImagePng } },
                new BetaTextBlockParam { Text = "A customer sent this screenshot. Read it and fill in the ticket." }
            }
        }
    ]) with
    {
        OutputConfig = new BetaOutputConfig
        {
            Effort = Effort.Low,
            Format = new BetaJsonOutputFormat { Schema = TicketSchema() }
        }
    };

    var response = await client.Beta.Messages.Create(request);

    // Check why it stopped BEFORE parsing. On 5.6 a schema request can end with schema_enforcement_failed,
    // which means the text does not match the schema. A refusal or max_tokens can leave half a document too.
    var stop = response.StopReason?.Raw();
    if (stop != "end_turn")
    {
        Console.WriteLine($"No usable ticket. stop_reason = {stop}. Discard it and try again.");
        return;
    }

    var ticket = JsonSerializer.Deserialize<Ticket>(TextOf(response), JsonSerializerOptions.Web)!;
    Console.WriteLine($"Problem:    {ticket.Problem}");
    Console.WriteLine($"Error code: {ticket.ErrorCode}");
    Console.WriteLine($"Amount:     {ticket.Amount}");
    Console.WriteLine($"Team:       {ticket.Team}");
    Console.WriteLine($"Cost:       ${Cost(response):F5}");
}

// ------------------------------------------------------------------ 4. Sonnet drafts, Opus reviews, same conversation

async Task HandoffAsync()
{
    var history = new List<BetaMessageParam> { new BetaUserMessageParam { Content = BugTask } };

    var draft = await client.Beta.Messages.Create(Request(Sonnet, Effort.Medium, [.. history]));
    Console.WriteLine($"###################### draft by {draft.Model.Raw()} ######################");
    Console.WriteLine(TextOf(draft));
    if (draft.StopReason?.Raw() != "end_turn") return;

    // Send every block back exactly as it came, thinking blocks included. Opus 5.6 can read Sonnet 5.6's reasoning.
    // Don't edit earlier turns: on 5.6 that returns a 400 by default.
    history.Add(new BetaAssistantMessageParam
    {
        Content = draft.Content.Select(block => new BetaContentBlockParam(block.Json)).ToList()
    });
    history.Add(new BetaUserMessageParam
    {
        Content = "Review that fix as a senior engineer. What did it miss, or what would you change? Be brief."
    });

    var review = await client.Beta.Messages.Create(Request(Opus, Effort.Medium, history));
    Console.WriteLine($"###################### review by {review.Model.Raw()} ######################");
    Console.WriteLine(TextOf(review));
    Console.WriteLine($"Draft ${Cost(draft):F5} + review ${Cost(review):F5}");
}

// ------------------------------------------------------------------ 5. Show progress while it thinks (beta)

async Task ProgressAsync()
{
    var request = Request(Opus, Effort.High, [new BetaUserMessageParam { Content = BugTask }]) with
    {
        Betas = isAnthropic
            ? ["server-side-fallback-2026-07-01", "thinking-display-titles-2026-12-01"]
            : ["thinking-display-titles-2026-12-01"],
        Thinking = new BetaThinkingConfigAdaptive { Display = Display.Titles }
    };

    var title = new StringBuilder();
    string? stop = null;
    await foreach (var part in client.Beta.Messages.CreateStreaming(request))
    {
        if (part.TryPickContentBlockDelta(out var delta))
        {
            if (delta.Delta.TryPickThinking(out var thinking))
            {
                // Each title ends with a newline. Empty deltas are keep-alives.
                title.Append(thinking.Thinking);
                if (thinking.Thinking.EndsWith('\n'))
                {
                    Console.WriteLine($"  ... {title.ToString().Trim()}");
                    title.Clear();
                }
            }
            else if (delta.Delta.TryPickText(out var text))
            {
                Console.Write(text.Text);
            }
        }
        else if (part.TryPickDelta(out var end))
        {
            stop = end.Delta.StopReason?.Raw();
        }
    }
    Console.WriteLine();
    Console.WriteLine($"stop_reason = {stop}");
}

// ------------------------------------------------------------------ Shared helpers

// The settings decide which client to build. Everything after this is the same for every platform.
AnthropicClient CreateClient()
{
    // Amazon Bedrock's runtime endpoint has its own request format, which the Anthropic.Bedrock package handles.
    if (isBedrockRuntime)
    {
        return new AnthropicBedrockClient(new AnthropicBedrockApiTokenCredentials
        {
            BearerToken = apiKey,
            Region = host.Split('.')[1]
        });
    }

    // Everywhere else it's the plain client. Claude Platform on AWS takes the key as a bearer token.
    // Anthropic, Foundry and the Bedrock Messages endpoint all accept it in the x-api-key header.
    // Both credential properties are always assigned, so a stray ANTHROPIC_* environment variable is never sent.
    var headers = new Dictionary<string, string>();
    if (!isAwsPlatform) headers["x-api-key"] = apiKey;
    // Required on Claude Platform on AWS, and for Anthropic keys that aren't scoped to one workspace.
    if (Setting("CLAUDE_WORKSPACE_ID") is { } workspace) headers["anthropic-workspace-id"] = workspace;

    return new AnthropicClient(new ClientOptions
    {
        BaseUrl = endpoint,
        ApiKey = null,
        AuthToken = isAwsPlatform ? apiKey : null,
        ExtraHeaders = headers
    });
}

MessageCreateParams Request(string model, Effort effort, List<BetaMessageParam> messages)
{
    var request = new MessageCreateParams
    {
        Model = model,
        MaxTokens = 16000,   // thinking counts toward this, even when you don't see it
        Messages = messages,
        // Thinking is always on for 5.6, so effort is how you control it. The default is medium: say what you want.
        OutputConfig = new BetaOutputConfig { Effort = effort }
    };
    // Server-side refusal fallback: if a safety classifier declines, retry on the recommended model.
    // It isn't available on Bedrock or Foundry, so only ask for it when calling Anthropic.
    return isAnthropic
        ? request with { Betas = ["server-side-fallback-2026-07-01"], Fallbacks = new Default() }
        : request;
}

static string TextOf(BetaMessage response)
{
    if (response.StopReason?.Raw() == "refusal") return "[declined by a safety classifier]";
    return string.Join("\n", response.Content.Select(block => block.Value).OfType<BetaTextBlock>().Select(block => block.Text));
}

// USD per 1M tokens, from Anthropic's list prices: Sonnet $2/$10, Opus $4/$20. Cloud platforms set their own.
// Cache reads are 5% of input, 5-minute writes 125%.
static decimal Cost(BetaMessage response)
{
    var (input, output) = response.Model.Raw().Contains("opus") ? (4.00m, 20.00m) : (2.00m, 10.00m);
    var usage = response.Usage;
    return (usage.InputTokens * input
        + (usage.CacheReadInputTokens ?? 0) * input * 0.05m
        + (usage.CacheCreationInputTokens ?? 0) * input * 1.25m
        + usage.OutputTokens * output) / 1_000_000m;
}

static void PrintTable(string first, List<string> rows)
{
    Console.WriteLine();
    Console.WriteLine($"{first,-36} {"input",7} {"output",7} {"secs",7} {"est. $",10}");
    rows.ForEach(Console.WriteLine);
}

static Dictionary<string, JsonElement> TicketSchema() => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["problem", "errorCode", "amount", "team"],
      "properties": {
        "problem":   { "type": "string", "description": "One sentence." },
        "errorCode": { "type": "string", "description": "Empty if none is shown." },
        "amount":    { "type": "string", "description": "The amount with its currency, or empty." },
        "team":      { "type": "string", "enum": ["billing", "engineering", "support"] }
      }
    }
    """)!;

// ------------------------------------------------------------------ Types go after the top-level code

record Ticket(string Problem, string ErrorCode, string Amount, string Team);
