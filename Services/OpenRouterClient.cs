using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CazuelaChapina.Api.Services;

public class OpenRouterClient
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _site;
    private readonly string _app;

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public OpenRouterClient(IConfiguration cfg, HttpClient http)
    {
        _http = http;
        _http.BaseAddress = new Uri("https://openrouter.ai/api/v1/");

        // 1) Prioriza UserSecrets / env; 2) fallback a appsettings:OpenRouter:*
        _apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY")
               ?? cfg["OPENROUTER_API_KEY"]
               ?? cfg["OpenRouter:ApiKey"]
               ?? throw new InvalidOperationException("OPENROUTER_API_KEY no configurada (UserSecrets/env/appsettings).");

        _site = Environment.GetEnvironmentVariable("OPENROUTER_SITE_URL")
              ?? cfg["OPENROUTER_SITE_URL"]
              ?? cfg["OpenRouter:SiteUrl"]
              ?? "http://localhost:5173";

        _app  = Environment.GetEnvironmentVariable("OPENROUTER_APP_NAME")
              ?? cfg["OPENROUTER_APP_NAME"]
              ?? cfg["OpenRouter:AppName"]
              ?? "Cazuela Chapina";
    }

   public async Task<string> ChatAsync(object payload, CancellationToken ct = default)
{
    using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
    if (!req.Headers.Contains("HTTP-Referer")) req.Headers.Add("HTTP-Referer", _site);
    if (!req.Headers.Contains("X-Title"))      req.Headers.Add("X-Title", _app);

    // Si el payload no trae max_tokens, lo añadimos (evita respuestas 0)
    // y garantizamos que es un objeto mutable.
    var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(
        JsonSerializer.Serialize(payload, _json),
        _json
    ) ?? new();

    if (!dict.ContainsKey("max_tokens"))
        dict["max_tokens"] = 512;

    req.Content = new StringContent(JsonSerializer.Serialize(dict, _json), Encoding.UTF8, "application/json");

    using var resp = await _http.SendAsync(req, ct);
    var body = await resp.Content.ReadAsStringAsync(ct);

    if (!resp.IsSuccessStatusCode)
    {
        var msg = $"OpenRouter error {(int)resp.StatusCode} {resp.ReasonPhrase}. " +
                  $"Verifica OPENROUTER_API_KEY y modelo. Respuesta: {body}";
        throw new HttpRequestException(msg);
    }

    using var doc = JsonDocument.Parse(body);
    var root = doc.RootElement;

    // 1) Intento estilo OpenAI Chat
    try
    {
        var content = root.GetProperty("choices")[0]
                          .GetProperty("message")
                          .GetProperty("content")
                          .GetString();
        if (!string.IsNullOrWhiteSpace(content))
            return content!.Trim();
    }
    catch { /* ignore */ }

    // 2) Intento estilo Completion
    try
    {
        var text = root.GetProperty("choices")[0]
                       .GetProperty("text")
                       .GetString();
        if (!string.IsNullOrWhiteSpace(text))
            return text!.Trim();
    }
    catch { /* ignore */ }

    // 3) Intento: tool_calls → sumarizar en texto (algunos modelos contestan así)
    try
    {
        var calls = root.GetProperty("choices")[0]
                        .GetProperty("message")
                        .GetProperty("tool_calls");
        if (calls.ValueKind == JsonValueKind.Array && calls.GetArrayLength() > 0)
        {
            var parts = new List<string>();
            foreach (var call in calls.EnumerateArray())
            {
                var name = call.GetProperty("function").GetProperty("name").GetString() ?? "tool";
                var args = call.GetProperty("function").GetProperty("arguments").GetRawText();
                parts.Add($"[{name}] {args}");
            }
            if (parts.Count > 0) return string.Join("\n", parts);
        }
    }
    catch { /* ignore */ }

    // 4) Fallback de depuración: muestra por qué quedó vacío
    var preview = body.Length > 400 ? body[..400] + "…" : body;
    return $"(Sin contenido del modelo)\nDebug preview:\n{preview}";
}


    public async Task<List<string>> ListModelsAsync(CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "models");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        if (!req.Headers.Contains("HTTP-Referer")) req.Headers.Add("HTTP-Referer", _site);
        if (!req.Headers.Contains("X-Title"))      req.Headers.Add("X-Title", _app);

        using var resp = await _http.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"OpenRouter /models {(int)resp.StatusCode} {resp.ReasonPhrase}: {body}");

        using var doc = JsonDocument.Parse(body);
        var list = new List<string>();
        foreach (var m in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            var id = m.GetProperty("id").GetString();
            if (!string.IsNullOrWhiteSpace(id)) list.Add(id!);
        }
        return list;
    }
}
