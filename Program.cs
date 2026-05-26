using System;
using System.Windows.Forms;

namespace ObsCureLngEditor {
public static class Program {
    [STAThread]
    public static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var form = new MainForm();
        if (args.Length > 0) {
            try { form.Shown += (s, e) => form_LoadInitial(form, args[0]); } catch {}
        }
        Application.Run(form);
    }

    static void form_LoadInitial(MainForm form, string path) {
        // Use reflection to call MainForm.LoadFile - keep MainForm public methods minimal
        var m = form.GetType().GetMethod("LoadFile",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (m != null) m.Invoke(form, new object[] { path });
    }
}
}
