import { useParams } from 'react-router'
import { useAttemptResult, useWordNotes } from '../api/hooks'
import { CopyPromptButton } from '../components/CopyPromptButton'
import { Card, ErrorBox, LevelBadge, LinkButton, ProgressBar, Spinner } from '../components/ui'
import { SECTION_LABEL, percent } from '../lib/format'

export function ResultPage() {
  const id = Number(useParams().id)
  const { data, isLoading, error } = useAttemptResult(id)
  const { data: newWords } = useWordNotes({ attemptId: id })

  if (isLoading) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />

  const a = data.attempt
  const score = percent(a.correctCount, a.totalQuestions)
  const remaining = a.mistakeCount - a.resolvedMistakeCount
  const needsFix = !!a.completedAt && !a.mistakesResolvedAt

  return (
    <div className="mx-auto max-w-2xl">
      <div className="mb-2 flex items-center gap-2 text-sm text-stone-500">
        <LevelBadge level={a.level} /> {a.examTitle}
      </div>

      <Card className="text-center">
        <p className="text-sm font-medium text-stone-500">Kết quả</p>
        <p className="mt-2 text-6xl font-bold tracking-tight">
          {a.correctCount}
          <span className="text-3xl text-stone-400">/{a.totalQuestions}</span>
        </p>
        <p className={`mt-1 text-lg font-semibold ${score >= 80 ? 'text-emerald-600' : score >= 50 ? 'text-amber-600' : 'text-rose-600'}`}>
          {score}% {score >= 80 ? '· Rất tốt!' : score >= 50 ? '· Khá ổn' : '· Cần cố gắng thêm'}
        </p>

        <ul className="mt-8 space-y-3 text-left">
          {data.sections.map((s) => (
            <li key={s.section}>
              <div className="mb-1 flex justify-between text-sm">
                <span>
                  <span lang="ja" className="font-semibold">
                    {SECTION_LABEL[s.section].jp}
                  </span>{' '}
                  <span className="text-stone-500">{SECTION_LABEL[s.section].vi}</span>
                </span>
                <span className="font-semibold">
                  {s.correct}/{s.total}
                </span>
              </div>
              <ProgressBar value={percent(s.correct, s.total)} tone="emerald" />
            </li>
          ))}
        </ul>
      </Card>

      {needsFix ? (
        <Card tone="amber" className="mt-4">
          <h2 className="text-lg font-bold text-amber-900">Bước tiếp theo: sửa {remaining} câu sai</h2>
          <p className="mt-1 text-sm text-amber-800">
            Làm lại các câu sai và bỏ trống cho tới khi chọn đúng. Thứ tự đáp án sẽ được xáo lại để bạn hiểu bài thay vì nhớ vị trí.
          </p>
          <LinkButton to={`/attempts/${a.id}/mistakes`} className="mt-4">
            Bắt đầu sửa câu sai →
          </LinkButton>
        </Card>
      ) : (
        a.mistakeCount > 0 && (
          <p className="mt-4 rounded-xl bg-emerald-50 p-4 text-center text-sm font-semibold text-emerald-800 ring-1 ring-emerald-200">
            ✓ Đã sửa xong toàn bộ {a.mistakeCount} câu sai
          </p>
        )
      )}

      {!!newWords?.length && (
        <Card className="mt-4 flex flex-wrap items-center justify-between gap-4">
          <div className="min-w-0">
            <h2 className="font-bold">Từ mới đã ghi ({newWords.length})</h2>
            <p lang="ja" className="mt-1 truncate text-stone-600">
              {newWords.map((n) => n.text).join('、')}
            </p>
          </div>
          <CopyPromptButton notes={newWords} variant="secondary" />
        </Card>
      )}

      <div className="mt-6 flex flex-wrap justify-center gap-3">
        <LinkButton to={`/attempts/${a.id}`} variant="secondary">
          Xem lại bài làm
        </LinkButton>
        <LinkButton to={`/exams/${a.examId}`} variant="secondary">
          Về trang đề
        </LinkButton>
        {!needsFix && (
          <LinkButton to="/flashcards/review" variant="secondary">
            Ôn flashcard
          </LinkButton>
        )}
      </div>
    </div>
  )
}
