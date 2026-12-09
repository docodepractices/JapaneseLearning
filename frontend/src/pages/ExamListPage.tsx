import { Link, useSearchParams } from 'react-router'
import { useExams } from '../api/hooks'
import type { JlptLevel } from '../api/types'
import { EmptyState, ErrorBox, LevelBadge, PageTitle, Spinner } from '../components/ui'
import { LEVELS } from '../lib/format'

export function ExamListPage() {
  const [params, setParams] = useSearchParams()
  const level = (params.get('level') as JlptLevel | null) ?? undefined
  const { data, isLoading, error } = useExams(level)

  return (
    <>
      <PageTitle title="Luyện đề JLPT" subtitle="Trả lời từng câu để xem ngay đáp án và giải thích." />

      <div className="mb-6 flex flex-wrap gap-2">
        {[undefined, ...LEVELS].map((l) => (
          <button
            key={l ?? 'all'}
            onClick={() => setParams(l ? { level: l } : {})}
            className={`rounded-full px-4 py-1.5 text-sm font-semibold ring-1 transition-colors ${
              level === l ? 'bg-ink text-white ring-ink' : 'bg-white text-stone-600 ring-stone-200 hover:ring-stone-400'
            }`}
          >
            {l ?? 'Tất cả'}
          </button>
        ))}
      </div>

      {isLoading && <Spinner />}
      {error && <ErrorBox error={error} />}
      {data && data.length === 0 && (
        <EmptyState title="Chưa có đề nào ở cấp độ này">
          Nhập đề mới ở trang <Link to="/admin" className="font-semibold text-shu-700 underline">Quản lý đề</Link>.
        </EmptyState>
      )}

      <div className="grid gap-4 sm:grid-cols-2">
        {data?.map((e) => (
          <Link
            key={e.id}
            to={`/exams/${e.id}`}
            className="group rounded-2xl bg-white p-5 shadow-sm ring-1 ring-stone-200 transition-all hover:-translate-y-0.5 hover:shadow-md hover:ring-shu-500"
          >
            <div className="flex items-center gap-2">
              <LevelBadge level={e.level} />
              <h2 className="font-bold group-hover:text-shu-700">{e.title}</h2>
            </div>
            {e.description && <p className="mt-2 line-clamp-2 text-sm text-stone-600">{e.description}</p>}
            <div className="mt-4 flex flex-wrap gap-x-4 gap-y-1 text-sm text-stone-500">
              <span>{e.questionCount} câu</span>
              {e.durationMinutes && <span>{e.durationMinutes} phút</span>}
              <span>{e.completedAttempts} lượt đã làm</span>
              {e.bestCorrectCount !== null && (
                <span className="font-semibold text-emerald-700">
                  Cao nhất {e.bestCorrectCount}/{e.questionCount}
                </span>
              )}
            </div>
          </Link>
        ))}
      </div>
    </>
  )
}
