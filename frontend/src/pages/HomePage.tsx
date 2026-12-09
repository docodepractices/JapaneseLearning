import { Link } from 'react-router'
import { useAttempts, useExams, useFlashcardStats } from '../api/hooks'
import { AttemptHistoryItem } from '../components/AttemptHistoryItem'
import { ExamRow, LevelTabs } from '../components/ExamPicker'
import { sortForPractice, useSelectedLevel } from '../lib/exams'
import { Card, EmptyState, ErrorBox, LinkButton, PageTitle, Spinner } from '../components/ui'

export function HomePage() {
  const stats = useFlashcardStats()
  const recent = useAttempts({ pageSize: 5 })

  return (
    <>
      <PageTitle title="おかえり！Chào mừng trở lại" subtitle="Hôm nay học gì nào?" />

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
            <ul className="mt-2 -mx-2 space-y-1">
              {recent.data.items.map((a) => (
                <li key={a.id}>
                  <AttemptHistoryItem attempt={a} showTitle />
                </li>
              ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-stone-500">Chưa làm đề nào.</p>
          )}
        </Card>
      </div>

      <ExamSection />
    </>
  )
}

const HOME_LIMIT = 8

/** Chọn đề theo cấp độ N5–N1; ưu tiên đề đang làm dở, rồi đề chưa làm. */
function ExamSection() {
  const { data, isLoading, error } = useExams()
  const [level, setLevel] = useSelectedLevel()
  const list = sortForPractice((data ?? []).filter((e) => e.level === level))

  return (
    <section className="mt-10">
      <div className="mb-4 flex items-end justify-between gap-4">
        <h2 className="text-lg font-bold">Đề luyện tập</h2>
        <Link to={`/exams?level=${level}`} className="text-sm font-semibold text-shu-700 hover:underline">
          Tất cả đề {level} →
        </Link>
      </div>
      {isLoading ? (
        <Spinner />
      ) : error ? (
        <ErrorBox error={error} />
      ) : (
        <>
          <LevelTabs exams={data ?? []} value={level} onChange={setLevel} />
          {list.length === 0 ? (
            <div className="mt-4">
              <EmptyState title={`Chưa có đề ${level}`}>
                <p className="mt-2 text-sm text-stone-500">Nhờ Claude soạn đề {level} rồi nhập ở trang Quản lý đề.</p>
              </EmptyState>
            </div>
          ) : (
            <div className="mt-4 grid gap-2 md:grid-cols-2">
              {list.slice(0, HOME_LIMIT).map((e) => (
                <ExamRow key={e.id} exam={e} />
              ))}
            </div>
          )}
          {list.length > HOME_LIMIT && (
            <Link to={`/exams?level=${level}`} className="mt-3 block text-center text-sm text-stone-500 hover:text-shu-700">
              + {list.length - HOME_LIMIT} đề {level} khác
            </Link>
          )}
        </>
      )}
    </section>
  )
}
