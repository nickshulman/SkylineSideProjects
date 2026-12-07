# Skyline (Avalonia) and the AI Connector on Linux

Preview builds of the Avalonia port of Skyline, from the ProteoWizard branch
`Skyline/work/20261206_maui_msconvertgui_seems`, version 26.1.2.340.

| File | What it is |
|------|------------|
| `SkylineAvalonia-net10-portable.tar.gz` | Avalonia Skyline, framework-dependent: runs on Linux, macOS and Windows with the .NET 10 runtime installed |
| `SkylineAiConnector.zip` | The AI Connector external tool, installed into Skyline from Tools > Install Tool from File |

## What's new in this build (commit 9e13cd0872)

* Most of Skyline's graphs, from the View menu:
  * Chromatogram
  * Retention Times: Replicate Comparison, Score To Run, Run To Run, Scheduling
  * Peak Areas: Replicate and Peptide Comparison, CV Histogram and 2D Histogram, Relative Abundance
  * Mass Errors: Replicate and Peptide Comparison, Histogram, 2D Histogram
  * Library Match, Calibration Curve and Detections
* Graph right-click menus carry Skyline's options:
  * Normalized To (including Maximum and Total), Transitions, Log Scale, Legend
  * Group By, Order, CV Values, Scope
  * the library bar and dot product (as labels or a line) on Peak Areas
  * Value (Retention Time, FWHM, FWB) on Retention Times
* Graph options are kept between sessions.
* The AI Connector can click graphs, zoom them and take images of forms.
* The Targets tree is a virtualized list, and large documents no longer freeze the window after opening.

Earlier: the Peak Areas graph, drawn with ScottPlot, which SeeMS shares, with drag to zoom, Ctrl+drag to
pan, mouse wheel to zoom, middle-click to undo a zoom, and double-click to show all. The AI Connector can
click the main menu (`click_main_menu_item`) and read graph data and images. With "Configure Skyline to
connect at startup" checked, Skyline connects to the AI client at startup.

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
