# ObsCureLngEditor

A standalone editor for `.lng` localized-text files used by **ObsCure**
(2004) - the bitmap-font horror game by Hydravision Entertainment.

Open any `.lng` file, edit the text in a table, hit save. Or round-trip
through CSV to translate the game in Excel / Google Sheets.

![screenshot](screenshot.png)


## Features

- **Open and save** `.lng` files in their native binary format - byte-perfect
  round-trip on unchanged entries
- **Handles both encodings** the engine supports - Windows-1252 and UTF-16 LE
- **Auto-promotes to UTF-16** the moment you type a character that doesn't
  fit in Windows-1252 (e.g. Arabic, Cyrillic, CJK, smart quotes) - no manual
  encoding flag to flip
- **RTL-aware** - Arabic / Hebrew text right-aligns automatically
- **Search** by ID or text content
- **Filter** by encoding (show only UTF-16 entries, etc.)
- **CSV import / export** - translate in your favourite spreadsheet then
  push the result back into the `.lng`
- **Undo / Redo** with `Ctrl+Z` / `Ctrl+Y`
- **Dark theme** because translation work is long-reading work
- **Single-file 32 KB EXE** - no installer, no dependencies beyond .NET
  Framework 4 (which ships with Windows)


## Download

Grab `ObsCureLngEditor.exe` from the
[Releases page](../../releases). Double-click to run.


## Quick start

1. Find the `.lng` file you want to edit. For ObsCure on Steam, after
   extracting `datapack.hvp`, it's at `_texts/en.lng` (or `fr.lng`,
   `de.lng`, etc.).
2. Open `ObsCureLngEditor.exe` and drag your `.lng` onto the window
   (or use **File - Open**).
3. Click any cell in the **Text** column to edit. Press **Enter** to
   commit, **Esc** to cancel.
4. **File - Save** (or **Save As** to keep the original untouched).
5. Repack your modified `.lng` into the game's `.hvp` archive with
   any HVP tool (e.g.
   [obscure-hvp](https://github.com/YouKnow-sys/obscure-hvp) or
   [HVFilePacker](https://obscurefans.com/tools.php)), or place it in
   a loose `data/` folder if your install is set up for loose-file
   override.


## CSV workflow (for big translations)

If you're translating a whole language, editing thousands of strings
in a table is faster than clicking through a grid:

1. **File - Export to CSV** - dump all entries to a `.csv`
2. Open the CSV in Excel / LibreOffice / Google Sheets and translate
   the **Text** column
3. **File - Import from CSV** in ObsCureLngEditor - your translations
   overwrite the loaded `.lng`'s text by matching ID
4. **File - Save** - write the patched `.lng` back

Line breaks inside text are shown as ` | ` in the grid and the CSV
(same convention as several other ObsCure modding workflows). When
you save, ` | ` is converted back to real newlines that the engine
reads.


## Building from source

The whole project is five C# files. To rebuild:

```
csc.exe /target:winexe /out:ObsCureLngEditor.exe ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  Program.cs MainForm.cs LngFile.cs CsvIO.cs DarkTheme.cs
```

`csc.exe` ships with the .NET Framework. It lives at:

```
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
```

No external dependencies, no NuGet, no Visual Studio required.


## The `.lng` format

Documented at the
[ObsCureDocs site](https://elpitifor.github.io/ObsCureDocs/formats/#lng-obscure)
- a community wiki for the ObsCure file formats.

In short, each entry has a 32-bit ID, a payload size, and one of two
encodings:

- `0x00`: Windows-1252, null-terminated
- `0x01`: UTF-16 LE (preceded by a `0x1C` marker byte), null-terminated

This editor handles both transparently.


## Credits

- ObsCureLngEditor by **Azaam Alghamdi**
- `.lng` format reverse-engineered while building an Arabic translation
  mod for the original ObsCure
- Builds on community work documented at
  [ObsCureDocs](https://github.com/ELPiTiFOR/ObsCureDocs)
- Thanks to the ObsCure modding community at
  [obscurefans.com](https://obscurefans.com)


## License

MIT - see [LICENSE](LICENSE).
