using System.Linq.Expressions;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;

namespace JapaneseLearning.Api.Features.Exams;

internal static class AttemptMappings
{
    public static readonly Expression<Func<ExamAttempt, AttemptSummaryDto>> Summary = a => new AttemptSummaryDto(
        a.Id, a.ExamId, a.Exam.Code, a.Exam.Title, a.Exam.Level, a.StartedAt, a.CompletedAt,
        a.TotalQuestions, a.Answers.Count, a.CorrectCount,
        a.MistakeCount,
        a.RetryAnswers.Where(r => r.IsCorrect).Select(r => r.QuestionId).Distinct().Count(),
        a.MistakesResolvedAt);

    public static QuestionDto ToQuestionDto(Question q) => new(
        q.Id, q.Order, q.Section, q.Passage, q.Content,
        q.Options.OrderBy(o => o.Order).Select(o => new OptionDto(o.Id, o.Order, o.Content)).ToList());

    /// <summary>Như <see cref="ToQuestionDto"/> nhưng xáo thứ tự đáp án (cố định theo seed, đổi theo số lần làm lại).</summary>
    public static QuestionDto ToShuffledQuestionDto(Question q, int seed)
    {
        var dto = ToQuestionDto(q);
        var options = dto.Options.ToArray();
        new Random(seed).Shuffle(options);
        return dto with { Options = options };
    }

    /// <summary>Yêu cầu <paramref name="q"/> đã nạp Options và Vocabularies.Flashcard.</summary>
    public static AnswerResultDto ToResult(Question q, int selectedOptionId)
    {
        var correct = q.Options.Single(o => o.IsCorrect);
        return new AnswerResultDto(
            q.Id,
            selectedOptionId,
            selectedOptionId == correct.Id,
            correct.Id,
            q.Explanation,
            q.Options.OrderBy(o => o.Order)
                .Select(o => new OptionReviewDto(o.Id, o.Order, o.Content, o.IsCorrect, o.Explanation)).ToList(),
            q.Vocabularies.OrderBy(v => v.Id).Select(ToVocabularyDto).ToList());
    }

    private static VocabularyDto ToVocabularyDto(Vocabulary v) => new(
        v.Id, v.Term, v.Reading, v.Romaji, v.HanViet, v.Meaning, v.WordType, v.Level,
        v.Example, v.ExampleReading, v.ExampleMeaning, v.Origin, v.Note, v.Flashcard?.Id);
}
