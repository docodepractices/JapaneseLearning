import { NavLink, Outlet } from 'react-router'
import { useFlashcardStats, usePracticeSummary, useWordNotes } from '../api/hooks'

const nav = [
  { to: '/', label: 'Tổng quan', end: true },
  { to: '/exams', label: 'Luyện đề' },
  { to: '/practice', label: 'Ôn câu sai' },
  { to: '/flashcards', label: 'Flashcard' },
  { to: '/words', label: 'Từ mới' },
  { to: '/admin', label: 'Quản lý đề' },
]

export function Layout() {
  const { data: stats } = useFlashcardStats()
  const { data: practice } = usePracticeSummary()
  const { data: newWords } = useWordNotes()

  return (
    <div className="min-h-dvh">
      <header className="sticky top-0 z-20 border-b border-stone-200 bg-paper/90 backdrop-blur">
        <div className="mx-auto flex h-14 max-w-5xl items-center gap-6 px-4">
          <NavLink to="/" className="flex items-center gap-2 font-bold">
            <span lang="ja" className="flex size-8 items-center justify-center rounded-lg bg-shu-600 text-white">
              日
            </span>
            <span className="hidden sm:inline">Nihongo</span>
          </NavLink>
          <nav className="flex gap-1 overflow-x-auto text-sm">
            {nav.map((n) => (
              <NavLink
                key={n.to}
                to={n.to}
                end={n.end}
                className={({ isActive }) =>
                  `relative rounded-lg px-3 py-1.5 font-medium whitespace-nowrap transition-colors ${
                    isActive ? 'bg-ink text-white' : 'text-stone-600 hover:bg-stone-100'
                  }`
                }
              >
                {n.label}
                {n.to === '/words' && !!newWords?.length && (
                  <span className="ml-1.5 rounded-full bg-stone-500 px-1.5 text-xs text-white">{newWords.length}</span>
                )}
                {n.to === '/practice' && !!practice?.pending && (
                  <span className="ml-1.5 rounded-full bg-amber-500 px-1.5 text-xs text-white">{practice.pending}</span>
                )}
                {n.to === '/flashcards' && !!stats?.dueNow && (
                  <span className="ml-1.5 rounded-full bg-shu-600 px-1.5 text-xs text-white">{stats.dueNow}</span>
                )}
              </NavLink>
            ))}
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-5xl px-4 py-8">
        <Outlet />
      </main>
    </div>
  )
}
