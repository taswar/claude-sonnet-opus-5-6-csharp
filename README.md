# Claude Sonnet 5.6 and Opus 5.6 from C#

[![Build](https://github.com/taswar/claude-sonnet-opus-5-6-csharp/actions/workflows/dotnet.yml/badge.svg)](https://github.com/taswar/claude-sonnet-opus-5-6-csharp/actions/workflows/dotnet.yml)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen)](CONTRIBUTING.md)

![Claude Sonnet 5.6 and Opus 5.6 for C# developers](claude-sonnet-5-6-opus-5-6-csharp-feature-image.png)

A small .NET console sample that calls Claude Sonnet 5.6 and Opus 5.6 with the official [Anthropic C# SDK](https://github.com/anthropics/anthropic-sdk-csharp). The key, endpoint and model names are settings, so the same code runs against Anthropic directly or against a cloud platform (Amazon Bedrock, Claude Platform on AWS, Microsoft Foundry).

- ⭐ If this sample helps you, star the repo so other .NET developers can find it.
- 🔁 Related: [GPT-6.3 Astra C# Sample](https://github.com/taswar/gpt-6-3-astra-csharp)
- For my free ebook on prompt engineering, see [Prompt Engineering for .NET Developers](https://github.com/taswar/PromptEngineeringForDotNetDevelopers)

## What it shows

| Command | What it does |
| --- | --- |
| `check` (default) | Confirms your key, endpoint and model names work. |
| `compare` | Runs the same bug-hunting task on 5.5 and 5.6 and prints a table of tokens, time and estimated cost. |
| `effort` | Runs Sonnet 5.6 at `low`, `medium` and `high` effort to show effort as the main dial. |
| `vision <file.png>` | Reads a screenshot and returns a typed support ticket using a JSON schema. Defaults to `checkout-error.png`. |
| `handoff` | Sonnet drafts a fix, then Opus reviews it in the same conversation, thinking blocks included. |
| `progress` | Streams Opus 5.6 and prints thinking titles while it works (beta). |

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- An API key for Anthropic or for your cloud platform

## Setup

```powershell
git clone https://github.com/taswar/claude-sonnet-opus-5-6-csharp.git
cd claude-sonnet-opus-5-6-csharp
dotnet user-secrets set "CLAUDE_API_KEY" "<your-key>"
dotnet run -- check
```

Secrets are stored outside the project folder, so the key never lands in source control. Environment variables with the same names override them.

## Settings

| Name | Required | Purpose |
| --- | --- | --- |
| `CLAUDE_API_KEY` | Yes | Your API key. |
| `CLAUDE_ENDPOINT` | No | Base URL without `/v1/messages`. Defaults to `https://api.anthropic.com`. |
| `CLAUDE_SONNET_MODEL` | No | Sonnet model name. Defaults to `claude-sonnet-5-6`. |
| `CLAUDE_OPUS_MODEL` | No | Opus model name. Defaults to `claude-opus-5-6`. |
| `CLAUDE_OLD_SONNET_MODEL` | No | 5.5 Sonnet name for `compare` on non-Anthropic platforms. |
| `CLAUDE_OLD_OPUS_MODEL` | No | 5.5 Opus name for `compare` on non-Anthropic platforms. |
| `CLAUDE_WORKSPACE_ID` | No | Sent as `anthropic-workspace-id`. Needed on Claude Platform on AWS and for keys not scoped to one workspace. |

The platform is picked from the endpoint host:

- `api.anthropic.com`: Anthropic directly.
- `aws-external-anthropic.*`: Claude Platform on AWS (key sent as a bearer token).
- `bedrock-runtime.*`: Amazon Bedrock runtime, through the `Anthropic.Bedrock` package.
- Anything else: Foundry or a Bedrock Messages endpoint, key sent in `x-api-key`.

## Running

```powershell
dotnet run -- check
dotnet run -- compare
dotnet run -- effort
dotnet run -- vision checkout-error.png
dotnet run -- handoff
dotnet run -- progress
```

## Things worth noticing in the code

- Thinking is always on for 5.6, so `effort` is how you control it. Say what you want instead of relying on the default.
- `max_tokens` includes thinking tokens.
- Check `stop_reason` before parsing structured output. A schema request can end with `schema_enforcement_failed`, a refusal or `max_tokens`.
- In a multi-model handoff, send earlier blocks back exactly as received. Editing earlier turns returns a 400 on 5.6.
- Server-side refusal fallback is requested only when calling Anthropic.
- Cost figures are estimates from Anthropic list prices (Sonnet $2/$10, Opus $4/$20 per million tokens). Cloud platforms set their own.

## Costs

Every command except `check` on Anthropic or Claude Platform on AWS sends real requests and uses tokens. `check` on Bedrock and Foundry sends a tiny request because those have no Models API.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Please report security issues as described in [SECURITY.md](SECURITY.md).

## License

Released under the [MIT License](LICENSE).
