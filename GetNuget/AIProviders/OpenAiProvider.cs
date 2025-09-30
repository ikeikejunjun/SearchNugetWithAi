using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GetNuget
{
    public class OpenAiProvider : IAiProvider
    {
        private readonly string apiKey;
        private readonly string model;
        public OpenAiProvider(string apiKey, string model)
        {
            this.apiKey = apiKey;
            this.model = model;
        }

        public async Task<string> ExtractKeywords(string input)
        {
            Console.WriteLine("OpenAI APIを使ってキーワードを抽出しています...");
            var prompt = $"要件の内容から、NuGetパッケージの検索に有だと考えられるキーワードを英語で2つ出力してください。\nその際、下記の制約を必ず守ってください。\n制約:\n  1. 各キーワードは英語で出力してください。\n  2. キーワード以外の情報は一切含めないでください。\n  3. キーワードはスペース区切りで出力してください。\n要件: {input}";
            return await CallOpenAI(prompt);
        }

        public async Task<string> Summarize(string nugetInfo)
        {
            var prompt = $"次のNuGetパッケージ情報を、用途や特徴が分かりやすいように日本語で簡潔に要約してください。\n{nugetInfo}";
            return await CallOpenAI(prompt);
        }

        private async Task<string> CallOpenAI(string prompt)
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            var reqBody = new
            {
                model = model,
                messages = new[] {
                    new { role = "system", content = "あなたは優秀なC#エンジニアです。" },
                    new { role = "user", content = prompt }
                },
                max_tokens = 256,
                temperature = 0.2
            };
            var content = new StringContent(JsonSerializer.Serialize(reqBody), Encoding.UTF8, "application/json");
            var res = await client.PostAsync("https://api.openai.com/v1/chat/completions", content);
            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadAsStringAsync();
                throw new Exception($"OpenAI APIエラー: {res.StatusCode}\n{err}");
            }
            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var msg = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            return msg?.Trim() ?? "";
        }
    }
}
