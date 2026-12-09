import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { useAnswer, useAttempt, useCompleteAttempt } from '../api/hooks'
import type { Attempt } from '../api/types'
import { QuestionView } from '../components/QuestionView'
import { Button, ErrorBox, LevelBadge, ProgressBar, Spinner } from '../components/ui'
import { formatClock, percent } from '../lib/format'

/** Làm bài (khi chưa nộp) hoặc xem lại bài làm (khi đã nộp). */
export function AttemptPage() {
  const id = Number(useParams().id)
  const { data: attempt, isLoading, error } = useAttempt(id)

  if (isLoading) return <Spinner />
  if (error || !attempt) return <ErrorBox error={error} />
  return <AttemptView key={attempt.id} attempt={attempt} />
}

function AttemptView({ attempt }: { attempt: Attempt }) {
  const navigate = useNavigate()
  const answer = useAnswer(attempt.id)
  const complete = useCompleteAttempt(attempt.id)
  const reviewMode = attempt.completedAt !== null
  const total = attempt.questions.length

  const [index, setIndex] = useState(() => {
    const firstOpen = attempt.questions.findIndex((q) => !q.result)
    return reviewMode || firstOpen < 0 ? 0 : firstOpen
  })
  const current = attempt.questions[index]
  const isLast = index === total - 1
  const unanswered = total - attempt.answeredCount

  const submit = () => {
    if (unanswered > 0 && !confirm(`Còn ${unanswered} câu chưa trả lời (sẽ tính là sai). Nộp bài?`)) return
    complete.mutate(undefined, { onSuccess: () => navigate(`/attempts/${attempt.id}/result`) })
  }

  // Enter / → : sang câu tiếp theo khi câu hiện tại đã có kết quả.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
      if ((e.key === 'Enter' || e.key === 'ArrowRight') && (current.result || reviewMode) && !isLast) setIndex((i) => i + 1)
      if (e.key === 'ArrowLeft' && index > 0) setIndex((i) => i - 1)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [current.result, reviewMode, isLast, index])

  return (
    <div className="grid gap-6 lg:grid-cols-[1fr_240px]">
      <div>
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2">
            <LevelBadge level={attempt.level} />
            <h1 className="font-bold">{attempt.examTitle}</h1>
            {reviewMode && <span className="text-sm text-stone-500">· Xem lại bài làm</span>}
          </div>
          {!reviewMode && <Timer startedAt={attempt.startedAt} durationMinutes={attempt.durationMinutes} />}
        </div>
        <ProgressBar value={percent(attempt.answeredCount, total)} />

        <div className="mt-6 rounded-2xl bg-white p-6 shadow-sm ring-1 ring-stone-200 sm:p-8">
          {reviewMode && !current.result ? (
            <>
              <QuestionView
                question={current.question}
                result={null}
                header={<QuestionNo n={index + 1} total={total} />}
                wordNotes={{ attemptId: attempt.id }}
              />
              <p className="mt-4 rounded-lg bg-stone-100 p-3 text-sm text-stone-600">
                Câu này bị bỏ trống. Xem đáp án trong phần{' '}
                <Link to={`/attempts/${attempt.id}/mistakes`} className="font-semibold text-shu-700 underline">
                  sửa câu sai
                </Link>
                .
              </p>
            </>
          ) : (
            <QuestionView
              key={current.question.id}
              question={current.question}
              result={current.result}
              pending={answer.isPending}
              onAnswer={
                reviewMode
                  ? undefined
                  : (optionId) => answer.mutate({ questionId: current.question.id, selectedOptionId: optionId })
              }
              header={<QuestionNo n={index + 1} total={total} />}
              wordNotes={{ attemptId: attempt.id }}
            />
          )}
          {answer.error && (
            <div className="mt-4">
              <ErrorBox error={answer.error} />
            </div>
          )}

          <div className="mt-8 flex items-center justify-between border-t border-stone-100 pt-5">
            <Button variant="ghost" disabled={index === 0} onClick={() => setIndex(index - 1)}>
              ← Câu trước
            </Button>
            {!isLast ? (
              <Button variant={current.result ? 'primary' : 'secondary'} onClick={() => setIndex(index + 1)}>
                {current.result || reviewMode ? 'Câu tiếp theo →' : 'Bỏ qua →'}
              </Button>
            ) : reviewMode ? (
              <Link to={`/attempts/${attempt.id}/result`} className="text-sm font-semibold text-shu-700">
                Về trang kết quả →
              </Link>
            ) : (
              <Button onClick={submit} disabled={complete.isPending}>
                Nộp bài
              </Button>
            )}
          </div>
        </div>
      </div>

      <aside className="lg:sticky lg:top-20 lg:self-start">
        <div className="rounded-2xl bg-white p-4 ring-1 ring-stone-200">
          <p className="mb-3 text-sm font-semibold">
            Đã làm {attempt.answeredCount}/{total} · Đúng {attempt.correctCount}
          </p>
          <div className="grid grid-cols-6 gap-1.5 lg:grid-cols-5">
            {attempt.questions.map((q, i) => (
              <button
                key={q.question.id}
                onClick={() => setIndex(i)}
                className={`aspect-square rounded-lg text-sm font-semibold transition-colors ${
                  q.result
                    ? q.result.isCorrect
                      ? 'bg-emerald-100 text-emerald-800'
                      : 'bg-rose-100 text-rose-800'
                    : 'bg-stone-100 text-stone-600 hover:bg-stone-200'
                } ${i === index ? 'ring-2 ring-ink ring-offset-1' : ''}`}
              >
                {i + 1}
              </button>
            ))}
          </div>
          {!reviewMode && (
            <Button className="mt-4 w-full" variant="secondary" onClick={submit} disabled={complete.isPending}>
              Nộp bài
            </Button>
          )}
          <p className="mt-3 text-xs text-stone-400">Phím tắt: 1–4 chọn đáp án · Enter sang câu tiếp</p>
        </div>
      </aside>
    </div>
  )
}

const QuestionNo = ({ n, total }: { n: number; total: number }) => (
  <span className="font-semibold text-ink">
    Câu {n}
    <span className="font-normal text-stone-400">/{total}</span>
  </span>
)

function Timer({ startedAt, durationMinutes }: { startedAt: string; durationMinutes: number | null }) {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(t)
  }, [])
  const elapsed = (now - new Date(startedAt).getTime()) / 1000
  if (!durationMinutes) return <span className="font-mono text-sm text-stone-500">⏱ {formatClock(elapsed)}</span>
  const remaining = durationMinutes * 60 - elapsed
  return (
    <span className={`font-mono text-sm font-semibold ${remaining < 0 ? 'text-rose-600' : remaining < 120 ? 'text-amber-600' : 'text-stone-600'}`}>
      ⏱ {remaining < 0 ? `Hết giờ ${formatClock(-remaining)}` : formatClock(remaining)}
    </span>
  )
}
