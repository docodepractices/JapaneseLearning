import { useState } from 'react'
import { useParams } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { keys, useAnswerMistake, useMistakes } from '../api/hooks'
import type { MistakeAnswerResult, MistakeReview, Question } from '../api/types'
import { QuestionView } from '../components/QuestionView'
import { Button, Card, ErrorBox, LinkButton, ProgressBar, Spinner } from '../components/ui'
import { percent } from '../lib/format'

/**
 * Sửa câu sai: lần lượt làm lại các câu sai/bỏ trống. Chọn sai → xem giải thích,
 * câu được đưa xuống cuối hàng đợi với thứ tự đáp án mới. Xong khi mọi câu đều đúng.
 */
export function MistakesPage() {
  const id = Number(useParams().id)
  const { data, isLoading, error } = useMistakes(id)

  if (isLoading) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />
  return <MistakesSession attemptId={id} review={data} />
}

function MistakesSession({ attemptId, review }: { attemptId: number; review: MistakeReview }) {
  const qc = useQueryClient()
  const answer = useAnswerMistake(attemptId)

  // Hàng đợi id câu chưa sửa; câu sai sẽ được đẩy xuống cuối.
  const [queue, setQueue] = useState(() => review.items.filter((i) => !i.resolved).map((i) => i.question.id))
  const [resolved, setResolved] = useState(review.resolvedCount)
  // Giữ nguyên câu hỏi đang hiển thị (thứ tự đáp án) trong lúc xem kết quả.
  const [shown, setShown] = useState<{ question: Question; outcome: MistakeAnswerResult } | null>(null)

  const total = review.mistakeCount
  const done = queue.length === 0 && !shown

  if (done || total === 0) {
    return (
      <Card className="mx-auto max-w-xl text-center">
        <p className="text-5xl">🎉</p>
        <h1 className="mt-3 text-2xl font-bold">Hoàn thành!</h1>
        <p className="mt-2 text-stone-600">
          {total === 0 ? 'Lượt làm này không có câu sai nào.' : `Bạn đã sửa xong cả ${total} câu sai.`}
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <LinkButton to="/flashcards/review">Ôn từ vựng đã lưu</LinkButton>
          <LinkButton to={`/attempts/${attemptId}/result`} variant="secondary">
            Xem kết quả
          </LinkButton>
        </div>
      </Card>
    )
  }

  const currentItem = review.items.find((i) => i.question.id === queue[0])
  const question = shown?.question ?? currentItem?.question
  if (!question) return <Spinner />

  const next = async () => {
    if (!shown) return
    const qid = shown.question.id
    if (shown.outcome.resolved) {
      setQueue((q) => q.filter((x) => x !== qid))
    } else {
      // Tải lại để lấy thứ tự đáp án mới cho câu vừa sai, rồi đẩy xuống cuối hàng đợi.
      await qc.invalidateQueries({ queryKey: keys.mistakes(attemptId) })
      setQueue((q) => [...q.filter((x) => x !== qid), qid])
    }
    setShown(null)
  }

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-4 flex items-end justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold">Sửa câu sai</h1>
          <p className="text-sm text-stone-500">Làm lại tới khi chọn đúng tất cả.</p>
        </div>
        <p className="text-sm font-semibold">
          Đã sửa {resolved}/{total}
        </p>
      </div>
      <ProgressBar value={percent(resolved, total)} tone="emerald" />

      <div className="mt-6 rounded-2xl bg-white p-6 shadow-sm ring-1 ring-stone-200 sm:p-8">
        <QuestionView
          key={`${question.id}-${currentItem?.retryCount ?? 0}`}
          question={question}
          result={shown?.outcome.result ?? null}
          wordNotes={{ attemptId }}
          pending={answer.isPending}
          onAnswer={(optionId) =>
            answer.mutate(
              { questionId: question.id, selectedOptionId: optionId },
              {
                onSuccess: (outcome) => {
                  setShown({ question, outcome })
                  if (outcome.resolved) setResolved(total - outcome.remainingCount)
                },
              },
            )
          }
          header={
            <span className="font-semibold text-ink">
              Câu {question.order}
              {!!currentItem?.retryCount && (
                <span className="ml-2 font-normal text-amber-700">· đã làm lại {currentItem.retryCount} lần</span>
              )}
            </span>
          }
        />
        {answer.error && (
          <div className="mt-4">
            <ErrorBox error={answer.error} />
          </div>
        )}

        {shown && (
          <div className="mt-8 flex items-center justify-between border-t border-stone-100 pt-5">
            <p className={`text-sm font-semibold ${shown.outcome.resolved ? 'text-emerald-700' : 'text-amber-700'}`}>
              {shown.outcome.resolved
                ? shown.outcome.allResolved
                  ? 'Câu cuối cùng đã được sửa!'
                  : `Đã sửa. Còn ${shown.outcome.remainingCount} câu.`
                : 'Câu này sẽ quay lại sau với thứ tự đáp án khác.'}
            </p>
            <Button onClick={next} autoFocus>
              {shown.outcome.allResolved ? 'Hoàn thành' : 'Tiếp tục →'}
            </Button>
          </div>
        )}
      </div>
    </div>
  )
}
