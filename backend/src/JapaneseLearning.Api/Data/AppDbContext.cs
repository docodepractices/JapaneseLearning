using System.Text.Json;
using JapaneseLearning.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace JapaneseLearning.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<Vocabulary> Vocabularies => Set<Vocabulary>();
    public DbSet<Flashcard> Flashcards => Set<Flashcard>();
    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();
    public DbSet<RetryAnswer> RetryAnswers => Set<RetryAnswer>();
    public DbSet<PracticeAnswer> PracticeAnswers => Set<PracticeAnswer>();
    public DbSet<WordNote> WordNotes => Set<WordNote>();
    public DbSet<SentenceSet> SentenceSets => Set<SentenceSet>();
    public DbSet<Sentence> Sentences => Set<Sentence>();
    public DbSet<SentenceResult> SentenceResults => Set<SentenceResult>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateSearchText();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        UpdateSearchText();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    private void UpdateSearchText()
    {
        foreach (var entry in ChangeTracker.Entries<Vocabulary>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.SearchText = entry.Entity.BuildSearchText();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Lưu enum dạng chuỗi ("N5", "Grammar"...) cho dễ đọc khi xem DB.
        builder.Properties<JlptLevel>().HaveConversion<string>().HaveMaxLength(4);
        builder.Properties<QuestionSection>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<ReviewRating>().HaveConversion<string>().HaveMaxLength(10);
        builder.Properties<SentenceDifficulty>().HaveConversion<string>().HaveMaxLength(10);
        builder.Properties<SentenceSetKind>().HaveConversion<string>().HaveMaxLength(20);
    }

    // Danh sách lồng nhau (thứ tự ghép thay thế) lưu dạng jsonb.
    private static readonly ValueComparer<List<List<string>>> NestedListComparer = new(
        (a, b) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(b, (JsonSerializerOptions?)null),
        v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null).GetHashCode(),
        v => v.Select(x => x.ToList()).ToList());

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Exam>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Code).HasMaxLength(10);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => new { x.Level, x.Number }).IsUnique();
            e.HasIndex(x => x.Level);
            e.HasMany(x => x.Questions).WithOne(x => x.Exam).HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Attempts).WithOne(x => x.Exam).HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Question>(e =>
        {
            e.HasIndex(x => new { x.ExamId, x.Order }).IsUnique();
            e.HasMany(x => x.Options).WithOne(x => x.Question).HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Vocabularies).WithMany(x => x.Questions).UsingEntity(j => j.ToTable("QuestionVocabularies"));
        });

        b.Entity<QuestionOption>(e => e.HasIndex(x => new { x.QuestionId, x.Order }).IsUnique());

        b.Entity<Vocabulary>(e =>
        {
            e.Property(x => x.Term).HasMaxLength(100);
            e.Property(x => x.Reading).HasMaxLength(100);
            e.Property(x => x.Romaji).HasMaxLength(100);
            e.Property(x => x.HanViet).HasMaxLength(100);
            e.Property(x => x.WordType).HasMaxLength(50);
            e.Property(x => x.Origin).HasMaxLength(100);
            e.HasIndex(x => new { x.Term, x.Reading }).IsUnique();
        });

        b.Entity<Flashcard>(e =>
        {
            e.HasIndex(x => x.VocabularyId).IsUnique();
            e.HasIndex(x => x.DueAt);
            e.HasOne(x => x.Vocabulary).WithOne(x => x.Flashcard).HasForeignKey<Flashcard>(x => x.VocabularyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SourceQuestion).WithMany().HasForeignKey(x => x.SourceQuestionId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.ReviewLogs).WithOne(x => x.Flashcard).HasForeignKey(x => x.FlashcardId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ReviewLog>(e => e.HasIndex(x => x.ReviewedAt));

        b.Entity<ExamAttempt>(e =>
        {
            e.HasMany(x => x.Answers).WithOne(x => x.Attempt).HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.RetryAnswers).WithOne(x => x.Attempt).HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RetryAnswer>(e =>
        {
            e.HasIndex(x => new { x.AttemptId, x.QuestionId });
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SelectedOption).WithMany().HasForeignKey(x => x.SelectedOptionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WordNote>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(100);
            e.HasIndex(x => x.ProcessedAt);
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Attempt).WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Vocabulary).WithMany().HasForeignKey(x => x.VocabularyId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<SentenceSet>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Source).HasMaxLength(200);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Level);
            e.HasMany(x => x.Sentences).WithOne(x => x.Set).HasForeignKey(x => x.SetId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Sentence>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(300);
            e.Property(x => x.Meaning).HasMaxLength(300);
            e.Property(x => x.Prefix).HasMaxLength(200);
            e.Property(x => x.Suffix).HasMaxLength(200);
            e.Property(x => x.Context).HasMaxLength(300);
            e.Property(x => x.ContextMeaning).HasMaxLength(300);
            e.Property(x => x.Reading).HasMaxLength(300);
            e.Property(x => x.Grammar).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.Alternatives)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<List<string>>>(v, (JsonSerializerOptions?)null) ?? new List<List<string>>(),
                    NestedListComparer);
            e.HasIndex(x => x.Text).IsUnique();
            e.HasIndex(x => new { x.SetId, x.Order });
            e.HasMany(x => x.Results).WithOne(x => x.Sentence).HasForeignKey(x => x.SentenceId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SentenceResult>(e => e.HasIndex(x => new { x.SentenceId, x.CompletedAt }));

        b.Entity<PracticeAnswer>(e =>
        {
            e.HasIndex(x => x.QuestionId);
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SelectedOption).WithMany().HasForeignKey(x => x.SelectedOptionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<AttemptAnswer>(e =>
        {
            e.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique();
            e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SelectedOption).WithMany().HasForeignKey(x => x.SelectedOptionId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
