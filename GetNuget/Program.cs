using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json.Nodes;

namespace GetNuget
{
    class Program
    {
        static AiProviderType providerType = AiProviderType.Gemini;
        static string openAiApiKey = "";
        static string openAiModel = "gpt-3.5-turbo";
        static string geminiApiKey = "";

        static async Task Main(string[] args)
        {
            LoadConfig();
            string userInput = "";
            // まずコマンドライン引数を優先
            if (args.Length > 0)
            {
                userInput = string.Join(" ", args);
            }
            else
            {
                // 標準入力が有効な場合のみReadLineを使う
                try
                {
                    if (!Console.IsInputRedirected && Environment.UserInteractive)
                    {
                        Console.WriteLine("検索したい内容を自然文で入力してください。");
                        userInput = Console.ReadLine() ?? "";
                    }
                }
                catch { /* Docker等で標準入力が使えない場合 */ }
            }
            if (string.IsNullOrWhiteSpace(userInput))
            {
                Console.WriteLine("検索内容が指定されていません。コマンドライン引数で渡すか、標準入力が有効な環境で実行してください。");
                return;
            }

            try
            {
                var aiProvider = AiProviderFactory.Create(providerType, openAiApiKey, openAiModel, geminiApiKey);
                string keywords = await aiProvider.ExtractKeywords(userInput);
                Console.WriteLine("\n--- 検索ワード ---\n");
                Console.WriteLine(keywords);
                string nugetResult = await SearchNugetWithApi(keywords);
                string summary = await aiProvider.Summarize(nugetResult);
                Console.WriteLine("\n--- 検索結果 ---\n");
                Console.WriteLine(summary);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[エラー] {ex.Message}");
            }
        }

        static void LoadConfig()
        {
            try
            {
                var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
                if (!File.Exists(configPath)) return;
                var json = File.ReadAllText(configPath);
                var node = JsonNode.Parse(json);
                var providerStr = node?["Provider"]?.ToString() ?? "OpenAI";
                providerType = providerStr == "Gemini" ? AiProviderType.Gemini : AiProviderType.OpenAI;
                openAiApiKey = node?["OpenAI"]?["ApiKey"]?.ToString() ?? openAiApiKey;
                openAiModel = node?["OpenAI"]?["Model"]?.ToString() ?? openAiModel;
                geminiApiKey = node?["Gemini"]?["ApiKey"]?.ToString() ?? geminiApiKey;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[エラー] 設定の読み込み中にエラーが発生しました: {ex.Message}");
            }
        }

        static async Task<string> SearchNugetWithApi(string keywords)
        {
            try
            {
                using var client = new System.Net.Http.HttpClient();
                var url = $"https://azuresearch-usnc.nuget.org/query?q={Uri.EscapeDataString(keywords)}&prerelease=false&take=3";
                var res = await client.GetAsync(url);
                if (!res.IsSuccessStatusCode)
                    throw new Exception($"NuGet APIエラー: {res.StatusCode}");
                var json = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("data", out var data) || data.GetArrayLength() == 0)
                    return "該当するパッケージが見つかりませんでした。";

                var sb = new StringBuilder();
                foreach (var pkg in data.EnumerateArray())
                {
                    var id = pkg.GetProperty("id").GetString();
                    var ver = pkg.GetProperty("version").GetString();
                    var desc = pkg.TryGetProperty("description", out var d) ? d.GetString() : "";
                    sb.AppendLine($"- {id} ({ver})\n  {desc}\n");
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                throw new Exception($"NuGet APIエラー: {ex.Message}");
            }
        }
    }
}
