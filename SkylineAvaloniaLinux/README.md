# Skyline (Avalonia) and the AI Connector on Linux

Preview builds of the Avalonia port of Skyline, from the ProteoWizard branch
`Skyline/work/20261206_maui_msconvertgui_seems`, version 26.1.2.341.

| File | What it is |
|------|------------|
| `SkylineAvalonia-net10-app.tar.gz` | Avalonia Skyline itself, framework-dependent: runs on Linux, macOS and Windows with the .NET 10 runtime installed. Small, and updated with every build |
| `SkylineAvalonia-net10-deps-<id>.tar.gz` | The third-party libraries and native runtimes Skyline needs. Its `<id>` changes only when a dependency does, so most updates need only the app tarball |
| `SkylineAiConnector.zip` | The AI Connector external tool, installed into Skyline from Tools > Install Tool from File |

## What's new in this build (commit 3039ab3599)

* Documents can be changed and saved: File > New, Save and Save As, and Edit > Undo and Redo. The title
  marks unsaved changes, and closing offers to save them.
* The AI Connector can:
  * run SkylineCmd arguments on the open document (`run_command`), so `save_document`, `new_document`,
    `import_fasta` and the other command wrappers work, and walk the undo history
  * drive dialogs by their visible labels: `get_controls`, `click_form_button`, `set_form_value`,
    `get_form_value` and the dismiss tools, including Skyline's save-changes prompt
  * open a form's drop-down menu, such as the Live Reports Edit, Copy and Delete Report menu
  * import properties (`import_properties`) and paste FASTA or small molecule transition lists as text

Earlier: most of Skyline's graphs from the View menu (Chromatogram, Retention Times, Peak Areas, Mass
Errors, Library Match, Calibration Curve, Detections), drawn with ScottPlot, which SeeMS shares, with
Skyline's right-click options, kept between sessions. The AI Connector can click the main menu and graphs,
zoom graphs, and read graph data and images of graphs and forms. With "Configure Skyline to connect at
startup" checked, Skyline connects to the AI client at startup.

Of the vendor SDKs, the deps tarball carries only Thermo's RawFileReader (ThermoFisher.CommonCore), so
Skyline imports Thermo .raw files; the other vendors' readers are stripped.

## Run

Extract both tarballs into the same folder. They make one `SkylineAvalonia` folder.

```bash
tar -xzf SkylineAvalonia-net10-deps-*.tar.gz
tar -xzf SkylineAvalonia-net10-app.tar.gz
SkylineAvalonia/skyline.sh /path/to/document.sky
```

To update, extract the new app tarball over the folder. If it needs other dependencies, `skyline.sh`
says which deps tarball to extract, instead of starting.

Avalonia needs the X11 session libraries (`libice6`, `libsm6`), which a desktop distribution has.

## Connect an AI client

1. Tools > Install Tool from File, choose `SkylineAiConnector.zip`.
2. Tools > AI Connector. It shows "Connected to Skyline" and copies the MCP server to `~/.skyline-mcp/server/`.
3. Click Setup and check the client to register Skyline with. Claude Code is detected by `~/.claude.json`,
   which running `claude` once creates.
