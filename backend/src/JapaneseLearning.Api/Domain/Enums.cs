namespace JapaneseLearning.Api.Domain;

public enum JlptLevel { N5 = 5, N4 = 4, N3 = 3, N2 = 2, N1 = 1 }

/// <summary>Phần thi JLPT: 文字(Kanji) / 語彙(Từ vựng) / 文法(Ngữ pháp) / 読解(Đọc hiểu).</summary>
public enum QuestionSection { Kanji, Vocabulary, Grammar, Reading }

/// <summary>Mức tự đánh giá khi ôn flashcard (kiểu Anki).</summary>
public enum ReviewRating { Again, Hard, Good, Easy }
