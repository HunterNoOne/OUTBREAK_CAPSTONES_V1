using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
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
    // ── Topics ────────────────────────────────────────────────────────────────
    private static readonly string[] Topics = new[]
    {
        "Rửa tay đúng cách bằng xà phòng",
        "Sử dụng dung dịch sát khuẩn tay nhanh",
        "Cách đeo và tháo khẩu trang y tế an toàn",
        "Tầm quan trọng của việc tiêm chủng vắc-xin",
        "Các loại vắc-xin phổ biến cho trẻ em",
        "Phòng ngừa sốt xuất huyết: Diệt muỗi, lăng quăng",
        "Phòng ngừa sốt xuất huyết: Ngủ màn",
        "Dinh dưỡng tăng cường hệ miễn dịch",
        "Bổ sung Vitamin C và Kẽm đúng cách",
        "Vệ sinh an toàn thực phẩm: Ăn chín, uống sôi",
        "Bảo quản thực phẩm trong tủ lạnh an toàn",
        "Xử lý nguồn nước sinh hoạt khi có dịch",
        "Sơ cứu cơ bản: Xử lý khi bị sốt cao",
        "Sơ cứu cơ bản: Xử lý vết thương hở",
        "Cách ly y tế: Hướng dẫn tại nhà",
        "Phân biệt cảm cúm thông thường và các bệnh hô hấp nguy hiểm",
        "Tác hại của việc lạm dụng thuốc kháng sinh",
        "Quy định khai báo y tế khi có triệu chứng",
        "Giữ gìn vệ sinh môi trường sống",
        "Tập thể dục và sức khỏe tâm thần mùa dịch"
    };

    private static readonly string[] Difficulties = new[] { "Dễ", "Trung bình", "Khó" };

    // ── System Prompt ─────────────────────────────────────────────────────────
    private const string SystemPrompt = """
        You are a medical public health expert. Generate exactly {COUNT} multiple-choice quiz questions in Vietnamese about disease prevention, public health, vaccines, etc.
        {CATEGORY_HINT}
        Nonce: {NONCE}

        Topics to cover (generate EXACTLY 1 question per topic listed below):
        {TOPICS_LIST}

        Strict requirements:
        1. Return ONLY a valid, complete JSON array with NO markdown, NO code fences (```), and NO surrounding text.
        2. Generate exactly {COUNT} questions.
        3. Each question must strictly follow this schema:
           - "contentId": string (e.g. "ai_q_001")
           - "question": string (concise question in Vietnamese)
           - "correctAnswer": string (the exact correct answer in Vietnamese)
           - "distractors": array of exactly 3 strings in Vietnamese (incorrect options)
           - "explanation": string (very short, 1 sentence, under 20 words in Vietnamese)
           - "category": string ("prevention", "vaccination", "quarantine", "contact_tracing", or "epidemiology")
        4. Do NOT use A/B/C/D prefixes in answers.
        5. Do NOT truncate. Ensure the JSON array is completely closed.
        """;

    // ── Retry Prompt ──────────────────────────────────────────────────────────
    private const string RetryPrompt = """
        The previous response was truncated or invalid.
        Return ONLY a complete valid JSON array.
        Generate exactly {COUNT} questions in Vietnamese based on these topics:
        {TOPICS_LIST}
        Nonce: {NONCE}

        Use schema: [{"contentId":"ai_q_001","question":"...","correctAnswer":"...","distractors":["...","...","..."],"explanation":"...","category":"prevention"}]
        Do NOT use Markdown or code fences. Do NOT add any text outside the JSON array.
        """;

    // ── Gemini REST endpoint ──────────────────────────────────────────────────
    private const string DefaultGeminiBaseUrl = "https://generativelanguage.googleapis.com";
    private const string GeminiModelPath      = "/v1beta/models/gemini-3.6-flash:generateContent";

    private readonly HttpClient                   _http;
    private readonly ILogger<GeminiAiQuizService> _logger;
    private readonly string                       _apiKey;
    private readonly string                       _baseUrl;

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
        _apiKey  = !string.IsNullOrWhiteSpace(config["Gemini:ApiKey"])
                   ? config["Gemini:ApiKey"]!
                   : Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;

        var configuredBaseUrl = !string.IsNullOrWhiteSpace(config["Gemini:BaseUrl"])
                   ? config["Gemini:BaseUrl"]!
                   : Environment.GetEnvironmentVariable("GEMINI_BASE_URL");
        _baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
                   ? DefaultGeminiBaseUrl
                   : configuredBaseUrl.TrimEnd('/');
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

        int targetGenCount = (int)Math.Ceiling(count * 1.6); // Generate ~1.6x required questions
        
        var generatedQuestions = new List<QuizQuestionDto>();
        int maxRetries = 2; // Allow up to 2 calls (initial + 1 fallback)
        
        for (int attempt = 1; attempt <= maxRetries && generatedQuestions.Count < count; attempt++)
        {
            int needed = Math.Max(targetGenCount - generatedQuestions.Count, count - generatedQuestions.Count);
            if (attempt > 1) needed = count - generatedQuestions.Count; // Retry only asks for exact remaining
            
            var selectedTopics = GetRandomTopics(needed);
            string topicsList = string.Join("\n", selectedTopics.Select(t => $"- {t.Topic} (Độ khó: {t.Difficulty})"));
            
            var categoryHint = category is not null
                ? $"Focus on category: {category}."
                : string.Empty;

            var nonce = Guid.NewGuid().ToString("N");
            string promptTemplate = attempt == 1 ? SystemPrompt : RetryPrompt;
            var prompt = promptTemplate
                .Replace("{COUNT}", needed.ToString())
                .Replace("{CATEGORY_HINT}", categoryHint)
                .Replace("{TOPICS_LIST}", topicsList)
                .Replace("{NONCE}", nonce);

            _logger.LogInformation("[AiQuiz] Gemini request attempt {Attempt} started (Target: {Count})", attempt, needed);

            var result = await CallGeminiAndParseAsync(prompt, needed, ct);
            if (result != null && result.Length > 0)
            {
                foreach (var item in result)
                {
                    if (!IsDuplicate(item, generatedQuestions))
                    {
                        generatedQuestions.Add(item);
                    }
                }
            }
            else
            {
                _logger.LogWarning("[AiQuiz] Gemini parse failed on attempt {Attempt}", attempt);
            }
        }

        if (generatedQuestions.Count == 0)
        {
             _logger.LogWarning("[AiQuiz] Could not generate any valid questions.");
             return null;
        }

        // Return exactly count if possible, prioritized/shuffled
        var finalQuestions = generatedQuestions.Take(count).ToArray();
        _logger.LogInformation("[AiQuiz] Finalized {FinalCount} questions (Requested: {Requested})", finalQuestions.Length, count);
        return finalQuestions;
    }

    private (string Topic, string Difficulty)[] GetRandomTopics(int count)
    {
        var random = Random.Shared;
        return Enumerable.Range(0, count).Select(_ => (
            Topics[random.Next(Topics.Length)],
            Difficulties[random.Next(Difficulties.Length)]
        )).ToArray();
    }

    private bool IsDuplicate(QuizQuestionDto newQ, List<QuizQuestionDto> existingQs)
    {
        string newNorm = NormalizeVietnamese(newQ.Question);
        string newHash = ComputeSha256(newNorm);
        
        var newTokens = Tokenize(newNorm);

        foreach (var ex in existingQs)
        {
            string exNorm = NormalizeVietnamese(ex.Question);
            if (newHash == ComputeSha256(exNorm)) return true; // Exact match

            var exTokens = Tokenize(exNorm);
            if (ComputeJaccard(newTokens, exTokens) >= 0.7) return true; // Too similar
            
            // Check if options are exactly the same (to avoid duplicate choices)
            var exOptions = ex.Options.Select(NormalizeVietnamese).OrderBy(o => o).ToList();
            var newOptions = newQ.Options.Select(NormalizeVietnamese).OrderBy(o => o).ToList();
            if (exOptions.SequenceEqual(newOptions)) return true;
        }
        return false;
    }

    public static string NormalizeVietnamese(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        text = text.ToLowerInvariant().Trim();
        text = text.Replace('đ', 'd').Replace('Đ', 'd');
        // Remove diacritics
        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }
        // Remove special chars and extra spaces
        var result = stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        result = System.Text.RegularExpressions.Regex.Replace(result, @"[^\w\s]", "");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\s+", " ");
        return result.Trim();
    }

    public static string ComputeSha256(string rawData)
    {
        using (SHA256 sha256Hash = SHA256.Create())
        {
            byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            var builder = new StringBuilder();
            foreach (var b in bytes) builder.Append(b.ToString("x2"));
            return builder.ToString();
        }
    }

    public static HashSet<string> Tokenize(string text)
    {
        return new HashSet<string>(text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static double ComputeJaccard(HashSet<string> set1, HashSet<string> set2)
    {
        if (set1.Count == 0 && set2.Count == 0) return 1.0;
        var intersection = set1.Intersect(set2).Count();
        var union = set1.Union(set2).Count();
        return (double)intersection / union;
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
                temperature      = 0.95,
                maxOutputTokens  = 8192,
                responseMimeType = "application/json"
            }
        };

        var url  = $"{_baseUrl}{GeminiModelPath}";
        var json = JsonSerializer.Serialize(requestBody);
        var req  = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        req.Headers.Add("x-goog-api-key", _apiKey);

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
            return ParseGeminiResponse(rawBody);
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

    public async Task<(QuizQuestionDto[]? Questions, string? RejectionReason)> GenerateFromDocumentAsync(
        string? documentText,
        string? pdfBase64,
        string subject = "health",
        int count = 12,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("[AiQuiz] GEMINI_API_KEY not configured for document quiz.");
            return (null, null);
        }

        string subjectLabel = subject switch
        {
            "it" => "Information Technology / Computer Science (CNTT)",
            "english" => "English Language Learning (Tiếng Anh)",
            _ => "Daily Life & Public Health (Sinh hoạt & Y tế)"
        };

        count = Math.Clamp(count, 5, 20);
        string prompt = $$"""
            You are a strict educational content moderator and quiz generator specializing in {{subjectLabel}}.
            First, inspect the provided study material for two rules:
            Rule A (Safety): If the material contains profanity, vulgar/obscene language, hate speech, sexual content, violence, illegal acts, or meaningless spam/gibberish, REJECT it by returning ONLY:
              {"rejected": true, "reason": "INAPPROPRIATE_CONTENT"}
            Rule B (Topic): If the material is clearly NOT related to {{subjectLabel}}, REJECT it by returning ONLY:
              {"rejected": true, "reason": "OFF_TOPIC"}

            If the material passes BOTH rules, generate exactly {{count}} multiple-choice quiz questions based ONLY on its content (match the language of the material) and return ONLY a valid JSON array with NO markdown and NO surrounding text:
            [{"contentId":"doc_{{subject}}_001","question":"...","correctAnswer":"...","distractors":["...","...","..."],"explanation":"...","category":"{{subject}}"}]
            Do NOT use A/B/C/D prefixes in answers.
            """;

        var parts = new List<object> { new { text = prompt } };
        if (!string.IsNullOrWhiteSpace(pdfBase64))
        {
            parts.Add(new { inline_data = new { mime_type = "application/pdf", data = pdfBase64.Trim() } });
        }
        else if (!string.IsNullOrWhiteSpace(documentText))
        {
            string trimmed = documentText.Length > 24000 ? documentText[..24000] : documentText;
            parts.Add(new { text = $"STUDY MATERIAL:\n{trimmed}" });
        }
        else
        {
            return (null, null);
        }

        var requestBody = new
        {
            contents = new[] { new { parts = parts.ToArray() } },
            generationConfig = new
            {
                temperature = 0.5,
                maxOutputTokens = 4096,
                responseMimeType = "application/json"
            }
        };

        string[] modelPaths = { "/v1beta/models/gemini-3.5-flash-lite:generateContent", GeminiModelPath };
        string jsonPayload = JsonSerializer.Serialize(requestBody);

        foreach (var path in modelPaths)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}{path}")
            {
                Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("x-goog-api-key", _apiKey);

            try
            {
                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                attemptCts.CancelAfter(TimeSpan.FromSeconds(25));
                using var resp = await _http.SendAsync(req, attemptCts.Token);
                if (resp.IsSuccessStatusCode)
                {
                    var rawBody = await resp.Content.ReadAsStringAsync(ct);
                    string? rejection = TryExtractRejectionReason(rawBody);
                    if (!string.IsNullOrEmpty(rejection))
                        return (null, rejection);
                    return (ParseGeminiResponse(rawBody), null);
                }

                var err = await resp.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("[AiQuiz] Document Gemini error {Code} on {Path}: {Body}", resp.StatusCode, path, err);
                if ((int)resp.StatusCode != 503 && (int)resp.StatusCode != 429)
                    return (null, null);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("[AiQuiz] Document Gemini timed out (25s) on {Path}, trying fallback...", path);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AiQuiz] Failed generating quiz from document on {Path}.", path);
                return (null, null);
            }
        }

        return (null, null);
    }

    private static string? TryExtractRejectionReason(string rawBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return null;
            var text = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(text) || !text.TrimStart().StartsWith("{"))
                return null;
            using var inner = JsonDocument.Parse(text);
            if (inner.RootElement.TryGetProperty("rejected", out var rej) && rej.ValueKind == JsonValueKind.True)
                return inner.RootElement.TryGetProperty("reason", out var r) ? r.GetString() : "INAPPROPRIATE_CONTENT";
        }
        catch { /* Not a rejection object; continue normal array parsing */ }
        return null;
    }

    // ── Parse Gemini response wrapper ─────────────────────────────────────────
    private QuizQuestionDto[]? ParseGeminiResponse(string rawBody)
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
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.GetArrayLength() == 0 ||
                !parts[0].TryGetProperty("text", out var textProp))
            {
                _logger.LogWarning("[AiQuiz] Malformed content structure in Gemini response.");
                return null;
            }

            var text = textProp.GetString() ?? string.Empty;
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

                if (string.IsNullOrWhiteSpace(item.Question) || string.IsNullOrWhiteSpace(item.CorrectAnswer))
                    continue;

                if (item.Distractors is null || item.Distractors.Length != 3)
                {
                    _logger.LogWarning("[AiQuiz] Question {Idx} rejected: distractors count is not 3.", i + 1);
                    continue;
                }
                
                // Fisher-Yates Shuffle
                var optionsList = new List<string>(item.Distractors);
                optionsList.Add(item.CorrectAnswer);
                ShuffleList(optionsList);
                
                int correctIndex = optionsList.IndexOf(item.CorrectAnswer);

                string safeExplanation = string.IsNullOrWhiteSpace(item.Explanation)
                    ? string.Empty
                    : item.Explanation.Trim();

                validatedList.Add(new QuizQuestionDto(
                    ContentId:    $"ai_q_{Guid.NewGuid().ToString("N")[..8]}", // Randomize ID slightly to avoid dupes across batches
                    Question:     item.Question.Trim(),
                    Options:      optionsList.ToArray(),
                    CorrectIndex: correctIndex,
                    Explanation:  safeExplanation,
                    Category:     string.IsNullOrWhiteSpace(item.Category) ? "general" : item.Category.Trim()
                ));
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

    private static void ShuffleList<T>(IList<T> list)
    {
        var provider = RandomNumberGenerator.Create();
        int n = list.Count;
        while (n > 1)
        {
            byte[] box = new byte[1];
            do provider.GetBytes(box);
            while (!(box[0] < n * (Byte.MaxValue / n)));
            int k = (box[0] % n);
            n--;
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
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
        [JsonPropertyName("correctAnswer")]public string?   CorrectAnswer{ get; init; }
        [JsonPropertyName("distractors")]  public string[]? Distractors  { get; init; }
        [JsonPropertyName("explanation")]  public string?   Explanation  { get; init; }
        [JsonPropertyName("category")]     public string?   Category     { get; init; }
    }
}
