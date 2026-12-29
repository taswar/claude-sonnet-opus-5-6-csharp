# Security Policy

## Reporting a vulnerability

Please do not open a public issue. Use GitHub's private vulnerability reporting (the **Security** tab, then **Report a vulnerability**) on this repository.

Include what you found, how to reproduce it and the impact. We will acknowledge the report as soon as we can.

## Leaked keys

This sample reads its API key from .NET user secrets or environment variables. If you accidentally commit or paste a key anywhere:

1. Revoke it in your provider's console right away.
2. Create a new key and set it again with `dotnet user-secrets set "CLAUDE_API_KEY" "<new-key>"`.
3. Remove it from git history if it was committed.

## Scope

This is sample code, not a supported product. Reports about the sample's handling of keys, endpoints and headers are in scope. Issues in the Anthropic SDK or in a cloud platform should go to their own maintainers.
