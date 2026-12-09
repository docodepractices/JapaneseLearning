import { Link, useNavigate, useParams } from 'react-router'
import { useExam, useStartAttempt } from '../api/hooks'
import { Badge, Button, Card, ErrorBox, LevelBadge, LinkButton, PageTitle, Spinner } from '../components/ui'
import { SECTION_LABEL, formatDateTime, percent } from '../lib/format'

export function ExamDetailPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const { data: exam, isLoading, error } = useExam(id)
  const start = useStartAttempt()

  if (isLoading) return <Spinner />
  if (error || !exam) return <ErrorBox error={error} />

  const inProgress = exam.recentAttempts.find((a) => !a.completedAt)

  return (
    <>
      <PageTitle
        title={
          <span className="flex items-center gap-3">
            <LevelBadge level={exam.level} /> {exam.title}
          </span>
        }
        subtitle={exam.description}
      />

      <div className="grid gap-4 md:grid-cols-3">
        <Card className="md:col-span-2">
          <div className="flex flex-wrap gap-6">
            <Stat label="Số câu" value={exam.questionCount} />
            <Stat label="Thời gian gợi ý" value={exam.durationMinutes ? `${exam.durationMinutes} phút` : 'Tự do'} />
          </div>
          <ul className="mt-5 grid grid-cols-2 gap-2 sm:grid-cols-4">
            {exam.sections.map((s) => (
              <li key={s.section} className="rounded-xl bg-stone-50 p-3">
                <p lang="ja" className="text-lg font-bold">
                  {SECTION_LABEL[s.section].jp}
                </p>
                <p className="text-xs text-stone-500">
                  {SECTION_LABEL[s.section].vi} · {s.questionCount} câu
                </p>
              </li>
            ))}
          </ul>
          <div className="mt-6 flex flex-wrap gap-3">
            {inProgress && (
              <LinkButton to={`/attempts/${inProgress.id}`}>
                Tiếp tục lượt đang làm ({inProgress.answeredCount}/{inProgress.totalQuestions})
              </LinkButton>
            )}
            <Button
              variant={inProgress ? 'secondary' : 'primary'}
              disabled={start.isPending}
              onClick={() => start.mutate(id, { onSuccess: (a) => navigate(`/attempts/${a.id}`) })}
            >
              {start.isPending ? 'Đang tạo…' : inProgress ? 'Làm lượt mới' : 'Bắt đầu làm bài'}
            </Button>
          </div>
          {start.error && (
            <div className="mt-3">
              <ErrorBox error={start.error} />
            </div>
          )}
        </Card>

        <Card>
          <h2 className="text-sm font-medium text-stone-500">Lịch sử làm bài</h2>
          {exam.recentAttempts.length === 0 && <p className="mt-3 text-sm text-stone-500">Chưa có lượt làm nào.</p>}
          <ul className="mt-3 space-y-3">
            {exam.recentAttempts.map((a) => {
              const pending = a.completedAt && !a.mistakesResolvedAt
              return (
                <li key={a.id} className="text-sm">
                  <div className="flex items-center justify-between">
                    <span className="text-stone-500">{formatDateTime(a.startedAt)}</span>
                    {a.completedAt ? (
                      <Link to={`/attempts/${a.id}/result`} className="font-semibold hover:text-shu-700">
                        {a.correctCount}/{a.totalQuestions} ({percent(a.correctCount, a.totalQuestions)}%)
                      </Link>
                    ) : (
                      <Badge>Đang làm</Badge>
                    )}
                  </div>
                  {pending && (
                    <Link to={`/attempts/${a.id}/mistakes`} className="text-xs font-semibold text-amber-700 hover:underline">
                      Còn {a.mistakeCount - a.resolvedMistakeCount} câu sai chưa sửa →
                    </Link>
                  )}
                </li>
              )
            })}
          </ul>
        </Card>
      </div>
    </>
  )
}

function Stat({ label, value }: { label: string; value: React.ReactNode }) {
  return (
    <div>
      <p className="text-xs font-medium tracking-wide text-stone-500 uppercase">{label}</p>
      <p className="text-2xl font-bold">{value}</p>
    </div>
  )
}
