import { Link } from 'react-router'
import type { AttemptSummary } from '../api/types'
import { formatDateTime, percent } from '../lib/format'
import { ExamCode } from './ui'

/**
 * Một dòng lịch sử làm đề. % = câu đúng (lần đầu + đã sửa) / tổng số câu.
 * Bấm vào: đang làm → làm tiếp; còn câu sai → sửa câu sai; đã đủ 100% → xem kết quả.
 */
export function AttemptHistoryItem({ attempt: a, showTitle = false }: { attempt: AttemptSummary; showTitle?: boolean }) {
  const done = !!a.mistakesResolvedAt
  const correctNow = done ? a.totalQuestions : a.correctCount + a.resolvedMistakeCount
  const pct = a.completedAt ? percent(correctNow, a.totalQuestions) : null
  const to = !a.completedAt ? `/attempts/${a.id}` : done ? `/attempts/${a.id}/result` : `/attempts/${a.id}/mistakes`
  const hint = !a.completedAt ? 'Làm tiếp' : done ? 'Xem kết quả' : 'Sửa câu sai'

  return (
    <Link to={to} title={hint} className="group block rounded-lg p-2 transition-colors hover:bg-stone-50">
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          {showTitle && (
            <p className="flex items-center gap-2 text-sm font-medium">
              <ExamCode code={a.examCode} />
              <span className="truncate">{a.examTitle}</span>
            </p>
          )}
          <p className="text-xs text-stone-400">
            {formatDateTime(a.startedAt)}
            {a.completedAt && !done && <> · lần đầu {percent(a.correctCount, a.totalQuestions)}%</>}
          </p>
        </div>
        {pct === null ? (
          <span className="shrink-0 rounded-full bg-stone-100 px-2.5 py-0.5 text-xs font-medium text-stone-600">Đang làm</span>
        ) : done ? (
          <span className="shrink-0 rounded-full bg-emerald-50 px-2.5 py-0.5 text-sm font-bold text-emerald-700 ring-1 ring-emerald-200">
            100% ✓
          </span>
        ) : (
          <span className="shrink-0 text-right">
            <span className="block text-sm font-bold text-shu-700">{pct}%</span>
            <span className="block text-[11px] text-stone-400 group-hover:text-shu-700">sửa câu sai →</span>
          </span>
        )}
      </div>
      {pct !== null && !done && (
        <div className="mt-1.5 h-1 overflow-hidden rounded-full bg-stone-200">
          <div className="h-full rounded-full bg-shu-500" style={{ width: `${pct}%` }} />
        </div>
      )}
    </Link>
  )
}
