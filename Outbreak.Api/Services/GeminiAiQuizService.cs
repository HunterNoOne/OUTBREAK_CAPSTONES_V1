using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Outbreak.Api.DTOs.Educational;

namespace Outbreak.Api.Services;

/// <summary>
/// Sinh câu hỏi trắc nghiệm y tế động bằng Google Gemini API.
/// Cấu hình: GEMINI_API_KEY trong appsettings.json hoặc Environment Variable.
/// </summary>
public sealed class GeminiAiQuizService : IAiQuizService
{
    // ── System Prompt ─────────────────────────────────────────────────────────
    private const string SystemPrompt = """
        You are a medical public health expert. Generate exactly {COUNT} multiple-choice quiz questions in Vietnamese about disease prevention, public health, vaccines, quarantine, and contact tracing.
        {CATEGORY_HINT}

        Strict requirements:
        1. Return ONLY a valid, complete JSON array with NO markdown, NO code fences (```), and NO surrounding text.
        2. Generate exactly {COUNT} questions.
        3. Each question must strictly follow this schema:
           - "contentId": string (e.g. "ai_q_001")
           - "question": string (concise question in Vietnamese)
           - "options": array of exactly 4 strings in Vietnamese
           - "correctIndex": integer (0, 1, 2, or 3)
           - "explanation": string (very short, 1 sentence, under 20 words in Vietnamese)
           - "category": string ("prevention", "vaccination", "quarantine", "contact_tracing", or "epidemiology")
        4. Do NOT truncate. Ensure the JSON array is completely closed.
        """;

    // ── Retry Prompt ──────────────────────────────────────────────────────────
    private const string RetryPrompt = """
        The previous response was truncated or invalid.
        Return ONLY a complete valid JSON array.
        Generate exactly {COUNT} questions in Vietnamese.
        Each explanation MUST be under 15 words.
        Use schema: [{"contentId":"ai_q_001","question":"...","options":["...","...","...","..."],"correctIndex":0,"explanation":"...","category":"prevention"}]
        Do NOT use Markdown or code fences. Do NOT add any text outside the JSON array.
        """;

    // ── Gemini REST endpoint ──────────────────────────────────────────────────
    private const string GeminiEndpoint =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.6-flash:generateContent";

    private readonly HttpClient                   _http;
    private readonly ILogger<GeminiAiQuizService> _logger;
    private readonly string                       _apiKey;

    // ── JSON options ──────────────────────────────────────────────────────────
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull
    };

    public GeminiAiQuizService(
        HttpClient http,
        IConfiguration config,
        ILogger<GeminiAiQuizService> logger)
    {
        _http    = http;
        _logger  = logger;
        _apiKey  = config["Gemini:ApiKey"]
                   ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                   ?? string.Empty;
    }

    // ─────────────────────────────────────────────────────────────────────────
    public async Task<QuizQuestionDto[]?> GenerateQuestionsAsync(
        int count = 10,
        string? category = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("[AiQuiz] GEMINI_API_KEY not configured – skipping AI generation.");
            return null;
        }

        var categoryHint = category is not null
            ? $"Focus on category: {category}."
            : string.Empty;

        var primaryPrompt = SystemPrompt
            .Replace("{COUNT}", count.ToString())
            .Replace("{CATEGORY_HINT}", categoryHint);

        _logger.LogInformation("[AiQuiz] Gemini request started (Target questions: {Count})", count);

        // Attempt 1: Standard request
        var result = await CallGeminiAndParseAsync(primaryPrompt, count, ct);
        if (result is { Length: > 0 })
        {
            _logger.LogInformation("[AiQuiz] Parsed {Count} quiz questions", result.Length);
            return result;
        }

        // Attempt 2: Retry with concise prompt
        _logger.LogWarning("[AiQuiz] Gemini JSON parse failed or response invalid, retrying with concise prompt...");
        var retryPrompt = RetryPrompt.Replace("{COUNT}", count.ToString());

        result = await CallGeminiAndParseAsync(retryPrompt, count, ct);
        if (result is { Length: > 0 })
        {
            _logger.LogInformation("[AiQuiz] Parsed {Count} quiz questions on retry", result.Length);
            return result;
        }

        _logger.LogWarning("[AiQuiz] Retry failed, using fallback");
        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    private async Task<QuizQuestionDto[]?> CallGeminiAndParseAsync(
        string prompt,
        int expectedCount,
        CancellationToken ct)
    {
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature      = 0.4,
                maxOutputTokens  = 8192,
                responseMimeType = "application/json"
            }
        };

        var url  = $"{GeminiEndpoint}?key={_apiKey}";
        var json = JsonSerializer.Serialize(requestBody);
        var req  = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        try
        {
            using var resp = await _http.SendAsync(req, ct);

            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync(ct);
                _logger.LogError("[AiQuiz] Gemini API error {Code}: {Body}", resp.StatusCode, err);
                return null;
            }

            _logger.LogInformation("[AiQuiz] Gemini response received");
            var rawBody = await resp.Content.ReadAsStringAsync(ct);
            return ParseGeminiResponse(rawBody, expectedCount);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "[AiQuiz] Network error calling Gemini API.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AiQuiz] Unexpected error calling Gemini API.");
            return null;
        }
    }

    // ── Parse Gemini response wrapper ─────────────────────────────────────────
    private QuizQuestionDto[]? ParseGeminiResponse(string rawBody, int expectedCount)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawBody);

            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.GetArrayLength() == 0)
            {
                _logger.LogWarning("[AiQuiz] No candidates found in Gemini response.");
                return null;
            }

            var firstCandidate = candidates[0];

            if (firstCandidate.TryGetProperty("finishReason", out var finishReason))
            {
                var reasonStr = finishReason.GetString();
                if (reasonStr == "MAX_TOKENS")
                {
                    _logger.LogWarning("[AiQuiz] Gemini response was truncated due to MAX_TOKENS.");
                }
            }

            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.GetArrayLength() == 0 ||
                !parts[0].TryGetProperty("text", out var textProp))
            {
                _logger.LogWarning("[AiQuiz] Malformed content structure in Gemini response.");
                return null;
            }

            var text = textProp.GetString() ?? string.Empty;

            // Strip any accidental markdown code fences
            text = CleanJsonText(text);

            var items = JsonSerializer.Deserialize<GeminiQuizItem[]>(text, _jsonOpts);
            if (items is null || items.Length == 0)
            {
                _logger.LogWarning("[AiQuiz] Deserialized item list is null or empty.");
                return null;
            }

            var validatedList = new List<QuizQuestionDto>();
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];

                if (string.IsNullOrWhiteSpace(item.Question))
                    continue;

                if (item.Options is null || item.Options.Length != 4)
                {
                    _logger.LogWarning("[AiQuiz] Question {Idx} rejected: options count is not 4.", i + 1);
                    continue;
                }

                int safeCorrectIndex = Math.Clamp(item.CorrectIndex, 0, 3);
                string safeExplanation = string.IsNullOrWhiteSpace(item.Explanation)
                    ? string.Empty
                    : item.Explanation.Trim();

                validatedList.Add(new QuizQuestionDto(
                    ContentId:    $"ai_q_{validatedList.Count + 1:D3}",
                    Question:     item.Question.Trim(),
                    Options:      item.Options.Select(o => o.Trim()).ToArray(),
                    CorrectIndex: safeCorrectIndex,
                    Explanation:  safeExplanation,
                    Category:     string.IsNullOrWhiteSpace(item.Category) ? "general" : item.Category.Trim()
                ));
            }

            if (validatedList.Count == 0)
            {
                _logger.LogWarning("[AiQuiz] No valid questions after schema validation.");
                return null;
            }

            return validatedList.ToArray();
        }
        catch (JsonException jex)
        {
            _logger.LogError(jex, "[AiQuiz] Gemini JSON parse failed.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AiQuiz] Failed to parse Gemini response.");
            return null;
        }
    }

    private static string CleanJsonText(string text)
    {
        text = text.Trim();
        if (text.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            text = text[7..];
        }
        else if (text.StartsWith("```"))
        {
            text = text[3..];
        }

        if (text.EndsWith("```"))
        {
            text = text[..^3];
        }

        return text.Trim();
    }

    // ── Internal deserialisation model ────────────────────────────────────────
    private sealed class GeminiQuizItem
    {
        [JsonPropertyName("contentId")]    public string?   ContentId    { get; init; }
        [JsonPropertyName("question")]     public string?   Question     { get; init; }
        [JsonPropertyName("options")]      public string[]? Options      { get; init; }
        [JsonPropertyName("correctIndex")] public int       CorrectIndex { get; init; }
        [JsonPropertyName("explanation")]  public string?   Explanation  { get; init; }
        [JsonPropertyName("category")]     public string?   Category     { get; init; }
    }
}
