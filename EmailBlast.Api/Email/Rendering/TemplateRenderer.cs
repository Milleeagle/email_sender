using Scriban;
using Scriban.Runtime;

namespace EmailBlast.Api.Email.Rendering;

public class TemplateRenderer
{
    private readonly ILogger<TemplateRenderer> _logger;

    public TemplateRenderer(ILogger<TemplateRenderer> logger)
    {
        _logger = logger;
    }

    public async Task<string> RenderAsync(string templateText, object data, Dictionary<string, string>? partials = null)
    {
        try
        {
            var template = Template.Parse(templateText);

            if (template.HasErrors)
            {
                var errors = string.Join(", ", template.Messages.Select(m => m.Message));
                throw new InvalidOperationException($"Template parsing errors: {errors}");
            }

            var scriptObject = new ScriptObject();
            scriptObject.Import(data);

            var context = new TemplateContext();
            context.PushGlobal(scriptObject);

            // Add partials if provided
            if (partials != null)
            {
                foreach (var partial in partials)
                {
                    var partialTemplate = Template.Parse(partial.Value);
                    context.PushGlobal(new ScriptObject
                    {
                        { partial.Key, partialTemplate }
                    });
                }
            }

            var result = await template.RenderAsync(context);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to render template");
            throw;
        }
    }

    public string Render(string templateText, object data, Dictionary<string, string>? partials = null)
    {
        return RenderAsync(templateText, data, partials).GetAwaiter().GetResult();
    }
}
