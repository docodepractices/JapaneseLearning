import { useState } from 'react'
import { Link } from 'react-router'
import { useDeleteSentenceSet, useSentenceSets } from '../api/hooks'
import type { JlptLevel, SentenceSetKind, SentenceSetSummary } from '../api/types'
import { ConfirmDialog, EmptyState, ErrorBox, ExamCode, PageTitle, Spinner } from '../components/ui'
import { LEVELS } from '../lib/format'
import { DIFFICULTY_LABEL, KIND_LABEL, setStatus } from '../lib/sentenceGame'
import { useStored } from '../lib/useStored'

const KINDS: SentenceSetKind[] = ['Conversation', 'Jlpt', 'Pattern']
type KindFilter = SentenceSetKind | 'All'

export function SentencesPage() {
  const [level, setLevel] = useStored<JlptLevel>('sentence-level', LEVELS, 'N3')
  const [kind, setKind] = useStored<KindFilter>('sentence-kind', ['All', ...KINDS], 'All')
  const { data: sets, isLoading, error } = useSentenceSets()

  if (isLoading) return <Spinner />
  if (error || !sets) return <ErrorBox error={error} />

  const ofLevel = sets.filter((s) => s.level === level)
  const shown = ofLevel.filter((s) => kind === 'All' || s.kind === kind)

  return (
    <div className="mx-auto max-w-3xl">
      <PageTitle
        title="Ghép câu"
        subtitle="Chơi theo bộ: bấm các ô chữ theo đúng thứ tự để tạo thành câu tiếng Nhật."
      />

      <div role="tablist" className="grid grid-cols-5 gap-1 rounded-xl bg-stone-100 p-1">
        {LEVELS.map((l) => {
          const count = sets.filter((s) => s.level === l).length
          const active = level === l
          return (
            <button
              key={l}
              role="tab"
              aria-selected={active}
              onClick={() => setLevel(l)}
              className={`rounded-lg px-2 py-2 text-center transition-colors ${
                active ? 'bg-ink text-white shadow-sm' : 'text-stone-600 hover:bg-white'
              }`}
            >
              <span className="block text-base font-bold">{l}</span>
              <span className={`block text-[11px] ${active ? 'text-stone-300' : 'text-stone-400'}`}>{count} bộ</span>
            </button>
          )
        })}
      </div>

      <div className="mt-4 flex flex-wrap gap-2">
        {(['All', ...KINDS] as KindFilter[]).map((k) => {
          const active = kind === k
          const count = ofLevel.filter((s) => k === 'All' || s.kind === k).length
          return (
            <button
              key={k}
              onClick={() => setKind(k)}
              title={k === 'All' ? undefined : KIND_LABEL[k].hint}
              className={`rounded-full px-3.5 py-1.5 text-sm font-semibold ring-1 transition-colors ${
                active
                  ? 'bg-shu-600 text-white ring-shu-600'
                  : 'bg-white text-stone-600 ring-stone-300 hover:ring-stone-500'
              }`}
            >
              {k === 'All' ? 'Tất cả' : KIND_LABEL[k].vi} <span className="opacity-70">{count}</span>
            </button>
          )
        })}
      </div>
      {kind !== 'All' && <p className="mt-2 text-sm text-stone-500">{KIND_LABEL[kind].hint}.</p>}

      <div className="mt-4 space-y-2">
        {shown.map((s) => (
          <SetRow key={s.id} set={s} />
        ))}
        {shown.length === 0 && (
          <EmptyState title="Chưa có bộ nào">
            Nhờ Claude soạn thêm bộ vào <code>content/sentences/{level}/</code>.
          </EmptyState>
        )}
      </div>
    </div>
  )
}

function SetRow({ set: s }: { set: SentenceSetSummary }) {
  const status = setStatus(s)
  const [confirming, setConfirming] = useState(false)
  const remove = useDeleteSentenceSet()
  return (
    <div className="flex items-stretch gap-2">
      <Link
        to={`/sentences/${s.id}`}
        className="group flex min-w-0 flex-1 items-center gap-3 rounded-xl bg-white px-4 py-3 ring-1 ring-stone-200 transition-colors hover:ring-shu-500"
      >
        <ExamCode code={s.code} />
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <p className="truncate font-medium group-hover:text-shu-700">{s.title}</p>
            <span className="rounded-md bg-stone-100 px-1.5 py-0.5 text-[11px] font-semibold text-stone-600">
              {KIND_LABEL[s.kind].vi}
            </span>
            <span
              className={`rounded-md px-1.5 py-0.5 text-[11px] font-semibold ring-1 ${DIFFICULTY_LABEL[s.difficulty].tone}`}
            >
              {DIFFICULTY_LABEL[s.difficulty].vi}
            </span>
          </div>
          <p className="truncate text-xs text-stone-400">
            {s.total} câu{s.description && ` · ${s.description}`}
          </p>
        </div>
        <span className="shrink-0 text-right">
          {status === 'new' && <span className="text-xs text-stone-400">Chưa làm</span>}
          {status === 'progress' && (
            <span className="rounded-full bg-shu-50 px-2.5 py-0.5 text-xs font-semibold text-shu-700 ring-1 ring-shu-200">
              Làm tiếp {s.played}/{s.total}
            </span>
          )}
          {status === 'done' && (
            <>
              <span className="block text-sm font-bold text-emerald-700">
                {s.perfect}/{s.total} ✓
              </span>
              <span className={`block text-[11px] ${s.pending > 0 ? 'text-rose-600' : 'text-stone-400'}`}>
                {s.pending > 0 ? `${s.pending} câu còn sai` : 'không sai câu nào'}
              </span>
            </>
          )}
        </span>
      </Link>
      <button
        type="button"
        onClick={() => {
          remove.reset()
          setConfirming(true)
        }}
        title={`Xoá bộ ${s.code}`}
        aria-label={`Xoá bộ ${s.code}`}
        className="shrink-0 rounded-xl bg-white px-3 text-stone-400 ring-1 ring-stone-200 transition-colors hover:bg-rose-50 hover:text-rose-600 hover:ring-rose-300"
      >
        <svg
          viewBox="0 0 24 24"
          className="size-5"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.8"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden
        >
          <path d="M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6M10 11v6M14 11v6" />
        </svg>
      </button>
      <ConfirmDialog
        open={confirming}
        title={`Xoá bộ ${s.code}?`}
        confirmLabel="Xoá bộ"
        busy={remove.isPending}
        error={remove.error}
        onCancel={() => setConfirming(false)}
        onConfirm={() => remove.mutate(s.id, { onSuccess: () => setConfirming(false) })}
      >
        <p>
          <b className="text-ink">{s.title}</b> ({s.total} câu)
        </p>
        <p className="mt-2">
          Bộ câu, kết quả đã chơi và file{' '}
          <code>
            content/sentences/{s.level}/{s.code}-….json
          </code>{' '}
          sẽ bị xoá. Không hoàn tác được trong app (khôi phục bằng git nếu cần).
        </p>
      </ConfirmDialog>
    </div>
  )
}
