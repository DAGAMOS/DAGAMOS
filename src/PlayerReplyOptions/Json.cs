// Json.cs: tiny helpers for reading and writing JSON text.
// The game's .NET version has no built-in JSON library, and the replies we read are small,
// so a few careful string helpers are enough.

using System.Collections.Generic;
using System.Text;

namespace PlayerReplyOptions
{
    internal static class Json
    {
        // Turns any text into a safe JSON string, e.g.  He said "hi"  ->  "He said \"hi\""
        public static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        // Finds the first  "key": "value"  in the text and returns value (unescaped), or null.
        public static string FindString(string json, string key)
        {
            int i = json.IndexOf("\"" + key + "\"");
            while (i >= 0)
            {
                int j = i + key.Length + 2;
                while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                if (j < json.Length && json[j] == ':')
                {
                    j++;
                    while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                    if (j < json.Length && json[j] == '"') return ReadString(json, ref j);
                }
                i = json.IndexOf("\"" + key + "\"", i + 1);
            }
            return null;
        }

        // Returns every  "key": "value"  in order. Used to pull all "text"/"tone" fields out of the options list.
        public static List<string> FindAllStrings(string json, string key)
        {
            var result = new List<string>();
            int i = 0;
            while ((i = json.IndexOf("\"" + key + "\"", i)) >= 0)
            {
                int j = i + key.Length + 2;
                while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                if (j < json.Length && json[j] == ':')
                {
                    j++;
                    while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                    if (j < json.Length && json[j] == '"') { result.Add(ReadString(json, ref j)); i = j; continue; }
                }
                i++;
            }
            return result;
        }

        // Reads a JSON string starting at the opening quote; leaves pos just after the closing quote.
        private static string ReadString(string s, ref int pos)
        {
            var sb = new StringBuilder();
            pos++; // skip opening quote
            while (pos < s.Length)
            {
                char c = s[pos++];
                if (c == '"') break;
                if (c != '\\' || pos >= s.Length) { sb.Append(c); continue; }
                char e = s[pos++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (pos + 4 <= s.Length) { sb.Append((char)System.Convert.ToInt32(s.Substring(pos, 4), 16)); pos += 4; }
                        break;
                    default: sb.Append(e); break; // \" \\ \/
                }
            }
            return sb.ToString();
        }
    }
}
