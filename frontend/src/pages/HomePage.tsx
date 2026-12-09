import { Link } from 'react-router'
import { useAttempts, useExams, useFlashcardStats, usePracticeSummary } from '../api/hooks'
import { Card, LevelBadge, LinkButton, PageTitle, Spinner } from '../components/ui'
import { formatDateTime, percent } from '../lib/format'

export function HomePage() {
  const stats = useFlashcardStats()
  const pending = useAttempts({ mistakesPending: true, pageSize: 5 })
  const recent = useAttempts({ pageSize: 5 })
  const exams = useExams()
  const practice = usePracticeSummary()

  return (
    <>
      <PageTitle title="おかえり！Chào mừng trở lại" subtitle="Hôm nay học gì nào?" />

      {!!pending.data?.items.length && (
        <Card tone="amber" className="mb-6">
          <h2 className="font-bold text-amber-900">Còn câu sai chưa sửa</h2>
          <p className="text-sm text-amber-800">Hoàn thành phần sửa câu sai để khắc sâu kiến thức.</p>
          <ul className="mt-3 divide-y divide-amber-200">
            {pending.data.items.map((a) => (
              <li key={a.id} className="flex items-center justify-between gap-4 py-2">
                <span className="text-sm">
                  <LevelBadge level={a.level} /> <span className="font-medium">{a.examTitle}</span> –{' '}
                  {a.mistakeCount - a.resolvedMistakeCount} câu còn lại
                </span>
                <LinkButton to={`/attempts/${a.id}/mistakes`} className="py-1.5">
                  Sửa ngay
                </LinkButton>
              </li>
            ))}
          </ul>
        </Card>
      )}

      <div className="grid gap-4 md:grid-cols-3">
        <Card className="md:col-span-2">
          <div className="flex items-start justify-between gap-4">
            <div>
              <p className="text-sm font-medium text-stone-500">Flashcard đến hạn ôn</p>
              <p className="mt-1 text-5xl font-bold tracking-tight">{stats.data?.dueNow ?? '–'}</p>
            </div>
            <LinkButton to="/flashcards/review" variant={stats.data?.dueNow ? 'primary' : 'secondary'}>
              Ôn tập ngay →
            </LinkButton>
          </div>
          <dl className="mt-6 grid grid-cols-4 gap-2 border-t border-stone-100 pt-4 text-center">
            {[
              ['Tổng số thẻ', stats.data?.total],
              ['Thẻ mới', stats.data?.new],
              ['Đã nhớ lâu', stats.data?.mature],
              ['Ôn hôm nay', stats.data?.reviewedToday],
            ].map(([label, value]) => (
              <div key={label as string}>
                <dd className="text-xl font-bold">{value ?? '–'}</dd>
                <dt className="text-xs text-stone-500">{label}</dt>
              </div>
            ))}
          </dl>
        </Card>

        <Card>
          <p className="text-sm font-medium text-stone-500">Lượt làm gần đây</p>
          {recent.isLoading ? (
            <Spinner />
          ) : recent.data?.items.length ? (
            <ul className="mt-3 space-y-2">
              {recent.data.items.map((a) => (
                <li key={a.id}>
                  <Link
                    to={a.completedAt ? `/attempts/${a.id}/result` : `/attempts/${a.id}`}
                    className="flex items-center justify-between gap-2 rounded-lg p-1.5 text-sm hover:bg-stone-50"
                  >
                    <span className="truncate">{a.examTitle}</span>
                    <span className="shrink-0 font-semibold">
                      {a.completedAt ? `${percent(a.correctCount, a.totalQuestions)}%` : 'Đang làm'}
                    </span>
                  </Link>
                  <p className="pl-1.5 text-xs text-stone-400">{formatDateTime(a.startedAt)}</p>
                </li>
              ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-stone-500">Chưa làm đề nào.</p>
          )}
        </Card>
      </div>

      {!!practice.data?.pending && (
        <Card className="mt-4 flex flex-wrap items-center justify-between gap-4">
          <div>
            <p className="text-sm font-medium text-stone-500">Câu từng làm sai cần ôn lại</p>
            <p className="mt-1 text-3xl font-bold">
              {practice.data.pending}
              <span className="ml-2 text-sm font-normal text-stone-500">· đã khắc phục {practice.data.mastered}</span>
            </p>
          </div>
          <LinkButton to="/practice" variant="secondary">
            Ôn câu sai →
          </LinkButton>
        </Card>
      )}

      <h2 className="mt-10 mb-4 text-lg font-bold">Đề luyện tập</h2>
      {exams.isLoading ? (
        <Spinner />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {exams.data?.slice(0, 4).map((e) => (
            <Link key={e.id} to={`/exams/${e.id}`} className="rounded-xl bg-white p-4 ring-1 ring-stone-200 hover:ring-shu-500">
              <div className="flex items-center gap-2">
                <LevelBadge level={e.level} />
                <span className="font-semibold">{e.title}</span>
              </div>
              <p className="mt-1 text-sm text-stone-500">{e.questionCount} câu</p>
            </Link>
          ))}
          <Link to="/exams" className="flex items-center justify-center rounded-xl p-4 text-sm font-semibold text-shu-700 ring-1 ring-stone-200 ring-dashed hover:bg-white">
            Xem tất cả đề →
          </Link>
        </div>
      )}
    </>
  )
}
