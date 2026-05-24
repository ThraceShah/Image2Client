# Image2Client

OpenAI-compatible image generation desktop client built with C#/.NET 10, Native AOT, Avalonia, and `Avalonia.Markup.Declarative`.

## Features

- OpenAI-compatible `baseUrl` and API key groups.
- Refresh models from `/v1/models`; shows `gpt-image*` models by default, with an option to show all models.
- Image size choices include `auto`, `1024x1024`, `1024x1536`, `1536x1024`, plus custom sizes.
- Quality choices: auto, low, medium, high.
- Text-to-image and image-to-image through `/v1/images/generations` and `/v1/images/edits`.
- Up to 16 reference images for GPT image models; DALL-E 2 is limited to 1.
- Generated image preview and save dialog.
- Persistent settings, last image folder, close-to-tray default, and single-instance default.
- API keys are stored in the JSON config as plaintext.

## Build

```bash
dotnet restore Image2Client.slnx
dotnet build Image2Client.slnx
dotnet test Image2Client.slnx
```

Run locally:

```bash
dotnet run --project src/Image2Client.App/Image2Client.App.csproj
```

Publish Native AOT:

```bash
scripts/publish.sh osx-arm64
scripts/publish.sh linux-x64
scripts/publish.sh win-x64
```

Windows remote build:

```bash
scripts/windows-remote-build.sh win-x64
```

The remote Windows machine must have .NET SDK 10 and WiX CLI on `PATH`.

Local Windows MSI build:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-windows-msi.ps1 -Rid win-x64
```
