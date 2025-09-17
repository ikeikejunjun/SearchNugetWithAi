using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json.Nodes;

namespace GetNuget
{
	class Program
	{
		static string openAiApiKey = "";
		static string openAiModel = "gpt-3.5-turbo";

		static async Task Main(string[] args)
		{
			// 設定ファイル読み込み
			LoadConfig();

			if (args.Length == 0)
			{
				Console.WriteLine("検索したい内容を自然文で入力してください。");
				return;
			}
			string userInput = string.Join(" ", args);

			try
			{
				string keywords = await ExtractKeywordsWithOpenAI(userInput);
				string nugetResult = await SearchNugetWithApi(keywords);
				string summary = await SummarizeWithOpenAI(nugetResult);
				Console.WriteLine("\n--- 検索結果 ---\n");
				Console.WriteLine(summary);
			}
			catch (OpenAIException ex)
			{
				Console.WriteLine($"[OpenAIエラー] {ex.Message}");
			}
			catch (NugetApiException ex)
			{
				Console.WriteLine($"[NuGet APIエラー] {ex.Message}");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[その他エラー] {ex.Message}");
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
				openAiApiKey = node?["OpenAI"]?["ApiKey"]?.ToString() ?? "";
				openAiModel = node?["OpenAI"]?["Model"]?.ToString() ?? "gpt-3.5-turbo";
			}
			catch { }
		}

		// OpenAIでキーワード抽出
		static async Task<string> ExtractKeywordsWithOpenAI(string input)
		{
			if (string.IsNullOrEmpty(openAiApiKey))
				throw new OpenAIException("OpenAI APIキーが設定されていません。");

			var prompt = $"次の文章からNuGetパッケージ検索に有効なキーワードを日本語または英語で3つ程度抽出してください。\n文章: {input}";
			var result = await CallOpenAI(prompt);
			return result;
		}

		// NuGet APIで検索
		static async Task<string> SearchNugetWithApi(string keywords)
		{
			try
			{
				using var client = new HttpClient();
				var url = $"https://azuresearch-usnc.nuget.org/query?q={Uri.EscapeDataString(keywords)}&prerelease=false&take=3";
				var res = await client.GetAsync(url);
				if (!res.IsSuccessStatusCode)
					throw new NugetApiException($"NuGet APIエラー: {res.StatusCode}");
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
				throw new NugetApiException(ex.Message);
			}
		}

		// OpenAIで要約
		static async Task<string> SummarizeWithOpenAI(string nugetInfo)
		{
			if (string.IsNullOrEmpty(openAiApiKey))
				throw new OpenAIException("OpenAI APIキーが設定されていません。");
			var prompt = $"次のNuGetパッケージ情報を、用途や特徴が分かりやすいように日本語で簡潔に要約してください。\n{nugetInfo}";
			var result = await CallOpenAI(prompt);
			return result;
		}

		// OpenAI API呼び出し共通
		static async Task<string> CallOpenAI(string prompt)
		{
			using var client = new HttpClient();
			client.DefaultRequestHeaders.Add("Authorization", $"Bearer {openAiApiKey}");
			var reqBody = new
			{
				model = openAiModel,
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
				throw new OpenAIException($"OpenAI APIエラー: {res.StatusCode}");
			var json = await res.Content.ReadAsStringAsync();
			using var doc = JsonDocument.Parse(json);
			var root = doc.RootElement;
			var msg = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
			return msg?.Trim() ?? "";
		}
	}

	// 独自例外
	class OpenAIException : Exception
	{
		public OpenAIException(string message) : base(message) { }
	}
	class NugetApiException : Exception
	{
		public NugetApiException(string message) : base(message) { }
	}
}
