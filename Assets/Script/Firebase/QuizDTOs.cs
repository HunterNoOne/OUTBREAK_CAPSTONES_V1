using System;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Data-transfer objects (DTOs) phía Unity cho module Educational Quiz.
// Ánh xạ 1-1 với các DTO C# trong Outbreak.Api.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Một câu hỏi trắc nghiệm trả về từ API.</summary>
[Serializable]
public class QuizQuestionData
{
    public string   contentId;      // ID duy nhất của câu hỏi
    public string   question;       // Nội dung câu hỏi
    public string[] options;        // Mảng 4 lựa chọn (index 0=A, 1=B, 2=C, 3=D)
    public int      correctIndex;   // Index đáp án đúng (dùng khi offline fallback)
    public string   explanation;    // Lời giải thích y tế (hiển thị sau khi trả lời)
    public string   category;       // Chủ đề câu hỏi
}

/// <summary>Bộ câu hỏi đầy đủ cho 1 phiên làm bài (10 câu).</summary>
[Serializable]
public class QuizSessionData
{
    public string            sessionId;    // UUID session để submit bài
    public QuizQuestionData[] questions;   // Mảng 10 câu hỏi
    public bool              aiGenerated;  // true = được AI sinh ra
}

/// <summary>Câu trả lời của người chơi cho 1 câu.</summary>
[Serializable]
public class QuizAnswerData
{
    public string contentId;      // ID câu hỏi
    public int    selectedIndex;  // Đáp án chọn (-1 = hết giờ, 0-3 = A-D)
}

/// <summary>Gói dữ liệu gửi lên khi nộp bài.</summary>
[Serializable]
public class QuizSubmitRequest
{
    public string          sessionId;
    public string          uid;      // Firebase UID (có thể rỗng)
    public QuizAnswerData[] answers; // 10 câu trả lời
}

/// <summary>Kết quả chi tiết từng câu từ server.</summary>
[Serializable]
public class QuizAnswerResultData
{
    public string contentId;
    public bool   isCorrect;
    public int    correctIndex;
    public int    selectedIndex;
    public string explanation;
}

/// <summary>Kết quả tổng hợp sau khi server chấm điểm.</summary>
[Serializable]
public class QuizSubmitResponse
{
    public int                   correctCount;       // Số câu đúng (0-10)
    public int                   totalCount;         // Tổng câu (=10)
    public bool                  passed;             // Đúng >= 8 câu
    public bool                  skillPointAwarded;  // true khi passed → Unity cộng SkillPoint
    public QuizAnswerResultData[] details;           // Chi tiết từng câu
}
