using System.ComponentModel.DataAnnotations;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Exams;

namespace JapaneseLearning.Api.Features.Practice;

/// <param name="Pending">Số câu cần ôn (từng sai, chưa đúng đủ 2 lần liên tiếp).</param>
/// <param name="Mastered">Số câu từng sai nhưng nay đã thuộc.</param>
public record PracticeSummaryDto(
    int Pending,
    int Mastered,
    IReadOnlyList<SectionCountDto> Sections,
    IReadOnlyList<LevelCountDto> Levels);

public record LevelCountDto(JlptLevel Level, int QuestionCount);

public record PracticeQuestionDto(
    QuestionDto Question,
    int ExamId,
    string ExamCode,
    string ExamTitle,
    JlptLevel Level,
    int WrongCount,
    int CorrectStreak);

public record PracticeAnswerRequest(
    [Range(1, int.MaxValue)] int QuestionId,
    [Range(1, int.MaxValue)] int SelectedOptionId);

/// <param name="Mastered">Đã đúng đủ số lần liên tiếp → câu rời khỏi danh sách ôn.</param>
public record PracticeAnswerResultDto(AnswerResultDto Result, int WrongCount, int CorrectStreak, bool Mastered);
