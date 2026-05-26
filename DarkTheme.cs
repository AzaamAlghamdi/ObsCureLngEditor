// DarkTheme.cs - VS Code-inspired dark colour scheme for all WinForms controls
// used by LngStudio.

using System.Drawing;
using System.Windows.Forms;

namespace ObsCureLngEditor {

public static class DarkTheme {
    // Palette
    public static readonly Color Background     = Color.FromArgb(0x1E, 0x1E, 0x1E);
    public static readonly Color BackgroundAlt  = Color.FromArgb(0x25, 0x25, 0x26);
    public static readonly Color BackgroundHi   = Color.FromArgb(0x2D, 0x2D, 0x30);
    public static readonly Color Border         = Color.FromArgb(0x3E, 0x3E, 0x42);
    public static readonly Color Foreground     = Color.FromArgb(0xD4, 0xD4, 0xD4);
    public static readonly Color ForegroundDim  = Color.FromArgb(0x85, 0x85, 0x85);
    public static readonly Color Selection      = Color.FromArgb(0x09, 0x47, 0x71);
    public static readonly Color SelectionHi    = Color.FromArgb(0x0A, 0x5A, 0x95);
    public static readonly Color GridRowAlt     = Color.FromArgb(0x23, 0x23, 0x23);
    public static readonly Color GridGrid       = Color.FromArgb(0x33, 0x33, 0x33);

    public static void Apply(Form form) {
        form.BackColor = Background;
        form.ForeColor = Foreground;
        ApplyToControls(form);
    }

    static void ApplyToControls(Control parent) {
        foreach (Control c in parent.Controls) {
            ApplyToControl(c);
            if (c.HasChildren) ApplyToControls(c);
        }
    }

    static void ApplyToControl(Control c) {
        if (c is MenuStrip) {
            var ms = (MenuStrip)c;
            ms.BackColor = BackgroundHi;
            ms.ForeColor = Foreground;
            ms.Renderer = new DarkMenuRenderer();
            return;
        }
        if (c is ToolStrip) {
            var ts = (ToolStrip)c;
            ts.BackColor = BackgroundAlt;
            ts.ForeColor = Foreground;
            ts.Renderer = new DarkMenuRenderer();
            foreach (ToolStripItem item in ts.Items) ApplyToToolStripItem(item);
            return;
        }
        if (c is StatusStrip) {
            var ss = (StatusStrip)c;
            ss.BackColor = BackgroundAlt;
            ss.ForeColor = ForegroundDim;
            ss.Renderer = new DarkMenuRenderer();
            return;
        }
        if (c is DataGridView) {
            StyleGrid((DataGridView)c);
            return;
        }
        if (c is TextBox) {
            c.BackColor = BackgroundHi;
            c.ForeColor = Foreground;
            ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        if (c is ComboBox) {
            c.BackColor = BackgroundHi;
            c.ForeColor = Foreground;
            return;
        }
        // Generic
        c.BackColor = Background;
        c.ForeColor = Foreground;
    }

    static void ApplyToToolStripItem(ToolStripItem item) {
        item.BackColor = BackgroundAlt;
        item.ForeColor = Foreground;
        if (item is ToolStripTextBox) {
            var tb = ((ToolStripTextBox)item).TextBox;
            tb.BackColor = BackgroundHi;
            tb.ForeColor = Foreground;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }
        if (item is ToolStripComboBox) {
            var cb = ((ToolStripComboBox)item).ComboBox;
            cb.BackColor = BackgroundHi;
            cb.ForeColor = Foreground;
            cb.FlatStyle = FlatStyle.Flat;
        }
    }

    static void StyleGrid(DataGridView g) {
        g.BackgroundColor = Background;
        g.GridColor = GridGrid;
        g.BorderStyle = BorderStyle.None;
        g.EnableHeadersVisualStyles = false;

        g.DefaultCellStyle.BackColor = Background;
        g.DefaultCellStyle.ForeColor = Foreground;
        g.DefaultCellStyle.SelectionBackColor = Selection;
        g.DefaultCellStyle.SelectionForeColor = Color.White;

        g.AlternatingRowsDefaultCellStyle.BackColor = GridRowAlt;
        g.AlternatingRowsDefaultCellStyle.ForeColor = Foreground;
        g.AlternatingRowsDefaultCellStyle.SelectionBackColor = Selection;
        g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

        g.ColumnHeadersDefaultCellStyle.BackColor = BackgroundHi;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Foreground;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = BackgroundHi;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Foreground;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        g.ColumnHeadersHeight = 28;

        g.RowsDefaultCellStyle.BackColor = Background;
        g.RowsDefaultCellStyle.ForeColor = Foreground;

        // Make cell editing visible against dark background
        g.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        g.CellPainting += (s, e) => {
            // Optional: subtle row hover effect could go here
        };
        g.EditingControlShowing += (s, e) => {
            if (e.Control is TextBox) {
                var tb = (TextBox)e.Control;
                tb.BackColor = BackgroundHi;
                tb.ForeColor = Color.White;
            }
        };
    }
}

// Custom renderer that draws menus and toolstrips in dark colors instead of
// the Windows default light grey.
public class DarkMenuRenderer : ToolStripProfessionalRenderer {
    public DarkMenuRenderer() : base(new DarkColorTable()) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
        e.TextColor = e.Item.Enabled ? DarkTheme.Foreground : DarkTheme.ForegroundDim;
        base.OnRenderItemText(e);
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
        e.ArrowColor = DarkTheme.Foreground;
        base.OnRenderArrow(e);
    }
}

public class DarkColorTable : ProfessionalColorTable {
    public override Color MenuItemSelected            { get { return DarkTheme.SelectionHi; } }
    public override Color MenuItemSelectedGradientBegin { get { return DarkTheme.SelectionHi; } }
    public override Color MenuItemSelectedGradientEnd   { get { return DarkTheme.SelectionHi; } }
    public override Color MenuItemPressedGradientBegin  { get { return DarkTheme.Selection; } }
    public override Color MenuItemPressedGradientEnd    { get { return DarkTheme.Selection; } }
    public override Color MenuItemBorder              { get { return DarkTheme.Border; } }
    public override Color MenuBorder                  { get { return DarkTheme.Border; } }
    public override Color ToolStripDropDownBackground { get { return DarkTheme.BackgroundHi; } }
    public override Color ImageMarginGradientBegin    { get { return DarkTheme.BackgroundHi; } }
    public override Color ImageMarginGradientMiddle   { get { return DarkTheme.BackgroundHi; } }
    public override Color ImageMarginGradientEnd      { get { return DarkTheme.BackgroundHi; } }
    public override Color MenuStripGradientBegin      { get { return DarkTheme.BackgroundHi; } }
    public override Color MenuStripGradientEnd        { get { return DarkTheme.BackgroundHi; } }
    public override Color ToolStripGradientBegin      { get { return DarkTheme.BackgroundAlt; } }
    public override Color ToolStripGradientMiddle     { get { return DarkTheme.BackgroundAlt; } }
    public override Color ToolStripGradientEnd        { get { return DarkTheme.BackgroundAlt; } }
    public override Color StatusStripGradientBegin    { get { return DarkTheme.BackgroundAlt; } }
    public override Color StatusStripGradientEnd      { get { return DarkTheme.BackgroundAlt; } }
    public override Color ButtonSelectedHighlight     { get { return DarkTheme.SelectionHi; } }
    public override Color ButtonSelectedGradientBegin { get { return DarkTheme.SelectionHi; } }
    public override Color ButtonSelectedGradientMiddle { get { return DarkTheme.SelectionHi; } }
    public override Color ButtonSelectedGradientEnd   { get { return DarkTheme.SelectionHi; } }
    public override Color SeparatorDark               { get { return DarkTheme.Border; } }
    public override Color SeparatorLight              { get { return DarkTheme.Border; } }
}

}
