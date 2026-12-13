export type JlptLevel = 'N5' | 'N4' | 'N3' | 'N2' | 'N1'
export type QuestionSection = 'Kanji' | 'Vocabulary' | 'Grammar' | 'Reading'

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface Vocabulary {
  id: number
  term: string
  reading: string
  romaji: string | null
  hanViet: string | null
  meaning: string
  wordType: string | null
  level: JlptLevel | null
  example: string | null
  exampleReading: string | null
  exampleMeaning: string | null
  /** Từ gốc của từ ngoại lai (katakana), vd "coffee". */
  origin: string | null
  note: string | null
  /** Khác null nếu từ đã có trong bộ flashcard. */
  flashcardId: number | null
}

export interface ExamSummary {
  id: number
  /** Mã đề, vd "N3-0001". */
  code: string
  title: string
  description: string | null
  level: JlptLevel
  durationMinutes: number | null
  questionCount: number
  completedAttempts: number
  bestCorrectCount: number | null
  inProgressAttemptId: number | null
}

export interface ExamDetail {
  id: number
  code: string
  title: string
  description: string | null
  level: JlptLevel
  durationMinutes: number | null
  questionCount: number
  sections: { section: QuestionSection; questionCount: number }[]
  recentAttempts: AttemptSummary[]
}

export interface Option {
  id: number
  order: number
  content: string
}

export interface Question {
  id: number
  order: number
  section: QuestionSection
  passage: string | null
  content: string
  options: Option[]
}

export interface OptionReview extends Option {
  isCorrect: boolean
  explanation: string | null
}

export interface AnswerResult {
  questionId: number
  selectedOptionId: number
  isCorrect: boolean
  correctOptionId: number
  explanation: string
  options: OptionReview[]
  vocabularies: Vocabulary[]
}

export interface AttemptSummary {
  id: number
  examId: number
  examCode: string
  examTitle: string
  level: JlptLevel
  startedAt: string
  completedAt: string | null
  totalQuestions: number
  answeredCount: number
  correctCount: number
  mistakeCount: number
  resolvedMistakeCount: number
  mistakesResolvedAt: string | null
}

export interface Attempt extends Omit<AttemptSummary, 'examTitle'> {
  examTitle: string
  durationMinutes: number | null
  questions: { question: Question; result: AnswerResult | null }[]
}

export interface AttemptResult {
  attempt: AttemptSummary
  sections: { section: QuestionSection; correct: number; total: number }[]
}

export interface MistakeItem {
  question: Question
  firstSelectedOptionId: number | null
  retryCount: number
  resolved: boolean
}

export interface MistakeReview {
  attemptId: number
  mistakeCount: number
  resolvedCount: number
  mistakesResolvedAt: string | null
  items: MistakeItem[]
}

export interface MistakeAnswerResult {
  result: AnswerResult
  resolved: boolean
  remainingCount: number
  allResolved: boolean
}

export interface Flashcard {
  id: number
  vocabulary: Vocabulary
  /** Số lần ôn chọn "Chưa nhớ". */
  forgotCount: number
  lastReviewedAt: string | null
  createdAt: string
  sourceQuestionId: number | null
  sourceExamId: number | null
}

export interface FlashcardStats {
  /** Số thẻ còn phải nhớ (thẻ đã nhớ bị xoá). */
  total: number
  new: number
  /** Đã từng chọn "Chưa nhớ" (thẻ vẫn còn). */
  forgotten: number
  reviewedToday: number
}

export interface ExamImportResult {
  examId: number
  code: string
  questionCount: number
  vocabulariesCreated: number
  vocabulariesUpdated: number
}

// ---------- Ôn câu sai theo lịch sử ----------

export interface PracticeSummary {
  /** Số câu từng sai và chưa đúng đủ 2 lần liên tiếp. */
  pending: number
  mastered: number
  sections: { section: QuestionSection; questionCount: number }[]
  levels: { level: JlptLevel; questionCount: number }[]
}

export interface PracticeQuestion {
  question: Question
  examId: number
  examCode: string
  examTitle: string
  level: JlptLevel
  wrongCount: number
  correctStreak: number
}

export interface PracticeAnswerResult {
  result: AnswerResult
  wrongCount: number
  correctStreak: number
  mastered: boolean
}

export interface VocabularyImportResult {
  vocabulariesCreated: number
  vocabulariesUpdated: number
  flashcardsAdded: number
  notesResolved: number
  items: { term: string; reading: string; vocabularyId: number; flashcardId: number | null; resolvedNoteIds: number[] }[]
}

export interface ContentSyncResult {
  root: string | null
  examsImported: string[]
  examsUnchanged: number
  vocabularyFiles: number
  vocabulariesCreated: number
  vocabulariesUpdated: number
  flashcardsAdded: number
  sentences: { sets: number; created: number; updated: number; removed: number }
  errors: string[]
}

// ---------- Ghép câu ----------

/** Conversation = giao tiếp (G), Jlpt = sắp xếp câu ★ (J), Pattern = mẫu câu (M). */
export type SentenceSetKind = 'Conversation' | 'Jlpt' | 'Pattern'
/** Độ khó do người soạn đánh giá theo ngữ pháp, văn phong và độ dài. */
export type SentenceDifficulty = 'Easy' | 'Medium' | 'Hard'

export interface Sentence {
  id: number
  order: number
  text: string
  meaning: string
  chunks: string[]
  alternatives: string[][]
  distractors: string[]
  prefix: string | null
  suffix: string | null
  /** Vị trí ô ★ (dạng JLPT). */
  star: number | null
  context: string | null
  contextMeaning: string | null
  reading: string | null
  grammar: string | null
  note: string | null
  playCount: number
  lastMistakes: number | null
}

export interface SentenceSetSummary {
  id: number
  code: string
  level: JlptLevel
  kind: SentenceSetKind
  difficulty: SentenceDifficulty
  title: string
  description: string | null
  total: number
  /** Đã ghép ít nhất một lần. */
  played: number
  /** Lần gần nhất không sai. */
  perfect: number
  /** Lần gần nhất còn sai. */
  pending: number
}

export interface SentenceSetDetail {
  set: SentenceSetSummary
  sentences: Sentence[]
}

// ---------- Ngữ pháp (đọc từ content/grammar/Nx.json) ----------

export interface GrammarExample {
  /** Câu tiếng Nhật, phần ngữ pháp viết __như thế này__. */
  ja: string
  vi: string
}

export interface GrammarUsage {
  meaning: string | null
  form: string | null
  examples: GrammarExample[]
}

export interface GrammarPoint {
  /** Mã dạng "N3-01". */
  id: string
  pattern: string
  meaning: string
  form: string | null
  group: string
  usages: GrammarUsage[]
  note: string | null
}

export interface GrammarBook {
  level: JlptLevel
  title: string
  description: string | null
  items: GrammarPoint[]
}
