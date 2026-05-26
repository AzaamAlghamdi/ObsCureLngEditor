// CsvIO.cs - simple CSV import/export for LNG entries.
// Columns: ID, Encoding, Text
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsCureLngEditor {
public static class CsvIO {
    public static void Export(string path, List<LngEntry> entries) {
        var sb = new StringBuilder();
        sb.AppendLine("ID,Encoding,Text");
        foreach (var e in entries) {
            sb.Append(e.IdHex);
            sb.Append(",");
            sb.Append(e.Encoding == LngEncoding.Utf16 ? "UTF16" : "WIN1252");
            sb.Append(",");
            sb.Append(Quote(e.DisplayText));   // newlines become " | "
            sb.Append("\r\n");
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    static string Quote(string s) {
        if (s == null) return "";
        bool needs = s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
        if (!needs) return s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    // Import returns a dict of ID -> (encoding, text). Caller decides how to
    // apply (overwrite existing, etc.).
    public static Dictionary<uint, KeyValuePair<LngEncoding, string>> Import(string path) {
        var result = new Dictionary<uint, KeyValuePair<LngEncoding, string>>();
        string raw = File.ReadAllText(path, Encoding.UTF8);
        var rows = ParseCsv(raw);
        // skip header row
        for (int r = 1; r < rows.Count; r++) {
            var row = rows[r];
            if (row.Count < 3) continue;
            if (string.IsNullOrEmpty(row[0])) continue;
            string idStr = row[0].Trim();
            if (!idStr.StartsWith("0x") && !idStr.StartsWith("0X")) continue;
            uint id;
            if (!uint.TryParse(idStr.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out id)) continue;
            string encStr = row[1].Trim().ToUpperInvariant();
            LngEncoding enc = (encStr == "UTF16") ? LngEncoding.Utf16 : LngEncoding.Win1252;
            string text = LngEntry.FromDisplay(row[2] ?? "");   // " | " back to "\n"
            result[id] = new KeyValuePair<LngEncoding, string>(enc, text);
        }
        return result;
    }

    static List<List<string>> ParseCsv(string raw) {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cur = new StringBuilder();
        bool inQ = false;
        int i = 0;
        while (i < raw.Length) {
            char c = raw[i];
            if (inQ) {
                if (c == '"') {
                    if (i + 1 < raw.Length && raw[i + 1] == '"') { cur.Append('"'); i += 2; continue; }
                    inQ = false; i++; continue;
                }
                cur.Append(c); i++; continue;
            }
            if (c == '"') { inQ = true; i++; continue; }
            if (c == ',') { row.Add(cur.ToString()); cur.Clear(); i++; continue; }
            if (c == '\r') {
                if (i + 1 < raw.Length && raw[i + 1] == '\n') i += 2; else i++;
                row.Add(cur.ToString()); cur.Clear();
                rows.Add(row); row = new List<string>();
                continue;
            }
            if (c == '\n') {
                row.Add(cur.ToString()); cur.Clear();
                rows.Add(row); row = new List<string>();
                i++; continue;
            }
            cur.Append(c); i++;
        }
        if (cur.Length > 0 || row.Count > 0) { row.Add(cur.ToString()); rows.Add(row); }
        return rows;
    }
}
}
