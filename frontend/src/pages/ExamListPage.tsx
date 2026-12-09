import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useExams } from '../api/hooks'
import type { ExamSummary, JlptLevel } from '../api/types'
import { ExamRow, LevelTabs } from '../components/ExamPicker'
import { useSelectedLevel } from '../lib/exams'
import { EmptyState, ErrorBox, PageTitle, Spinner } from '../components/ui'
import { LEVELS } from '../lib/format'

type StatusFilter = 'all' | 'todo' | 'done'

const STATUS: { value: StatusFilter; label: string; match: (e: ExamSummary) => boolean }[] = [
  { value: 'all', label: 'Tất cả', match: () => true },
  { value: 'todo', label: 'Chưa làm', match: (e) => e.completedAttempts === 0 },
  { value: 'done', label: 'Đã làm', match: (e) => e.completedAttempts > 0 },
]

export function ExamListPage() {
  const [params, setParams] = useSearchParams()
  const [saved, setSaved] = useSelectedLevel()
  const fromUrl = params.get('level')
  const level = fromUrl && (LEVELS as string[]).includes(fromUrl) ? (fromUrl as JlptLevel) : saved
  const [status, setStatus] = useState<StatusFilter>('all')
  const [q, setQ] = useState('')
  const { data, isLoading, error } = useExams()

  const selectLevel = (l: JlptLevel) => {
    setSaved(l)
    setParams({ level: l })
  }

  const keyword = q.trim().toLowerCase()
  const list = (data ?? [])
    .filter((e) => e.level === level)
    .filter(STATUS.find((s) => s.value === status)!.match)
    .filter((e) => !keyword || e.code.toLowerCase().includes(keyword) || e.title.toLowerCase().includes(keyword))
    .sort((a, b) => a.code.localeCompare(b.code))

  return (
    <>
      <PageTitle title="Luyện đề JLPT" subtitle="Chọn cấp độ, mỗi đề có mã dạng N2-0001." />

      {isLoading && <Spinner />}
      {error && <ErrorBox error={error} />}
      {data && (
        <>
          <LevelTabs exams={data} value={level} onChange={selectLevel} />

          <div className="mt-4 mb-4 flex flex-wrap items-center gap-2">
            {STATUS.map((s) => (
              <button
                key={s.value}
                onClick={() => setStatus(s.value)}
                className={`rounded-full px-3.5 py-1 text-sm font-semibold ring-1 transition-colors ${
                  status === s.value ? 'bg-ink text-white ring-ink' : 'bg-white text-stone-600 ring-stone-200 hover:ring-stone-400'
                }`}
              >
                {s.label}
              </button>
            ))}
            <input
              value={q}
              onChange={(e) => setQ(e.target.value)}
              placeholder="Tìm theo mã hoặc tên đề…"
              className="ml-auto w-full rounded-lg bg-white px-3 py-1.5 text-sm ring-1 ring-stone-200 outline-none focus:ring-2 focus:ring-shu-500 sm:w-64"
            />
          </div>

          {list.length === 0 ? (
            <EmptyState title={keyword || status !== 'all' ? 'Không có đề phù hợp' : `Chưa có đề ${level}`}>
              <p className="mt-2 text-sm text-stone-500">
                Nhờ Claude soạn đề rồi nhập ở trang{' '}
                <Link to="/admin" className="font-semibold text-shu-700 underline">
                  Quản lý đề
                </Link>
                .
              </p>
            </EmptyState>
          ) : (
            <div className="grid gap-2 md:grid-cols-2">
              {list.map((e) => (
                <ExamRow key={e.id} exam={e} />
              ))}
            </div>
          )}
        </>
      )}
    </>
  )
}
