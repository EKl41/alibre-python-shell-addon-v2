# Alibre Python Shell Add-on V2

An interactive IronPython shell and script editor that runs inside Alibre Design, giving direct access to the live modeling session through the AlibreX and AlibreScript APIs.

## Features
- Interactive IronPython 2.7 console (REPL) for running code against the active Alibre session in real time.
- Split-pane window: an AvalonEdit script editor on top and a live Python console below, separated by a draggable splitter.
- Run an entire script or just the selected text from the editor with the Run button or F5.
- The current Alibre session is exposed to the console as the `cs` variable, with the AlibreScript API preloaded at startup.
- Code completion with a side completion list and Tab-key insertion/cycling, plus Python syntax highlighting.
- Editor toolbar for open, save, undo, redo, cut, copy, paste, word wrap, line numbers, and end-of-line markers; the console has a Clear action.
- Dark themed UI, including a dark title bar on Windows 10 and later.
- Available in Part, Assembly, and Drawing sessions.

## Requirements
- Alibre Design (built and referenced against version 29.0.0.29060).
- .NET Framework 4.8.1 (x64).
- IronPython 2.7.10.

## Installation
1. Build `source/AlibrePythonShellAddonV2.sln` in Release configuration.
2. Copy the build output, the `AlibrePythonShellAddonV2.adc` manifest, and the bundled Python files (`IronPythonConsole.py`, `AlibrePython/`) into an Alibre Design add-ons folder.
3. The `.adc` manifest registers the add-on (loaded at startup) and adds an "Alibre Python Shell Addon V2" menu entry.
4. Restart Alibre Design so the add-on is loaded.

## Usage
1. Open a Part, Assembly, or Drawing in Alibre Design.
2. Launch the add-on from its "Alibre Python Shell Addon V2" menu entry to open the shell window.
3. Type Python in the lower console and press Enter to execute it interactively, or write a script in the upper editor and press F5 (or Run) to execute all of it or just the current selection.
4. Use the `cs` variable to interact with the current session, and the AlibreScript API for modeling operations.

## License
See [LICENSE](../LICENSE).
