import { Link } from 'react-router'
import type { ExamSummary, JlptLevel } from '../api/types'
import { LEVELS, percent } from '../lib/format'
import { ExamCode } from './ui'

export function LevelTabs({
  exams,
  value,
  onChange,
}: {
  exams: ExamSummary[]
  value: JlptLevel
  onChange: (l: JlptLevel) => void
}) {
  return (
    <div role="tablist" className="grid grid-cols-5 gap-1 rounded-xl bg-stone-100 p-1">
      {LEVELS.map((l) => {
        const count = exams.filter((e) => e.level === l).length
        const active = value === l
        return (
          <button
            key={l}
            role="tab"
            aria-selected={active}
            onClick={() => onChange(l)}
            className={`rounded-lg px-2 py-2 text-center transition-colors ${
              active ? 'bg-ink text-white shadow-sm' : 'text-stone-600 hover:bg-white'
            }`}
          >
            <span className="block text-base font-bold">{l}</span>
            <span className={`block text-[11px] ${active ? 'text-stone-300' : 'text-stone-400'}`}>{count} đề</span>
          </button>
        )
      })}
    </div>
  )
}

export function ExamRow({ exam: e }: { exam: ExamSummary }) {
  return (
    <Link
      to={e.inProgressAttemptId ? `/attempts/${e.inProgressAttemptId}` : `/exams/${e.id}`}
      className="group flex items-center gap-3 rounded-xl bg-white px-4 py-3 ring-1 ring-stone-200 transition-colors hover:ring-shu-500"
    >
      <ExamCode code={e.code} />
      <div className="min-w-0 flex-1">
        <p className="truncate font-medium group-hover:text-shu-700">{e.title}</p>
        <p className="text-xs text-stone-400">
          {e.questionCount} câu{e.durationMinutes && ` · ${e.durationMinutes} phút`}
          {e.completedAttempts > 0 && ` · ${e.completedAttempts} lượt`}
        </p>
      </div>
      <ExamStatus exam={e} />
    </Link>
  )
}

function ExamStatus({ exam: e }: { exam: ExamSummary }) {
  if (e.inProgressAttemptId)
    return <span className="shrink-0 rounded-full bg-shu-50 px-2.5 py-0.5 text-xs font-semibold text-shu-700 ring-1 ring-shu-200">Làm tiếp →</span>
  if (e.bestCorrectCount === null) return <span className="shrink-0 text-xs text-stone-400">Chưa làm</span>
  return (
    <span className="shrink-0 text-right">
      <span className="block text-sm font-bold text-emerald-700">{percent(e.bestCorrectCount, e.questionCount)}%</span>
      <span className="block text-[11px] text-stone-400">cao nhất</span>
    </span>
  )
}
