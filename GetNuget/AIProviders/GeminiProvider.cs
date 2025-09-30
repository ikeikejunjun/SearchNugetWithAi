using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GetNuget
{
    public class GeminiProvider : IAiProvider
    {
        private readonly string apiKey;
        private readonly string model;
        //private readonly string model = "gemini-2.0-flash-lite";
        //private readonly string model = "gemini-2.5-pro";

        public GeminiProvider(string apiKey, string model)
        {
            this.apiKey = apiKey;
            this.model = model;
        }

        public async Task<string> ExtractKeywords(string input)
        {
            Console.WriteLine("Gemini APIを使ってキーワードを抽出しています...");
            var prompt = $"要件の内容から、NuGetパッケージの検索に有効だと考えられるキーワードを英語で2つ出力してください。\nその際、下記の制約を必ず守ってください。\n制約:\n  1. 各キーワードは英語で出力してください。\n  2. キーワード以外の情報は一切含めないでください。\n  3. キーワードはスペース区切りで出力してください。\n要件: {input}";
            return await CallGemini(prompt);
        }

        public async Task<string> Summarize(string nugetInfo)
        {
            var prompt = $"次のNuGetパッケージ情報を、用途や特徴が分かりやすいように日本語で簡潔に要約してください。\n{nugetInfo}";
            return await CallGemini(prompt);
        }

        private async Task<string> CallGemini(string prompt)
        {
            using var client = new HttpClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
            var reqBody = new
            {
                contents = new[] {
                    new {
                        parts = new[] { new { text = prompt } }
                    }
                }
            };
            var content = new StringContent(JsonSerializer.Serialize(reqBody), Encoding.UTF8, "application/json");
            var res = await client.PostAsync(url, content);
            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadAsStringAsync();
                throw new Exception($"Gemini APIエラー: {res.StatusCode}\n{err}");
            }
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return "";
            var msg = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            return msg?.Trim() ?? "";
        }
    }
}
