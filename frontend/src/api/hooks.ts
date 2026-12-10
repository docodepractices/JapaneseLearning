import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './client'
import type {
  AnswerResult,
  Attempt,
  ContentSyncResult,
  AttemptResult,
  AttemptSummary,
  ExamDetail,
  ExamImportResult,
  ExamSummary,
  Flashcard,
  FlashcardStats,
  JlptLevel,
  MistakeAnswerResult,
  MistakeReview,
  PagedResult,
  PracticeAnswerResult,
  PracticeQuestion,
  PracticeSummary,
  QuestionSection,
  ReviewRating,
  SentenceSetDetail,
  SentenceSetSummary,
  VocabularyImportResult,
  WordNote,
} from './types'

export const keys = {
  exams: (level?: JlptLevel) => ['exams', level ?? 'all'] as const,
  exam: (id: number) => ['exam', id] as const,
  attempts: (filter: object) => ['attempts', filter] as const,
  attempt: (id: number) => ['attempt', id] as const,
  attemptResult: (id: number) => ['attempt', id, 'result'] as const,
  mistakes: (id: number) => ['attempt', id, 'mistakes'] as const,
  flashcards: (filter: object) => ['flashcards', 'list', filter] as const,
  dueCards: ['flashcards', 'due'] as const,
  stats: ['flashcards', 'stats'] as const,
  practiceSummary: (level?: JlptLevel) => ['practice', 'summary', level ?? 'all'] as const,
  practiceSession: (filter: object) => ['practice', 'session', filter] as const,
  wordNotes: (filter: object) => ['word-notes', filter] as const,
  sentenceSets: (level?: JlptLevel) => ['sentence-sets', 'list', level ?? 'all'] as const,
  sentenceSet: (id: number) => ['sentence-sets', id] as const,
}

// ---------- Đề thi ----------

export const useExams = (level?: JlptLevel) =>
  useQuery({ queryKey: keys.exams(level), queryFn: () => api.get<ExamSummary[]>(`/exams${qs({ level })}`) })

export const useExam = (id: number) =>
  useQuery({ queryKey: keys.exam(id), queryFn: () => api.get<ExamDetail>(`/exams/${id}`) })

export const useAttempts = (filter: { examId?: number; mistakesPending?: boolean; pageSize?: number }) =>
  useQuery({
    queryKey: keys.attempts(filter),
    queryFn: () => api.get<PagedResult<AttemptSummary>>(`/attempts${qs(filter)}`),
  })

export const useAttempt = (id: number) =>
  useQuery({ queryKey: keys.attempt(id), queryFn: () => api.get<Attempt>(`/attempts/${id}`) })

export const useAttemptResult = (id: number) =>
  useQuery({ queryKey: keys.attemptResult(id), queryFn: () => api.get<AttemptResult>(`/attempts/${id}/result`) })

export const useMistakes = (id: number) =>
  useQuery({ queryKey: keys.mistakes(id), queryFn: () => api.get<MistakeReview>(`/attempts/${id}/mistakes`) })

export function useStartAttempt() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (examId: number) => api.post<Attempt>(`/exams/${examId}/attempts`),
    onSuccess: (attempt) => {
      qc.setQueryData(keys.attempt(attempt.id), attempt)
      qc.invalidateQueries({ queryKey: ['attempts'] })
      qc.invalidateQueries({ queryKey: keys.exam(attempt.examId) })
    },
  })
}

export function useAnswer(attemptId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (body: { questionId: number; selectedOptionId: number }) =>
      api.post<AnswerResult>(`/attempts/${attemptId}/answers`, body),
    onSuccess: (result) => {
      // Gắn kết quả vào câu hỏi trong cache, không cần tải lại cả lượt làm.
      qc.setQueryData<Attempt>(keys.attempt(attemptId), (old) =>
        old && {
          ...old,
          answeredCount: old.answeredCount + 1,
          correctCount: old.correctCount + (result.isCorrect ? 1 : 0),
          questions: old.questions.map((q) => (q.question.id === result.questionId ? { ...q, result } : q)),
        },
      )
    },
  })
}

export function useCompleteAttempt(attemptId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: () => api.post<AttemptResult>(`/attempts/${attemptId}/complete`),
    onSuccess: (result) => {
      qc.setQueryData(keys.attemptResult(attemptId), result)
      qc.invalidateQueries({ queryKey: keys.attempt(attemptId) })
      qc.invalidateQueries({ queryKey: ['attempts'] })
      qc.invalidateQueries({ queryKey: ['exams'] })
      qc.invalidateQueries({ queryKey: keys.exam(result.attempt.examId) })
      qc.invalidateQueries({ queryKey: ['practice', 'summary'] })
    },
  })
}

export function useAnswerMistake(attemptId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (body: { questionId: number; selectedOptionId: number }) =>
      api.post<MistakeAnswerResult>(`/attempts/${attemptId}/mistakes/answers`, body),
    onSuccess: (r) => {
      qc.invalidateQueries({ queryKey: ['practice', 'summary'] })
      if (r.resolved) {
        // % trong lịch sử làm bài tăng theo từng câu được sửa.
        qc.invalidateQueries({ queryKey: ['attempts'] })
        qc.invalidateQueries({ queryKey: ['exam'] })
      }
      if (r.allResolved) qc.invalidateQueries({ queryKey: keys.attemptResult(attemptId) })
    },
  })
}

// ---------- Ôn câu sai theo lịch sử ----------

export const usePracticeSummary = (level?: JlptLevel) =>
  useQuery({
    queryKey: keys.practiceSummary(level),
    queryFn: () => api.get<PracticeSummary>(`/practice/summary${qs({ level })}`),
  })

/** Một phiên ôn: lấy 1 lần rồi giữ nguyên (thứ tự đáp án xáo ngẫu nhiên phía server). */
export const usePracticeSession = (
  filter: { level?: JlptLevel; section?: QuestionSection; limit?: number },
  nonce: number,
) =>
  useQuery({
    queryKey: keys.practiceSession({ ...filter, nonce }),
    queryFn: () => api.get<PracticeQuestion[]>(`/practice/questions${qs(filter)}`),
    staleTime: Infinity,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

export function usePracticeAnswer() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (body: { questionId: number; selectedOptionId: number }) =>
      api.post<PracticeAnswerResult>('/practice/answers', body),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['practice', 'summary'] }),
  })
}

// ---------- Flashcard ----------

export const useFlashcards = (filter: { q?: string; level?: JlptLevel; page?: number; pageSize?: number }) =>
  useQuery({
    queryKey: keys.flashcards(filter),
    queryFn: () => api.get<PagedResult<Flashcard>>(`/flashcards${qs(filter)}`),
    placeholderData: (prev) => prev,
  })

export const useDueCards = () =>
  useQuery({
    queryKey: keys.dueCards,
    queryFn: () => api.get<Flashcard[]>('/flashcards/due?limit=100'),
    // Phiên ôn tập tự quản lý hàng đợi; không tự tải lại giữa chừng.
    staleTime: Infinity,
    refetchOnWindowFocus: false,
  })

export const useFlashcardStats = () =>
  useQuery({
    queryKey: keys.stats,
    queryFn: () => api.get<FlashcardStats>(`/flashcards/stats${qs({ tzOffsetMinutes: -new Date().getTimezoneOffset() })}`),
  })

/** Thêm/gỡ một từ khỏi bộ flashcard. Trả về flashcardId mới (null nếu đã gỡ). */
export function useToggleFlashcard() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: async (v: { vocabularyId: number; flashcardId: number | null; sourceQuestionId?: number }) => {
      if (v.flashcardId !== null) {
        await api.delete(`/flashcards/${v.flashcardId}`)
        return null
      }
      const card = await api.post<Flashcard>('/flashcards', {
        vocabularyId: v.vocabularyId,
        sourceQuestionId: v.sourceQuestionId,
      })
      return card.id
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['flashcards'] })
      qc.invalidateQueries({ queryKey: ['attempt'], refetchType: 'none' })
    },
  })
}

export function useReviewCard() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: { id: number; rating: ReviewRating }) =>
      api.post<Flashcard>(`/flashcards/${v.id}/review`, { rating: v.rating }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: keys.stats })
      qc.invalidateQueries({ queryKey: ['flashcards', 'list'] })
    },
  })
}

export function useDeleteFlashcard() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => api.delete(`/flashcards/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['flashcards'] }),
  })
}

// ---------- Admin ----------

export function useImportExam() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (json: unknown) => api.post<ExamImportResult>('/admin/exams/import', json),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['exams'] }),
  })
}

/** Đồng bộ thư mục content (đề + từ vựng JSON trong repo) vào DB. */
export function useSyncContent() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: () => api.post<ContentSyncResult>('/admin/content/sync'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['exams'] })
      qc.invalidateQueries({ queryKey: ['flashcards'] })
      qc.invalidateQueries({ queryKey: ['sentence-sets'] })
    },
  })
}

// ---------- Ghép câu ----------

export const useSentenceSets = (level?: JlptLevel) =>
  useQuery({
    queryKey: keys.sentenceSets(level),
    queryFn: () => api.get<SentenceSetSummary[]>(`/sentence-sets${qs({ level })}`),
  })

export const useSentenceSet = (id: number) =>
  useQuery({
    queryKey: keys.sentenceSet(id),
    queryFn: () => api.get<SentenceSetDetail>(`/sentence-sets/${id}`),
    // Hàng đợi câu của lượt chơi giữ trong state, không cần tự tải lại khi quay lại cửa sổ.
    refetchOnWindowFocus: false,
  })

export function useSentenceResult() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: { id: number; mistakes: number }) => api.post<void>(`/sentences/${v.id}/results`, { mistakes: v.mistakes }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['sentence-sets'] }),
  })
}

export function useDeleteExam() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => api.delete(`/admin/exams/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['exams'] }),
  })
}

export const exportExam = (id: number) => api.get<unknown>(`/admin/exams/${id}/export`)

// ---------- Từ mới ----------

export const useWordNotes = (filter: { status?: 'pending' | 'processed' | 'all'; attemptId?: number } = {}) =>
  useQuery({
    queryKey: keys.wordNotes(filter),
    queryFn: () => api.get<WordNote[]>(`/word-notes${qs(filter)}`),
  })

export function useAddWordNote() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (body: { text: string; questionId?: number; attemptId?: number }) =>
      api.post<WordNote>('/word-notes', body),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['word-notes'] }),
  })
}

export function useDeleteWordNote() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => api.delete(`/word-notes/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['word-notes'] }),
  })
}

export function useImportVocabularies() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (body: unknown) => api.post<VocabularyImportResult>('/vocabularies/import', body),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['word-notes'] })
      qc.invalidateQueries({ queryKey: ['flashcards'] })
    },
  })
}
