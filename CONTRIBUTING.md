# Contributing

Thanks for helping improve this sample. It is meant to stay small and easy to read, so changes that keep it that way are the most welcome.

## Ways to help

- Report a bug or a confusing step in the setup.
- Fix an out-of-date model name, price or SDK call.
- Add a platform note or a short example that fits the existing commands.

## Before you start

For anything larger than a small fix, open an issue first so we can agree on the approach.

## Development setup

1. Install the [.NET 11 SDK](https://dotnet.microsoft.com/download).
2. Fork and clone the repo.
3. Store your key as a user secret. Never put it in a file in the repo:
   ```powershell
   dotnet user-secrets set "CLAUDE_API_KEY" "<your-key>"
   ```
4. Build and try it:
   ```powershell
   dotnet build
   dotnet run -- check
   ```

Most commands call a paid API. Use `check` for quick verification and run the others only when your change touches them.

## Guidelines

- Keep the sample in `Program.cs` and readable top to bottom. Add a file only when it clearly helps.
- Follow the existing style: short comments that explain why, one section per command.
- Every setting must come from user secrets or environment variables. No keys, endpoints or account IDs in code.
- Handle API errors the way the existing `catch` blocks do.
- If you add or rename a command, update the usage text in `Program.cs` and the table in `README.md`.
- Keep the build free of warnings (`Nullable` is enabled).
- Do not commit `bin/`, `obj/`, secrets or personal screenshots.

## Pull requests

1. Create a branch from `main`.
2. Make one focused change per pull request.
3. Make sure `dotnet build` succeeds, and say in the description which commands you ran.
4. Describe what changed and why. Link the issue if there is one.

## Commit messages

Use a short imperative summary, for example `Fix effort table label`. Add detail in the body when the reason is not obvious.

## Conduct

Be respectful. See [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

## Security

Do not open public issues for vulnerabilities or leaked keys. See [SECURITY.md](SECURITY.md).
