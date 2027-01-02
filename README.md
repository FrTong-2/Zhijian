# Zhijian · 纸间 · 紙間

[简体中文](docs/zh-CN.md) · [日本語](docs/ja.md) · **English** · [MIT License](LICENSE)

A Windows corkboard for arranging sticky notes and connecting ideas with red thread. Each project has its own board. Switch projects and the whole board slides across, notes and all.

**[Download Zhijian.exe](https://github.com/FrTong-2/Zhijian/releases/latest/download/Zhijian.exe)** · [Releases](https://github.com/FrTong-2/Zhijian/releases)

Run the single executable on Windows with .NET Framework 4.8. No installer or account is required. The globe in the top-right switches between English, Japanese and Simplified Chinese. Your choice is saved without translating your notes.

![A board with three sticky notes connected by red thread](docs/en.png)

**Try a story board.** Give each character a note, use another color for clues and pin a red thread from each clue to the person who found it. Create a second board for the next chapter with Ctrl+N.

## Using the board

| Action | How |
| --- | --- |
| Add a note | Drag a sheet from the left stack, double-click the board or press Ctrl+T. |
| Write | Double-click a note. Click outside or press Ctrl+Enter to finish. |
| Arrange | Drag a note freely. Pull its bottom-right corner to resize it. Right-click to change color. |
| Connect ideas | Drag a red pin onto another note. Repeat to unlink, or right-click the thread. |
| Delete | Drag to Trash. Only the attached threads go with it. Ctrl+Z restores the note and its threads. |
| Explore | Drag empty space to pan. Scroll to zoom. Ctrl+0 fits the board. |
| Manage projects | Ctrl+N creates a board. Ctrl+Tab switches boards. Use the size button for fixed dimensions or automatic expansion. |

Use the speaker to mute the short sound effects. Press F1 for help.

## Local data

Zhijian saves notes and preferences in `%LOCALAPPDATA%\ZhijianNotes\boards.json` and keeps a previous copy in `boards.json.bak`. Files are plain text. To transfer your boards, close the app and copy the folder. The app does not sync data or contact a server.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run these commands in PowerShell from the repository root.

```powershell
.\build.ps1
.\build.ps1 -Test
```

The build uses the .NET Framework C# compiler and embeds the assets into `Zhijian.exe`. Tests render to `.work` using isolated sample data. The optional `tools/materials.py` regenerates the textures and icon with NumPy and Pillow. The three short sound effects were edited from a Sound-generated recording.
