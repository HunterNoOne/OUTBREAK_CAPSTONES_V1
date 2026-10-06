using System.Collections.Generic;
using Xunit;
using Outbreak.Api.Services;

namespace Outbreak.Api.Tests;

public class QuizLogicTests
{
    [Fact]
    public void NormalizeVietnamese_ShouldRemoveDiacriticsAndPunctuation()
    {
        string input = "Xin chào, đây là câu hỏi test 123! @#$%";
        string expected = "xin chao day la cau hoi test 123";
        string result = GeminiAiQuizService.NormalizeVietnamese(input);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ComputeSha256_ShouldReturnConsistentHash()
    {
        string input1 = "hello world";
        string input2 = "hello world";
        Assert.Equal(GeminiAiQuizService.ComputeSha256(input1), GeminiAiQuizService.ComputeSha256(input2));
    }

    [Fact]
    public void ComputeJaccard_ShouldCalculateCorrectly()
    {
        var set1 = GeminiAiQuizService.Tokenize("xin chao the gioi");
        var set2 = GeminiAiQuizService.Tokenize("xin chao moi nguoi");
        
        // set1: xin, chao, the, gioi (4)
        // set2: xin, chao, moi, nguoi (4)
        // intersection: xin, chao (2)
        // union: xin, chao, the, gioi, moi, nguoi (6)
        // jaccard = 2/6 = 0.333...
        double result = GeminiAiQuizService.ComputeJaccard(set1, set2);
        Assert.True(result > 0.3 && result < 0.34);
    }

    [Fact]
    public void Tokenize_ShouldSplitBySpace()
    {
        var result = GeminiAiQuizService.Tokenize("a b c");
        Assert.Equal(3, result.Count);
        Assert.Contains("a", result);
        Assert.Contains("b", result);
        Assert.Contains("c", result);
    }
}
