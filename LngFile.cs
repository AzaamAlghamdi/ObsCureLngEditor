// LngFile.cs
// Reader/writer for the .lng localized-text format used by ObsCure (2004).
//
// Format (everything's headers are MSB; UTF-16 string payloads are LSB):
//   +0  u32  padding (usually zero)
//   +4  u32  entry count
//   +8  ... entries
//
// Each entry:
//   u32 ID (BE)
//   u32 payload size in bytes (BE)
//   u8  encoding flag:  0x00 = Windows-1252, 0x01 = UTF-16 LE
//   ...string bytes...
//     for 0x00: null-terminated Win-1252 bytes
//     for 0x01: marker 0x1C, then null-terminated (0x00 0x00) UTF-16 LE

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ObsCureLngEditor {

public enum LngEncoding {
    Win1252 = 0x00,
    Utf16   = 0x01
}

public class LngEntry {
    public uint Id;
    public LngEncoding Encoding;
    public string Text = "";
    public byte[] OriginalRawBytes;   // payload bytes as loaded (excluding ID+Size header)

    public string IdHex { get { return "0x" + Id.ToString("X8"); } }

    // Display form replaces newlines with " | " so cells stay single-line in
    // the grid and in CSV editors. Storage uses real newlines, which is what
    // the engine writes into LNG bytes.
    public const string LineBreakDisplay = " | ";

    public string DisplayText {
        get { return ToDisplay(Text); }
        set { Text = FromDisplay(value); }
    }

    public static string ToDisplay(string raw) {
        if (string.IsNullOrEmpty(raw)) return raw ?? "";
        return raw.Replace("\r\n", LineBreakDisplay).Replace("\n", LineBreakDisplay).Replace("\r", LineBreakDisplay);
    }
    public static string FromDisplay(string disp) {
        if (string.IsNullOrEmpty(disp)) return disp ?? "";
        return disp.Replace(LineBreakDisplay, "\n");
    }
}

public static class LngFile {
    static readonly Encoding Win1252 = Encoding.GetEncoding(1252);

    public static List<LngEntry> Read(string path) {
        byte[] data = File.ReadAllBytes(path);
        return Parse(data);
    }

    public static List<LngEntry> Parse(byte[] data) {
        var entries = new List<LngEntry>();
        if (data.Length < 8) return entries;
        // bytes 0..3 padding, 4..7 entry count
        // The "entry count" field is mostly informational; the real bound
        // is the file length. We walk by length and stop on any malformed
        // entry. This matches how the engine reads the file.
        int walk = 8;
        while (walk + 8 < data.Length) {
            uint id  = BE32(data, walk);
            uint len = BE32(data, walk + 4);
            if (len > 8192 || walk + 8 + (int)len > data.Length) break;
            if (len < 2) {
                walk += 8 + (int)len;
                continue;
            }
            byte[] payload = new byte[len];
            Array.Copy(data, walk + 8, payload, 0, (int)len);
            var entry = new LngEntry {
                Id = id,
                OriginalRawBytes = payload,
            };
            DecodePayload(entry, payload);
            entries.Add(entry);
            walk += 8 + (int)len;
        }
        return entries;
    }

    static void DecodePayload(LngEntry entry, byte[] payload) {
        if (payload.Length < 1) {
            entry.Encoding = LngEncoding.Win1252;
            entry.Text = "";
            return;
        }
        byte flag = payload[0];
        if (flag == 0x00) {
            entry.Encoding = LngEncoding.Win1252;
            // payload[1..] is Win-1252, null-terminated
            int end = 1;
            while (end < payload.Length && payload[end] != 0) end++;
            entry.Text = Win1252.GetString(payload, 1, end - 1);
        } else if (flag == 0x01) {
            entry.Encoding = LngEncoding.Utf16;
            // payload[1] should be 0x1C marker, payload[2..] is UTF-16 LE
            int start = 2;
            if (payload.Length < 2) { entry.Text = ""; return; }
            var sb = new StringBuilder();
            for (int pos = start; pos < payload.Length - 1; pos += 2) {
                int cp = payload[pos] | (payload[pos + 1] << 8);
                if (cp == 0) break;
                sb.Append((char)cp);
            }
            entry.Text = sb.ToString();
        } else {
            // Unknown flag; treat as raw Win-1252 from offset 0
            entry.Encoding = LngEncoding.Win1252;
            int end = 0;
            while (end < payload.Length && payload[end] != 0) end++;
            entry.Text = Win1252.GetString(payload, 0, end);
        }
    }

    public static void Write(string path, List<LngEntry> entries) {
        using (var ms = new MemoryStream()) {
            // 4 bytes padding + 4 bytes entry count
            WriteBE32(ms, 0);
            WriteBE32(ms, (uint)entries.Count);
            foreach (var e in entries) {
                byte[] payload = EncodePayload(e);
                WriteBE32(ms, e.Id);
                WriteBE32(ms, (uint)payload.Length);
                ms.Write(payload, 0, payload.Length);
            }
            File.WriteAllBytes(path, ms.ToArray());
        }
    }

    public static byte[] EncodePayload(LngEntry entry) {
        // Auto-promote to UTF-16 if the text contains any non-Win1252 char.
        // This protects users who edit a Win-1252 row and paste Arabic into it.
        bool needsUtf16 = false;
        foreach (char c in entry.Text) {
            try {
                byte[] test = Win1252.GetBytes(new char[] { c });
                if (test.Length == 0) { needsUtf16 = true; break; }
                if (test[0] == (byte)'?' && c != '?') { needsUtf16 = true; break; }
            } catch { needsUtf16 = true; break; }
        }
        if (needsUtf16 && entry.Encoding == LngEncoding.Win1252) entry.Encoding = LngEncoding.Utf16;

        using (var ms = new MemoryStream()) {
            if (entry.Encoding == LngEncoding.Win1252) {
                ms.WriteByte(0x00);
                byte[] b = Win1252.GetBytes(entry.Text);
                ms.Write(b, 0, b.Length);
                ms.WriteByte(0x00);
            } else {
                ms.WriteByte(0x01);
                ms.WriteByte(0x1C);
                foreach (char c in entry.Text) {
                    int cp = (int)c;
                    ms.WriteByte((byte)(cp & 0xFF));
                    ms.WriteByte((byte)((cp >> 8) & 0xFF));
                }
                ms.WriteByte(0x00); ms.WriteByte(0x00);
            }
            return ms.ToArray();
        }
    }

    static uint BE32(byte[] b, int o) {
        return ((uint)b[o] << 24) | ((uint)b[o+1] << 16) | ((uint)b[o+2] << 8) | (uint)b[o+3];
    }
    static void WriteBE32(Stream s, uint v) {
        s.WriteByte((byte)((v >> 24) & 0xFF));
        s.WriteByte((byte)((v >> 16) & 0xFF));
        s.WriteByte((byte)((v >>  8) & 0xFF));
        s.WriteByte((byte)( v        & 0xFF));
    }
}

} // namespace
