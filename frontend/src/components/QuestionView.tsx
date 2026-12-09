import { useEffect, useRef } from 'react'
import type { AnswerResult, Question } from '../api/types'
import { SECTION_LABEL } from '../lib/format'
import { NewWordsBox } from './NewWordsBox'
import { RichText } from './RichText'
import { VocabularyPanel } from './VocabularyPanel'

interface Props {
  question: Question
  /** Kết quả sau khi trả lời; null = chưa trả lời. */
  result: AnswerResult | null
  onAnswer?: (optionId: number) => void
  pending?: boolean
  header?: React.ReactNode
  /** Hiện ô ghi từ mới (kèm lượt làm nếu có). */
  wordNotes?: { attemptId?: number }
}

/**
 * Hiển thị một câu hỏi. Đáp án được đánh số theo thứ tự trong mảng options
 * (ở chế độ sửa câu sai, backend đã xáo thứ tự). Phím 1–4 để chọn nhanh.
 */
export function QuestionView({ question, result, onAnswer, pending, header, wordNotes }: Props) {
  const rootRef = useRef<HTMLDivElement>(null)
  const canAnswer = !result && !!onAnswer && !pending
  const review = new Map(result?.options.map((o) => [o.id, o]))

  useEffect(() => {
    if (!canAnswer) return
    const onKey = (e: KeyboardEvent) => {
      if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
      const idx = Number(e.key) - 1
      const opt = question.options[idx]
      if (opt) onAnswer!(opt.id)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [canAnswer, onAnswer, question.options])

  const section = SECTION_LABEL[question.section]

  return (
    <div ref={rootRef}>
      <div className="mb-4 flex items-center gap-2 text-sm text-stone-500">
        {header}
        <span className="rounded-md bg-stone-100 px-2 py-0.5 font-medium text-stone-600">
          <span lang="ja">{section.jp}</span> · {section.vi}
        </span>
      </div>

      {question.passage && (
        <div className="mb-5 rounded-xl border-l-4 border-stone-300 bg-stone-50 p-4 text-lg leading-loose">
          <RichText text={question.passage} />
        </div>
      )}

      <p className="mb-6 text-xl leading-relaxed font-medium sm:text-2xl">
        <RichText text={question.content} />
      </p>

      <div className="grid gap-3">
        {question.options.map((opt, i) => {
          const r = review.get(opt.id)
          const selected = result?.selectedOptionId === opt.id
          let style = 'bg-white ring-stone-200 hover:ring-shu-500 hover:bg-shu-50'
          let mark: string | null = null
          if (result) {
            if (r?.isCorrect) {
              style = 'bg-emerald-50 ring-emerald-500 ring-2'
              mark = '✓'
            } else if (selected) {
              style = 'bg-rose-50 ring-rose-400 ring-2'
              mark = '✗'
            } else {
              style = 'bg-white ring-stone-200 opacity-70'
            }
          }
          return (
            <button
              key={opt.id}
              type="button"
              disabled={!canAnswer}
              onClick={() => onAnswer?.(opt.id)}
              className={`group flex w-full items-start gap-3 rounded-xl p-4 text-left ring-1 transition-all disabled:cursor-default ${style}`}
            >
              <span
                className={`flex size-7 shrink-0 items-center justify-center rounded-full text-sm font-bold ${
                  mark === '✓'
                    ? 'bg-emerald-600 text-white'
                    : mark === '✗'
                      ? 'bg-rose-500 text-white'
                      : 'bg-stone-100 text-stone-600 group-enabled:group-hover:bg-shu-600 group-enabled:group-hover:text-white'
                }`}
              >
                {mark ?? i + 1}
              </span>
              <span className="flex-1">
                <span lang="ja" className="text-lg">
                  {opt.content}
                </span>
                {r?.explanation && <span className="mt-1 block text-sm text-stone-600">{r.explanation}</span>}
              </span>
            </button>
          )
        })}
      </div>

      {result && (
        <>
          <div
            className={`mt-6 rounded-xl p-4 ring-1 ${
              result.isCorrect ? 'bg-emerald-50 ring-emerald-200' : 'bg-amber-50 ring-amber-200'
            }`}
          >
            <p className={`font-bold ${result.isCorrect ? 'text-emerald-800' : 'text-amber-900'}`}>
              {result.isCorrect ? 'Chính xác!' : 'Chưa đúng'} – Giải thích
            </p>
            <p className="mt-1 leading-relaxed whitespace-pre-line text-stone-800">{result.explanation}</p>
          </div>
          <VocabularyPanel
            key={`${question.id}-${result.selectedOptionId}`}
            vocabularies={result.vocabularies}
            sourceQuestionId={question.id}
          />
        </>
      )}
      {wordNotes && <NewWordsBox questionId={question.id} attemptId={wordNotes.attemptId} container={rootRef} />}
    </div>
  )
}
