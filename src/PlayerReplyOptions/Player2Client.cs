// Player2Client.cs: talks to the Player2 app running on your PC.
// Player2 listens on http://127.0.0.1:4315 and speaks the common "chat completions" format:
// we send a list of messages (system + user) and get the AI's answer back as text.

using System;
using System.IO;
using System.Net;
using System.Text;

namespace PlayerReplyOptions
{
    internal static class Player2Client
    {
        private const string BaseUrl = "http://127.0.0.1:4315";

        // Player2 uses this header to know which game/mod is calling (it's how mods get credit).
        private const string GameKey = "player-reply-options";

        // Sends a chat request and returns the AI's raw text answer. Throws on any error.
        // This is slow (seconds), so it must never run on the game's main thread.
        public static string Complete(string systemPrompt, string userPrompt)
        {
            string body =
                "{\"messages\":[" +
                "{\"role\":\"system\",\"content\":" + Json.Quote(systemPrompt) + "}," +
                "{\"role\":\"user\",\"content\":" + Json.Quote(userPrompt) + "}" +
                "]}";

            string response = Send("/v1/chat/completions", "POST", body, timeoutMs: 60000);

            // The answer lives at choices[0].message.content
            string content = Json.FindString(response, "content");
            if (content == null)
                throw new Exception("Player2 sent an answer we couldn't read: " + Shorten(response));
            return content;
        }

        // Player2 asks mods to ping this about once a minute while running.
        public static bool Health()
        {
            try { Send("/v1/health", "GET", null, timeoutMs: 3000); return true; }
            catch { return false; }
        }

        private static string Send(string path, string method, string body, int timeoutMs)
        {
            var request = (HttpWebRequest)WebRequest.Create(BaseUrl + path);
            request.Method = method;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            request.Accept = "application/json";
            request.Headers["player2-game-key"] = GameKey;

            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                request.ContentType = "application/json; charset=utf-8";
                request.ContentLength = bytes.Length;
                using (Stream s = request.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            }

            try
            {
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    return reader.ReadToEnd();
            }
            catch (WebException e) when (e.Response == null)
            {
                throw new Exception("Can't reach Player2. Is the Player2 app open?", e);
            }
        }

        private static string Shorten(string s) => s == null ? "" : (s.Length > 200 ? s.Substring(0, 200) + "..." : s);
    }
}
