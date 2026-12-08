using System;

[Serializable]
public class QuizQuestionData
{
    public string contentId;
    public string question;
    public string[] options;
    public int correctIndex;
    public string explanation;
    public string category;
}

[Serializable]
public class QuizSessionData
{
    public string sessionId;
    public QuizQuestionData[] questions;
    public bool aiGenerated;
}

[Serializable]
public class QuizAnswerData
{
    public string contentId;
    public int selectedIndex;
}

[Serializable]
public class QuizSubmitRequest
{
    public string sessionId;
    public string uid;
    public QuizAnswerData[] answers;
}

[Serializable]
public class QuizAnswerResultData
{
    public string contentId;
    public bool isCorrect;
    public int correctIndex;
    public int selectedIndex;
    public string explanation;
}

[Serializable]
public class QuizSubmitResponse
{
    public int correctCount;
    public int totalCount;
    public bool passed;
    public bool skillPointAwarded;
    public QuizAnswerResultData[] details;
}

[Serializable]
public class UserCategoryStatData
{
    public string category;
    public int answered;
    public int correct;
    public float accuracyRate;
}

[Serializable]
public class UserQuizStatsData
{
    public string uid;
    public int totalAnswered;
    public int totalCorrect;
    public float accuracyRate;
    public int pendingWrongCount;
    public UserCategoryStatData[] categoryStats;
}
