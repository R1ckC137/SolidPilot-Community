# SolidPilot Community for Windows

The panel UI is Ukrainian. Use the session launcher to try it without COM registration. The optional add-in hosts the same panel inside SOLIDWORKS. The separate MCP server exposes 47 tools to external clients.

## Install

1. Install SOLIDWORKS x64 with API interop libraries, Visual Studio 2022 Build Tools with MSBuild, NuGet and the .NET Framework 4.8 Developer Pack. The upstream target is SOLIDWORKS 2026 SP3. For MCP, install Python 3.12 x64 with pip and venv. Sign in to Codex for Windows or supply your own OpenAI API key through panel settings. Voice features require API access and may incur charges.
2. Extract the source ZIP to a stable writable folder. Close SOLIDWORKS. Run these commands from the project root in 64-bit PowerShell 5.1 or later.

```powershell
.\Install.ps1
.\Test-SolidPilot.ps1
```

Use `-SkipMcp` on the installer to omit Python and skip the test command. For custom locations, pass `-SwInterop` with the API redist directory, `-MSBuild` and `-Python` with executable paths. Package restore needs internet access. The developer switch `-ChatOnly` compiles the panel without building the required bridge.

3. Open a saved test part in SOLIDWORKS. Run `.\Start-Panel.ps1` at the same privilege level. Select **+ → Виконувати зміни** to turn editing off for the first test. Select a face and ask “Describe the selection in English. Make no changes.” Editing is enabled by default for saved models in Codex mode. Keep independent backups.
4. For automatic startup, close the panel and SOLIDWORKS. Run `.\Register-Addin.ps1` from elevated x64 PowerShell as the same user. Check **Tools → Add-Ins → SolidPilot Chat Community**. This adds a machine-wide SOLIDWORKS catalog entry with per-user COM registration and startup. Use only one panel at a time.

## Connections and data

The [README](README.md) includes a Codex TOML example. External MCP clients launch `powershell.exe -NoProfile -NonInteractive -File "C:\Tools\SolidPilot\launch.ps1"` via stdio. Substitute the actual path. The panel uses its own Codex session. If discovery fails, put the absolute path to codex.exe in `chat\bin\codex-path.txt`.

The local bridge listens on http://localhost:5000 without application authentication. Keep it private. After a request, check `Invoke-RestMethod http://localhost:5000/health`. Check `chat\bin\session.log` if the panel exits.

Requests may send document names, paths, model structure, selections, notes, chat history and attachments to your provider. Voice uses OpenAI API. Discussion mode still sends context. Codex chat can share context across documents. Use a new chat when switching between sensitive projects. The local profile stores history and notes. Only the saved API key uses Windows DPAPI. Do not publish logs, profile files, secrets or designs.

## Remove

Close the panel and SOLIDWORKS, disconnect MCP and stop the associated SolidworksExecution process. If registered, run `.\Register-Addin.ps1 -Unregister` in the original directory as administrator before removing it. Remove the MCP configuration you added and the install folder. Review the retained profile in `%LOCALAPPDATA%\SolidPilotChatCommunity` separately. Codex maintains its own history.

See [license](LICENSE) and [attribution](README.md#походження).
