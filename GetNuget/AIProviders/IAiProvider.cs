namespace GetNuget
{
    public interface IAiProvider
    {
        Task<string> ExtractKeywords(string input);
        Task<string> Summarize(string nugetInfo);
    }
}
