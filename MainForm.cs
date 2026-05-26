// MainForm.cs - the LngStudio main window.
// A DataGridView showing all entries, with a filter box, a status bar, and
// a File menu for open/save/CSV import-export.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ObsCureLngEditor {

public class MainForm : Form {
    DataGridView grid;
    ToolStripStatusLabel statusLabel;
    ToolStripStatusLabel filterLabel;
    ToolStripTextBox filterBox;
    ToolStripComboBox encodingFilter;
    List<LngEntry> entries = new List<LngEntry>();
    string currentPath;
    bool dirty;

    // Undo/redo stacks. Each entry captures (Id, before encoding, before text)
    // for a single cell edit. Coalescing is per-cell-end (one undo per edit).
    struct EditOp { public uint Id; public LngEncoding Encoding; public string Text; }
    Stack<EditOp> undoStack = new Stack<EditOp>();
    Stack<EditOp> redoStack = new Stack<EditOp>();
    bool suppressUndo;
    ToolStripMenuItem miUndo;
    ToolStripMenuItem miRedo;

    public const string AppName = "ObsCureLngEditor";
    public const string AppVersion = "1.0";

    public MainForm() {
        Text = AppName;
        Width = 1100;
        Height = 700;
        Icon = SystemIcons.Application;
        AllowDrop = true;
        DragEnter += (s, e) => {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (s, e) => {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0) LoadFile(files[0]);
        };

        BuildMenu();
        BuildGrid();
        BuildToolbar();
        BuildStatus();
        UpdateTitle();
        DarkTheme.Apply(this);

        // Confirm before closing with unsaved changes
        FormClosing += (s, e) => {
            if (!dirty) return;
            var ans = MessageBox.Show(this,
                "There are unsaved changes. Save before closing?",
                AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (ans == DialogResult.Cancel) { e.Cancel = true; return; }
            if (ans == DialogResult.Yes) Save(false);
        };

        // Ctrl+Z / Ctrl+Y at the form level (grid swallows arrow keys but
        // these come through to the form's KeyDown via KeyPreview).
        KeyPreview = true;
        KeyDown += (s, e) => {
            if (e.Control && !e.Shift && e.KeyCode == Keys.Z) { Undo(); e.Handled = true; }
            else if (e.Control && (e.KeyCode == Keys.Y || (e.Shift && e.KeyCode == Keys.Z))) { Redo(); e.Handled = true; }
        };
    }

    void BuildMenu() {
        var ms = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&File");
        var miOpen   = new ToolStripMenuItem("&Open...",         null, (s, e) => OpenFile());
        miOpen.ShortcutKeys = Keys.Control | Keys.O;
        var miSave   = new ToolStripMenuItem("&Save",            null, (s, e) => Save(false));
        miSave.ShortcutKeys = Keys.Control | Keys.S;
        var miSaveAs = new ToolStripMenuItem("Save &As...",      null, (s, e) => Save(true));
        miSaveAs.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
        var miImport = new ToolStripMenuItem("&Import from CSV...", null, (s, e) => ImportCsv());
        var miExport = new ToolStripMenuItem("&Export to CSV...",   null, (s, e) => ExportCsv());
        var miExit   = new ToolStripMenuItem("E&xit",            null, (s, e) => Close());
        fileMenu.DropDownItems.Add(miOpen);
        fileMenu.DropDownItems.Add(miSave);
        fileMenu.DropDownItems.Add(miSaveAs);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(miImport);
        fileMenu.DropDownItems.Add(miExport);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(miExit);
        ms.Items.Add(fileMenu);

        var editMenu = new ToolStripMenuItem("&Edit");
        miUndo = new ToolStripMenuItem("&Undo", null, (s, e) => Undo());
        miUndo.ShortcutKeys = Keys.Control | Keys.Z;
        miRedo = new ToolStripMenuItem("&Redo", null, (s, e) => Redo());
        miRedo.ShortcutKeys = Keys.Control | Keys.Y;
        var miSetUtf  = new ToolStripMenuItem("Set selected to UTF-16", null, (s, e) => SetSelectedEncoding(LngEncoding.Utf16));
        var miSetWin  = new ToolStripMenuItem("Set selected to Win-1252", null, (s, e) => SetSelectedEncoding(LngEncoding.Win1252));
        editMenu.DropDownItems.Add(miUndo);
        editMenu.DropDownItems.Add(miRedo);
        editMenu.DropDownItems.Add(new ToolStripSeparator());
        editMenu.DropDownItems.Add(miSetUtf);
        editMenu.DropDownItems.Add(miSetWin);
        ms.Items.Add(editMenu);

        var helpMenu = new ToolStripMenuItem("&Help");
        var miAbout = new ToolStripMenuItem("&About", null, (s, e) =>
            MessageBox.Show(this,
                AppName + " " + AppVersion + "\n\n" +
                "Editor for .lng localized-text files used by ObsCure (2004).\n\n" +
                "Open a .lng file (e.g. _texts/en.lng), edit the Text column,\n" +
                "and save back. Or use CSV import/export to translate in\n" +
                "Excel/Google Sheets.\n\n" +
                "Encoding is auto-promoted to UTF-16 when you enter characters\n" +
                "outside Windows-1252.\n\n" +
                "By Azaam Alghamdi.\n" +
                "LNG format documented at github.com/ELPiTiFOR/ObsCureDocs",
                "About " + AppName, MessageBoxButtons.OK, MessageBoxIcon.Information));
        helpMenu.DropDownItems.Add(miAbout);
        ms.Items.Add(helpMenu);

        MainMenuStrip = ms;
        Controls.Add(ms);
    }

    void BuildToolbar() {
        var tb = new ToolStrip();
        tb.GripStyle = ToolStripGripStyle.Hidden;
        tb.Items.Add(new ToolStripLabel("Search:"));
        filterBox = new ToolStripTextBox();
        filterBox.Width = 250;
        filterBox.TextChanged += (s, e) => ApplyFilter();
        tb.Items.Add(filterBox);
        tb.Items.Add(new ToolStripSeparator());
        tb.Items.Add(new ToolStripLabel("Encoding:"));
        encodingFilter = new ToolStripComboBox();
        encodingFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        encodingFilter.Items.AddRange(new object[] { "All", "Win-1252", "UTF-16" });
        encodingFilter.SelectedIndex = 0;
        encodingFilter.SelectedIndexChanged += (s, e) => ApplyFilter();
        tb.Items.Add(encodingFilter);
        tb.Items.Add(new ToolStripSeparator());
        filterLabel = new ToolStripStatusLabel("");
        tb.Items.Add(filterLabel);
        Controls.Add(tb);
    }

    void BuildGrid() {
        grid = new DataGridView();
        grid.Dock = DockStyle.Fill;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AutoGenerateColumns = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = true;
        grid.Font = new Font("Segoe UI", 10f);

        var colId = new DataGridViewTextBoxColumn();
        colId.HeaderText = "ID";
        colId.Width = 110;
        colId.ReadOnly = true;
        colId.SortMode = DataGridViewColumnSortMode.Automatic;
        grid.Columns.Add(colId);

        var colEnc = new DataGridViewTextBoxColumn();
        colEnc.HeaderText = "Encoding";
        colEnc.Width = 80;
        colEnc.ReadOnly = true;
        grid.Columns.Add(colEnc);

        var colText = new DataGridViewTextBoxColumn();
        colText.HeaderText = "Text";
        colText.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        colText.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        grid.Columns.Add(colText);

        // Fixed row height — keep multi-line entries showing as single lines
        // with " | " as the visible line-break marker.
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        grid.RowTemplate.Height = 24;

        // Capture the BEFORE value for undo when the user starts editing
        grid.CellBeginEdit += (s, e) => {
            if (suppressUndo) return;
            if (e.ColumnIndex != 2 || e.RowIndex < 0) return;
            var row = grid.Rows[e.RowIndex];
            var entry = row.Tag as LngEntry;
            if (entry == null) return;
            undoStack.Push(new EditOp { Id = entry.Id, Encoding = entry.Encoding, Text = entry.Text });
            redoStack.Clear();
            UpdateUndoUi();
        };

        grid.CellValueChanged += (s, e) => {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == 2) {
                var row = grid.Rows[e.RowIndex];
                var entry = row.Tag as LngEntry;
                if (entry != null) {
                    entry.DisplayText = (row.Cells[2].Value ?? "").ToString();
                    // Live auto-promote: if text now needs UTF-16, flip the encoding
                    // so the user sees the change immediately (not just on save).
                    if (entry.Encoding == LngEncoding.Win1252 && NeedsUtf16(entry.Text)) {
                        entry.Encoding = LngEncoding.Utf16;
                    }
                    row.Cells[1].Value = entry.Encoding.ToString();
                    if (HasRtl(entry.Text)) row.Cells[2].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                    if (!suppressUndo) MarkDirty();
                }
            }
        };
        grid.CellEndEdit += (s, e) => { /* ensures editing flushes */ };

        Controls.Add(grid);
    }

    void BuildStatus() {
        var ss = new StatusStrip();
        statusLabel = new ToolStripStatusLabel("Ready.");
        ss.Items.Add(statusLabel);
        Controls.Add(ss);
    }

    void OpenFile() {
        using (var dlg = new OpenFileDialog()) {
            dlg.Filter = "LNG files (*.lng)|*.lng|All files (*.*)|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadFile(dlg.FileName);
        }
    }

    void LoadFile(string path) {
        try {
            entries = LngFile.Read(path);
            currentPath = path;
            dirty = false;
            RebindGrid();
            statusLabel.Text = string.Format("Loaded {0} entries from {1}", entries.Count, Path.GetFileName(path));
            UpdateTitle();
        } catch (Exception ex) {
            MessageBox.Show(this, "Failed to open file:\n\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void RebindGrid() {
        grid.SuspendLayout();
        grid.Rows.Clear();
        foreach (var e in entries) AddRow(e);
        grid.ResumeLayout();
        ApplyFilter();
    }

    void AddRow(LngEntry e) {
        int idx = grid.Rows.Add(e.IdHex, e.Encoding.ToString(), e.DisplayText);
        var row = grid.Rows[idx];
        row.Tag = e;
        // RTL hint: if any char is in Arabic/Hebrew range, set the cell's RightToLeft
        if (HasRtl(e.Text)) {
            row.Cells[2].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    static bool NeedsUtf16(string s) {
        if (s == null) return false;
        var win1252 = System.Text.Encoding.GetEncoding(1252);
        foreach (char c in s) {
            try {
                byte[] bytes = win1252.GetBytes(new char[] { c });
                if (bytes.Length == 0) return true;
                if (bytes[0] == (byte)'?' && c != '?') return true;
            } catch { return true; }
        }
        return false;
    }

    static bool HasRtl(string s) {
        if (s == null) return false;
        foreach (char c in s) {
            int cp = c;
            if ((cp >= 0x0590 && cp <= 0x08FF) ||   // Hebrew + Arabic
                (cp >= 0xFB50 && cp <= 0xFDFF) ||   // Arabic Presentation Forms-A
                (cp >= 0xFE70 && cp <= 0xFEFF))     // Arabic Presentation Forms-B
                return true;
        }
        return false;
    }

    void ApplyFilter() {
        string q = (filterBox.Text ?? "").Trim();
        int encMode = encodingFilter.SelectedIndex;   // 0=all 1=win 2=utf
        int shown = 0;
        foreach (DataGridViewRow row in grid.Rows) {
            var e = row.Tag as LngEntry;
            if (e == null) continue;
            bool visible = true;
            if (q.Length > 0) {
                bool m = e.IdHex.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                      || (e.Text != null && e.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!m) visible = false;
            }
            if (encMode == 1 && e.Encoding != LngEncoding.Win1252) visible = false;
            if (encMode == 2 && e.Encoding != LngEncoding.Utf16) visible = false;
            row.Visible = visible;
            if (visible) shown++;
        }
        filterLabel.Text = string.Format("Showing {0} / {1}", shown, entries.Count);
    }

    void Save(bool saveAs) {
        if (entries.Count == 0) {
            MessageBox.Show(this, "Nothing to save.", "LngStudio");
            return;
        }
        string path = currentPath;
        if (saveAs || path == null) {
            using (var dlg = new SaveFileDialog()) {
                dlg.Filter = "LNG files (*.lng)|*.lng|All files (*.*)|*.*";
                dlg.FileName = path != null ? Path.GetFileName(path) : "en.lng";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
        }
        try {
            LngFile.Write(path, entries);
            currentPath = path;
            dirty = false;
            statusLabel.Text = "Saved " + entries.Count + " entries to " + Path.GetFileName(path);
            UpdateTitle();
        } catch (Exception ex) {
            MessageBox.Show(this, "Failed to save:\n\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void ImportCsv() {
        if (entries.Count == 0) {
            MessageBox.Show(this, "Open a .lng file first, then import CSV to update its entries.", "LngStudio");
            return;
        }
        using (var dlg = new OpenFileDialog()) {
            dlg.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try {
                var updates = CsvIO.Import(dlg.FileName);
                int applied = 0;
                foreach (var e in entries) {
                    if (updates.ContainsKey(e.Id)) {
                        var pair = updates[e.Id];
                        e.Encoding = pair.Key;
                        e.Text = pair.Value;
                        applied++;
                    }
                }
                RebindGrid();
                MarkDirty();
                statusLabel.Text = string.Format("Applied {0} updates from CSV.", applied);
            } catch (Exception ex) {
                MessageBox.Show(this, "CSV import failed:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    void ExportCsv() {
        if (entries.Count == 0) { MessageBox.Show(this, "Nothing to export."); return; }
        using (var dlg = new SaveFileDialog()) {
            dlg.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            dlg.FileName = (currentPath != null ? Path.GetFileNameWithoutExtension(currentPath) : "lng") + ".csv";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try {
                CsvIO.Export(dlg.FileName, entries);
                statusLabel.Text = "Exported " + entries.Count + " entries to " + Path.GetFileName(dlg.FileName);
            } catch (Exception ex) {
                MessageBox.Show(this, "CSV export failed:\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    void SetSelectedEncoding(LngEncoding enc) {
        if (grid.SelectedRows.Count == 0) return;
        foreach (DataGridViewRow row in grid.SelectedRows) {
            var e = row.Tag as LngEntry;
            if (e == null) continue;
            e.Encoding = enc;
            row.Cells[1].Value = enc.ToString();
        }
        MarkDirty();
    }

    void MarkDirty() {
        dirty = true;
        UpdateTitle();
    }

    void UpdateUndoUi() {
        if (miUndo != null) miUndo.Enabled = undoStack.Count > 0;
        if (miRedo != null) miRedo.Enabled = redoStack.Count > 0;
    }

    void Undo() {
        if (undoStack.Count == 0) return;
        var op = undoStack.Pop();
        // Push current state to redo
        var current = entries.Find(x => x.Id == op.Id);
        if (current == null) return;
        redoStack.Push(new EditOp { Id = current.Id, Encoding = current.Encoding, Text = current.Text });
        // Apply
        current.Encoding = op.Encoding;
        current.Text = op.Text;
        UpdateRowFromEntry(current);
        MarkDirty();
        UpdateUndoUi();
    }

    void Redo() {
        if (redoStack.Count == 0) return;
        var op = redoStack.Pop();
        var current = entries.Find(x => x.Id == op.Id);
        if (current == null) return;
        undoStack.Push(new EditOp { Id = current.Id, Encoding = current.Encoding, Text = current.Text });
        current.Encoding = op.Encoding;
        current.Text = op.Text;
        UpdateRowFromEntry(current);
        MarkDirty();
        UpdateUndoUi();
    }

    void UpdateRowFromEntry(LngEntry entry) {
        suppressUndo = true;
        try {
            foreach (DataGridViewRow row in grid.Rows) {
                if (row.Tag == entry) {
                    row.Cells[1].Value = entry.Encoding.ToString();
                    row.Cells[2].Value = entry.DisplayText;
                    break;
                }
            }
        } finally { suppressUndo = false; }
    }

    void UpdateTitle() {
        string baseName = currentPath != null ? Path.GetFileName(currentPath) : "(no file)";
        Text = string.Format("{0} - {1}{2}", AppName, baseName, dirty ? " *" : "");
    }
}

}
