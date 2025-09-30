namespace GetNuget
{
    public enum AiProviderType
    {
        OpenAI,
        Gemini
    }

    public static class AiProviderFactory
    {
        public static IAiProvider Create(AiProviderType type, string openAiApiKey, string openAiModel, string geminiApiKey)
        {
            return type switch
            {
                AiProviderType.OpenAI => new OpenAiProvider(openAiApiKey, openAiModel),
                AiProviderType.Gemini => new GeminiProvider(geminiApiKey),
                _ => throw new System.NotImplementedException()
            };
        }
    }
}
