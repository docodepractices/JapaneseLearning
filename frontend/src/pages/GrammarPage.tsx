import { useMemo, useState } from 'react'
import { useGrammar } from '../api/hooks'
import type { GrammarBook, GrammarPoint, JlptLevel } from '../api/types'
import { RichText } from '../components/RichText'
import { EmptyState, ErrorBox, ExamCode, PageTitle, Spinner } from '../components/ui'
import { LEVELS, foldText } from '../lib/format'
import { useStored } from '../lib/useStored'

const CIRCLED = ['①', '②', '③', '④', '⑤']

/** Toàn bộ chữ của một mẫu, đã chuẩn hoá để tìm kiếm không dấu. */
const searchText = (p: GrammarPoint) =>
  foldText(
    [
      p.id,
      p.pattern,
      p.meaning,
      p.form,
      p.group,
      p.note,
      ...p.usages.flatMap((u) => [u.meaning, u.form, ...u.examples.flatMap((e) => [e.ja.replace(/__/g, ''), e.vi])]),
    ]
      .filter(Boolean)
      .join(' '),
  )

export function GrammarPage() {
  const { data: books, isLoading, error } = useGrammar()
  const [level, setLevel] = useStored<JlptLevel>('grammar-level', LEVELS, 'N3')
  const [query, setQuery] = useState('')
  const [group, setGroup] = useState('All')

  const book = books?.find((b) => b.level === level)
  const indexed = useMemo(() => (book?.items ?? []).map((p) => ({ point: p, text: searchText(p) })), [book])

  if (isLoading) return <Spinner />
  if (error || !books) return <ErrorBox error={error} />

  const groups = [...new Set(indexed.map((x) => x.point.group))]
  const terms = foldText(query).split(/\s+/).filter(Boolean)
  const matched = indexed.filter((x) => terms.every((t) => x.text.includes(t))).map((x) => x.point)
  const shown = matched.filter((p) => group === 'All' || p.group === group)

  /** Nhảy tới một mẫu khác (link N3-xx trong phần lưu ý): bỏ lọc để chắc chắn mẫu đó đang hiện. */
  const jumpTo = (id: string) => {
    setQuery('')
    setGroup('All')
    requestAnimationFrame(() => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' }))
  }

  return (
    <div className="mx-auto max-w-3xl">
      <PageTitle title="Ngữ pháp" subtitle="Tra mẫu ngữ pháp theo cấp độ: nghĩa, cách nối, ví dụ ngắn và lưu ý dễ nhầm." />

      <LevelTabs books={books} level={level} onChange={(l) => (setLevel(l), setGroup('All'))} />

      {!book ? (
        <EmptyState title={`Chưa có ngữ pháp ${level}`}>
          Nhờ Claude soạn file <code>content/grammar/{level}.json</code>.
        </EmptyState>
      ) : (
        <>
          {book.description && <p className="mt-3 text-sm text-stone-500">{book.description}</p>}

          <input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Tìm mẫu, nghĩa, ví dụ… (gõ không dấu được: vi du “trong luc”, “ため”)"
            className="mt-4 w-full rounded-xl bg-white px-4 py-2.5 ring-1 ring-stone-300 outline-none placeholder:text-stone-400 focus:ring-2 focus:ring-shu-500"
          />

          <div className="mt-3 flex flex-wrap gap-1.5">
            {['All', ...groups].map((g) => {
              const count = matched.filter((p) => g === 'All' || p.group === g).length
              const active = group === g
              return (
                <button
                  key={g}
                  onClick={() => setGroup(g)}
                  className={`rounded-full px-3 py-1 text-sm font-semibold ring-1 transition-colors ${
                    active
                      ? 'bg-shu-600 text-white ring-shu-600'
                      : 'bg-white text-stone-600 ring-stone-300 hover:ring-stone-500'
                  } ${count === 0 && !active ? 'opacity-40' : ''}`}
                >
                  {g === 'All' ? 'Tất cả' : g} <span className="opacity-70">{count}</span>
                </button>
              )
            })}
          </div>

          {shown.length > 0 && <TableOfContents points={shown} onJump={jumpTo} />}

          <div className="mt-4 space-y-4">
            {shown.map((p) => (
              <GrammarCard key={p.id} point={p} onJump={jumpTo} />
            ))}
            {shown.length === 0 && <EmptyState title="Không tìm thấy mẫu nào">Thử từ khoá khác hoặc chọn “Tất cả”.</EmptyState>}
          </div>
        </>
      )}
    </div>
  )
}

function LevelTabs({ books, level, onChange }: { books: GrammarBook[]; level: JlptLevel; onChange: (l: JlptLevel) => void }) {
  return (
    <div role="tablist" className="grid grid-cols-5 gap-1 rounded-xl bg-stone-100 p-1">
      {LEVELS.map((l) => {
        const count = books.find((b) => b.level === l)?.items.length ?? 0
        const active = level === l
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
            <span className={`block text-[11px] ${active ? 'text-stone-300' : 'text-stone-400'}`}>{count} mẫu</span>
          </button>
        )
      })}
    </div>
  )
}

/** Mục lục gọn: mỗi mẫu một ô, bấm để nhảy tới. */
function TableOfContents({ points, onJump }: { points: GrammarPoint[]; onJump: (id: string) => void }) {
  return (
    <details className="group mt-4 rounded-xl bg-white ring-1 ring-stone-200">
      <summary className="cursor-pointer px-4 py-2.5 text-sm font-semibold text-stone-600 hover:text-ink">
        Mục lục ({points.length} mẫu)
      </summary>
      <div className="flex flex-wrap gap-1.5 border-t border-stone-100 px-4 py-3">
        {points.map((p) => (
          <a
            key={p.id}
            href={`#${p.id}`}
            onClick={(e) => (e.preventDefault(), onJump(p.id))}
            title={p.meaning}
            className="rounded-md bg-stone-50 px-2 py-1 text-sm ring-1 ring-stone-200 hover:bg-shu-50 hover:ring-shu-300"
          >
            <span className="mr-1 font-mono text-[11px] text-stone-400">{p.id.split('-')[1]}</span>
            <span lang="ja">{p.pattern}</span>
          </a>
        ))}
      </div>
    </details>
  )
}

function GrammarCard({ point: p, onJump }: { point: GrammarPoint; onJump: (id: string) => void }) {
  const numbered = p.usages.length > 1
  return (
    <article id={p.id} className="scroll-mt-20 rounded-2xl bg-white p-5 shadow-sm ring-1 ring-stone-200/80">
      <header className="flex items-start gap-3">
        <ExamCode code={p.id} />
        <div className="min-w-0 flex-1">
          <h2 lang="ja" className="text-xl leading-snug font-bold">
            {p.pattern}
          </h2>
          <p className="mt-0.5 font-medium text-shu-700">{p.meaning}</p>
        </div>
        <span className="hidden shrink-0 rounded-md bg-stone-100 px-1.5 py-0.5 text-[11px] font-semibold text-stone-500 sm:inline">
          {p.group}
        </span>
      </header>

      {p.form && <FormLine form={p.form} />}

      <div className="mt-3 space-y-3">
        {p.usages.map((u, i) => (
          <section key={i}>
            {(u.meaning || numbered) && (
              <p className="text-sm font-semibold text-stone-700">
                {numbered && <span className="mr-1 text-shu-600">{CIRCLED[i] ?? `${i + 1}.`}</span>}
                {u.meaning}
              </p>
            )}
            {u.form && <FormLine form={u.form} />}
            <ul className="mt-1.5 space-y-1.5 border-l-2 border-shu-200 pl-3">
              {u.examples.map((e) => (
                <li key={e.ja}>
                  <RichText text={e.ja} className="text-[15px]" />
                  <p className="text-sm text-stone-500">{e.vi}</p>
                </li>
              ))}
            </ul>
          </section>
        ))}
      </div>

      {p.note && (
        <p className="mt-3 rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-900 ring-1 ring-amber-200">
          <span className="font-semibold">Lưu ý: </span>
          <NoteText text={p.note} onJump={onJump} />
        </p>
      )}
    </article>
  )
}

function FormLine({ form }: { form: string }) {
  return (
    <p className="mt-2 rounded-lg bg-stone-50 px-3 py-1.5 text-sm ring-1 ring-stone-200">
      <span className="mr-2 text-xs font-semibold text-stone-400">Cách nối</span>
      <span lang="ja">{form}</span>
    </p>
  )
}

/** Phần lưu ý: mã mẫu khác (vd N3-58) thành link nhảy tới mẫu đó. */
function NoteText({ text, onJump }: { text: string; onJump: (id: string) => void }) {
  const parts = text.split(/(N[1-5]-\d{2,3})/g)
  return (
    <>
      {parts.map((part, i) =>
        i % 2 === 1 ? (
          <a
            key={i}
            href={`#${part}`}
            onClick={(e) => (e.preventDefault(), onJump(part))}
            className="font-semibold text-shu-700 underline underline-offset-2"
          >
            {part}
          </a>
        ) : (
          <span key={i}>{part}</span>
        ),
      )}
    </>
  )
}
