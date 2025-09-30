namespace GetNuget
{
    public enum AiProviderType
    {
        OpenAI,
        Gemini
    }

    public static class AiProviderFactory
    {
        public static IAiProvider Create(AiProviderType type, string apiKey, string model)
        {
            return type switch
            {
                AiProviderType.OpenAI => new OpenAiProvider(apiKey, model),
                AiProviderType.Gemini => new GeminiProvider(apiKey, model),
                _ => throw new System.NotImplementedException()
            };
        }
    }
}
