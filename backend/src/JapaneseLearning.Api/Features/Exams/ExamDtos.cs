using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.Exams;

public record ExamSummaryDto(
    int Id,
    string Code,
    string Title,
    string? Description,
    JlptLevel Level,
    int? DurationMinutes,
    int QuestionCount,
    int CompletedAttempts,
    int? BestCorrectCount,
    int? InProgressAttemptId);

public record SectionCountDto(QuestionSection Section, int QuestionCount);

public record ExamDetailDto(
    int Id,
    string Code,
    string Title,
    string? Description,
    JlptLevel Level,
    int? DurationMinutes,
    int QuestionCount,
    IReadOnlyList<SectionCountDto> Sections,
    IReadOnlyList<AttemptSummaryDto> RecentAttempts);

/// <summary>Câu hỏi khi đang làm bài: KHÔNG chứa đáp án đúng.</summary>
public record QuestionDto(
    int Id,
    int Order,
    QuestionSection Section,
    string? Passage,
    string Content,
    IReadOnlyList<OptionDto> Options);

public record OptionDto(int Id, int Order, string Content);

/// <summary>Đáp án sau khi đã trả lời: có đúng/sai và giải thích.</summary>
public record OptionReviewDto(int Id, int Order, string Content, bool IsCorrect, string? Explanation);

public record AnswerResultDto(
    int QuestionId,
    int SelectedOptionId,
    bool IsCorrect,
    int CorrectOptionId,
    string Explanation,
    IReadOnlyList<OptionReviewDto> Options,
    IReadOnlyList<VocabularyDto> Vocabularies);

public record AttemptQuestionDto(QuestionDto Question, AnswerResultDto? Result);

public record AttemptDto(
    int Id,
    int ExamId,
    string ExamCode,
    string ExamTitle,
    JlptLevel Level,
    int? DurationMinutes,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int TotalQuestions,
    int AnsweredCount,
    int CorrectCount,
    int MistakeCount,
    int ResolvedMistakeCount,
    DateTime? MistakesResolvedAt,
    IReadOnlyList<AttemptQuestionDto> Questions);

public record SectionScoreDto(QuestionSection Section, int Correct, int Total);

/// <param name="MistakeCount">Số câu sai + bỏ trống khi nộp bài.</param>
/// <param name="ResolvedMistakeCount">Số câu sai đã làm lại đúng.</param>
/// <param name="MistakesResolvedAt">Khác null khi đã sửa xong toàn bộ câu sai.</param>
public record AttemptSummaryDto(
    int Id,
    int ExamId,
    string ExamCode,
    string ExamTitle,
    JlptLevel Level,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int TotalQuestions,
    int AnsweredCount,
    int CorrectCount,
    int MistakeCount,
    int ResolvedMistakeCount,
    DateTime? MistakesResolvedAt);

public record AttemptResultDto(AttemptSummaryDto Attempt, IReadOnlyList<SectionScoreDto> Sections);

/// <summary>Một câu cần sửa. Thứ tự đáp án được xáo lại mỗi lần để tránh nhớ theo vị trí.</summary>
/// <param name="FirstSelectedOptionId">Đáp án đã chọn lúc làm bài (null = bỏ trống).</param>
/// <param name="RetryCount">Số lần đã làm lại.</param>
public record MistakeItemDto(QuestionDto Question, int? FirstSelectedOptionId, int RetryCount, bool Resolved);

public record MistakeReviewDto(
    int AttemptId,
    int MistakeCount,
    int ResolvedCount,
    DateTime? MistakesResolvedAt,
    IReadOnlyList<MistakeItemDto> Items);

/// <param name="Resolved">Câu này đã được sửa (lần này chọn đúng).</param>
/// <param name="RemainingCount">Số câu sai còn phải làm lại.</param>
public record MistakeAnswerResultDto(
    AnswerResultDto Result,
    bool Resolved,
    int RemainingCount,
    bool AllResolved);

public record SubmitAnswerRequest(
    [Range(1, int.MaxValue)] int QuestionId,
    [Range(1, int.MaxValue)] int SelectedOptionId);
