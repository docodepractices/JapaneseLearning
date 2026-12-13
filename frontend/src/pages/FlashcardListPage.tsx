import { useDeferredValue, useState } from 'react'
import { useDeleteFlashcard, useFlashcards, useFlashcardStats } from '../api/hooks'
import type { JlptLevel } from '../api/types'
import { VocabularyImportCard } from '../components/VocabularyImportCard'
import { Button, EmptyState, ErrorBox, LevelBadge, LinkButton, PageTitle, Spinner } from '../components/ui'
import { LEVELS, formatOrigin } from '../lib/format'

const PAGE_SIZE = 24

export function FlashcardListPage() {
  const [q, setQ] = useState('')
  const [level, setLevel] = useState<JlptLevel | ''>('')
  const [page, setPage] = useState(1)
  const search = useDeferredValue(q)
  const { data, isLoading, error } = useFlashcards({ q: search, level: level || undefined, page, pageSize: PAGE_SIZE })
  const stats = useFlashcardStats()
  const remove = useDeleteFlashcard()
  const pages = data ? Math.max(1, Math.ceil(data.total / PAGE_SIZE)) : 1

  return (
    <>
      <PageTitle
        title="Bộ flashcard"
        subtitle={stats.data && `${stats.data.total} từ cần nhớ · bấm "Đã nhớ" khi ôn thì thẻ được xoá`}
        actions={<LinkButton to="/flashcards/review">Ôn tập ({stats.data?.total ?? 0})</LinkButton>}
      />

      <div className="mb-5 flex flex-wrap gap-2">
        <input
          value={q}
          onChange={(e) => {
            setQ(e.target.value)
            setPage(1)
          }}
          placeholder="Tìm theo chữ, kana, Hán Việt, nghĩa (không dấu cũng được)…"
          className="min-w-64 flex-1 rounded-lg bg-white px-4 py-2 ring-1 ring-stone-300 outline-none focus:ring-2 focus:ring-shu-500"
        />
        <select
          value={level}
          onChange={(e) => {
            setLevel(e.target.value as JlptLevel | '')
            setPage(1)
          }}
          className="rounded-lg bg-white px-3 py-2 ring-1 ring-stone-300"
        >
          <option value="">Mọi cấp độ</option>
          {LEVELS.map((l) => (
            <option key={l}>{l}</option>
          ))}
        </select>
      </div>

      {isLoading && <Spinner />}
      {error && <ErrorBox error={error} />}
      {data?.total === 0 && (
        <EmptyState title={search ? 'Không tìm thấy từ phù hợp' : 'Chưa có từ nào'}>
          {!search && 'Copy từ chưa biết trong đề gửi Claude, rồi dán JSON vào ô "Thêm từ bằng JSON" bên dưới.'}
        </EmptyState>
      )}

      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {data?.items.map((c) => {
          const v = c.vocabulary
          return (
            <div key={c.id} className="group relative rounded-xl bg-white p-4 ring-1 ring-stone-200">
              <div className="flex items-start justify-between gap-2">
                <div>
                  <p lang="ja" className="text-2xl font-bold">
                    {v.term}
                  </p>
                  {v.reading !== v.term && (
                    <p lang="ja" className="text-stone-600">
                      {v.reading}
                    </p>
                  )}
                </div>
                <LevelBadge level={v.level} />
              </div>
              {v.hanViet && (
                <p className="mt-2 inline-block rounded-lg bg-shu-50 px-2.5 py-0.5 text-base font-extrabold tracking-widest text-shu-700 ring-1 ring-shu-200">
                  {v.hanViet}
                </p>
              )}
              {v.origin && <p className="mt-1 text-xs italic text-stone-500">← {formatOrigin(v.origin)}</p>}
              <p className="mt-1 text-sm">{v.meaning}</p>
              <div className="mt-3 flex items-center justify-between text-xs">
                <span className={c.forgotCount > 0 ? 'font-semibold text-shu-700' : 'text-stone-400'}>
                  {c.forgotCount > 0 ? `Chưa nhớ ${c.forgotCount} lần` : c.lastReviewedAt === null ? 'Thẻ mới' : 'Đã ôn'}
                </span>
                <button
                  onClick={() => confirm(`Bỏ "${v.term}" khỏi bộ flashcard?`) && remove.mutate(c.id)}
                  className="text-stone-400 opacity-0 transition-opacity group-hover:opacity-100 hover:text-rose-600 focus:opacity-100"
                >
                  Gỡ
                </button>
              </div>
            </div>
          )
        })}
      </div>

      {pages > 1 && (
        <div className="mt-6 flex items-center justify-center gap-3 text-sm">
          <Button variant="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>
            ←
          </Button>
          <span>
            Trang {page}/{pages}
          </span>
          <Button variant="secondary" disabled={page === pages} onClick={() => setPage(page + 1)}>
            →
          </Button>
        </div>
      )}

      <div className="mt-10">
        <VocabularyImportCard />
      </div>
    </>
  )
}
