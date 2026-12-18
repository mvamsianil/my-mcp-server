
namespace JiraGitHubMcp.Prompts;

public static class PromptTemplateLoader
{
    private static readonly string PromptDirectory =
        Path.Combine(AppContext.BaseDirectory, "Prompts");

    public static string Load(
        string fileName,
        Dictionary<string, string> arguments)
    {
        var filePath = Path.Combine(PromptDirectory, fileName);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"Prompt template not found: {fileName}",
                filePath);
        }

        var template = File.ReadAllText(filePath);

        foreach (var argument in arguments)
        {
            var placeholder = "{{" + argument.Key + "}}";

            template = template.Replace(
                placeholder,
                argument.Value ?? string.Empty,
                StringComparison.Ordinal);
        }

        return template;
    }
}
