# Skyline (Avalonia) and the AI Connector on Linux

Preview builds of the Avalonia port of Skyline, from the ProteoWizard branch
`Skyline/work/20261206_maui_msconvertgui_seems`, version 26.1.2.340.

| File | What it is |
|------|------------|
| `SkylineAvalonia-net10-portable.tar.gz` | Avalonia Skyline, framework-dependent: runs on Linux, macOS and Windows with the .NET 10 runtime installed |
| `SkylineAiConnector.zip` | The AI Connector external tool, installed into Skyline from Tools > Install Tool from File |

Of the vendor SDKs, the tarball carries only Thermo's RawFileReader (ThermoFisher.CommonCore), so it
imports Thermo .raw files; the other vendors' readers are stripped.

## Run

```bash
tar -xzf SkylineAvalonia-net10-portable.tar.gz
SkylineAvalonia/skyline.sh /path/to/document.sky
```

Avalonia needs the X11 session libraries (`libice6`, `libsm6`), which a desktop distribution has.

## Connect an AI client

1. Tools > Install Tool from File, choose `SkylineAiConnector.zip`.
2. Tools > AI Connector. It shows "Connected to Skyline" and copies the MCP server to `~/.skyline-mcp/server/`.
3. Click Setup and check the client to register Skyline with. Claude Code is detected by `~/.claude.json`,
   which running `claude` once creates.
