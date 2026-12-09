import { useState } from 'react'
import { Link } from 'react-router'
import { usePracticeAnswer, usePracticeSession, usePracticeSummary } from '../api/hooks'
import type { JlptLevel, PracticeAnswerResult, PracticeQuestion, QuestionSection } from '../api/types'
import { QuestionView } from '../components/QuestionView'
import { Button, Card, EmptyState, ErrorBox, LevelBadge, LinkButton, PageTitle, ProgressBar, Spinner } from '../components/ui'
import { SECTION_LABEL, percent } from '../lib/format'

const SIZES = [10, 20, 30]

type Filter = { level?: JlptLevel; section?: QuestionSection; limit: number }

/**
 * Ôn câu sai theo lịch sử: gom các câu từng làm sai qua mọi lượt làm đề, câu sai nhiều nhất ra trước.
 * Câu rời danh sách khi trả lời đúng 2 lần liên tiếp.
 */
export function PracticePage() {
  const [filter, setFilter] = useState<Filter>({ limit: 20 })
  // Mỗi lần bấm "Bắt đầu" tạo một phiên mới (lấy lại câu hỏi + xáo lại đáp án).
  const [session, setSession] = useState<{ filter: Filter; nonce: number } | null>(null)

  if (session) {
    return (
      <SessionLoader
        key={session.nonce}
        filter={session.filter}
        nonce={session.nonce}
        onRestart={() => setSession({ filter: session.filter, nonce: Date.now() })}
        onExit={() => setSession(null)}
      />
    )
  }
  return <Setup filter={filter} onChange={setFilter} onStart={() => setSession({ filter, nonce: Date.now() })} />
}

function Setup({ filter, onChange, onStart }: { filter: Filter; onChange: (f: Filter) => void; onStart: () => void }) {
  const all = usePracticeSummary()
  const scoped = usePracticeSummary(filter.level)

  if (all.isLoading) return <Spinner />
  if (all.error || !all.data) return <ErrorBox error={all.error} />

  const summary = scoped.data ?? all.data
  const available = filter.section
    ? (summary.sections.find((s) => s.section === filter.section)?.questionCount ?? 0)
    : summary.pending
  const count = Math.min(available, filter.limit)

  return (
    <>
      <PageTitle
        title="Ôn câu sai"
        subtitle="Những câu bạn từng làm sai qua mọi lượt làm đề, câu sai nhiều nhất được ôn trước. Một câu rời khỏi danh sách khi bạn trả lời đúng 2 lần liên tiếp."
      />

      <div className="mb-6 grid grid-cols-2 gap-4 sm:max-w-md">
        <Card>
          <p className="text-sm text-stone-500">Cần ôn</p>
          <p className="text-4xl font-bold text-shu-700">{all.data.pending}</p>
        </Card>
        <Card>
          <p className="text-sm text-stone-500">Đã khắc phục</p>
          <p className="text-4xl font-bold text-emerald-700">{all.data.mastered}</p>
        </Card>
      </div>

      {all.data.pending === 0 ? (
        <EmptyState title={all.data.mastered ? 'Bạn đã khắc phục hết câu sai 🎉' : 'Chưa có câu sai nào'}>
          <p className="mt-2 text-sm text-stone-500">Làm thêm đề để phát hiện điểm yếu mới.</p>
          <LinkButton to="/exams" className="mt-4">
            Luyện đề
          </LinkButton>
        </EmptyState>
      ) : (
        <Card className="space-y-5">
          <FilterRow label="Cấp độ">
            <Chip active={!filter.level} onClick={() => onChange({ ...filter, level: undefined, section: undefined })}>
              Tất cả
            </Chip>
            {all.data.levels.map((l) => (
              <Chip
                key={l.level}
                active={filter.level === l.level}
                onClick={() => onChange({ ...filter, level: l.level, section: undefined })}
              >
                {l.level} <span className="opacity-60">· {l.questionCount}</span>
              </Chip>
            ))}
          </FilterRow>

          <FilterRow label="Phần thi">
            <Chip active={!filter.section} onClick={() => onChange({ ...filter, section: undefined })}>
              Tất cả
            </Chip>
            {summary.sections.map((s) => (
              <Chip
                key={s.section}
                active={filter.section === s.section}
                onClick={() => onChange({ ...filter, section: s.section })}
              >
                {SECTION_LABEL[s.section].vi} <span className="opacity-60">· {s.questionCount}</span>
              </Chip>
            ))}
          </FilterRow>

          <FilterRow label="Số câu mỗi phiên">
            {SIZES.map((n) => (
              <Chip key={n} active={filter.limit === n} onClick={() => onChange({ ...filter, limit: n })}>
                {n}
              </Chip>
            ))}
          </FilterRow>

          <div className="border-t border-stone-100 pt-5">
            <Button onClick={onStart} disabled={count === 0}>
              Bắt đầu ôn {count} câu →
            </Button>
          </div>
        </Card>
      )}
    </>
  )
}

function FilterRow({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div>
      <p className="mb-2 text-sm font-medium text-stone-500">{label}</p>
      <div className="flex flex-wrap gap-2">{children}</div>
    </div>
  )
}

function Chip({ active, onClick, children }: { active: boolean; onClick: () => void; children: React.ReactNode }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={`rounded-full px-4 py-1.5 text-sm font-semibold ring-1 transition-colors ${
        active ? 'bg-ink text-white ring-ink' : 'bg-white text-stone-600 ring-stone-200 hover:ring-stone-400'
      }`}
    >
      {children}
    </button>
  )
}

function SessionLoader({
  filter,
  nonce,
  onRestart,
  onExit,
}: {
  filter: Filter
  nonce: number
  onRestart: () => void
  onExit: () => void
}) {
  const { data, isLoading, error } = usePracticeSession(filter, nonce)
  if (isLoading) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />
  return <Session questions={data} onRestart={onRestart} onExit={onExit} />
}

function Session({
  questions,
  onRestart,
  onExit,
}: {
  questions: PracticeQuestion[]
  onRestart: () => void
  onExit: () => void
}) {
  const answer = usePracticeAnswer()
  const [index, setIndex] = useState(0)
  const [outcome, setOutcome] = useState<PracticeAnswerResult | null>(null)
  const [stats, setStats] = useState({ correct: 0, mastered: 0 })

  const item = questions[index]
  const total = questions.length

  if (!item) {
    return (
      <Card className="mx-auto max-w-xl text-center">
        <p className="text-5xl">{stats.correct === total ? '🎉' : '💪'}</p>
        <h1 className="mt-3 text-2xl font-bold">Xong phiên ôn!</h1>
        <p className="mt-2 text-stone-600">
          Đúng <b className="text-ink">{stats.correct}</b>/{total} câu
          {stats.mastered > 0 && (
            <>
              {' '}
              · <b className="text-emerald-700">{stats.mastered}</b> câu đã khắc phục
            </>
          )}
          .
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <Button onClick={onRestart} autoFocus>
            Ôn tiếp
          </Button>
          <Button variant="secondary" onClick={onExit}>
            Đổi bộ lọc
          </Button>
          <LinkButton to="/flashcards/review" variant="ghost">
            Ôn từ vựng đã lưu
          </LinkButton>
        </div>
      </Card>
    )
  }

  const next = () => {
    setOutcome(null)
    setIndex((i) => i + 1)
  }

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-4 flex items-end justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold">Ôn câu sai</h1>
          <button onClick={onExit} className="text-sm text-stone-500 hover:text-shu-700">
            ← Dừng phiên ôn
          </button>
        </div>
        <p className="text-sm font-semibold">
          Câu {index + 1}/{total}
        </p>
      </div>
      <ProgressBar value={percent(index + (outcome ? 1 : 0), total)} />

      <div className="mt-6 rounded-2xl bg-white p-6 shadow-sm ring-1 ring-stone-200 sm:p-8">
        <QuestionView
          key={item.question.id}
          question={item.question}
          result={outcome?.result ?? null}
          wordNotes={{}}
          pending={answer.isPending}
          onAnswer={(optionId) =>
            answer.mutate(
              { questionId: item.question.id, selectedOptionId: optionId },
              {
                onSuccess: (r) => {
                  setOutcome(r)
                  setStats((s) => ({
                    correct: s.correct + (r.result.isCorrect ? 1 : 0),
                    mastered: s.mastered + (r.mastered ? 1 : 0),
                  }))
                },
              },
            )
          }
          header={
            <span className="flex flex-wrap items-center gap-2">
              <LevelBadge level={item.level} />
              <Link to={`/exams/${item.examId}`} className="hover:text-shu-700">
                {item.examTitle} · câu {item.question.order}
              </Link>
              <span className="text-amber-700">· đã sai {item.wrongCount} lần</span>
            </span>
          }
        />
        {answer.error && (
          <div className="mt-4">
            <ErrorBox error={answer.error} />
          </div>
        )}

        {outcome && (
          <div className="mt-8 flex items-center justify-between gap-4 border-t border-stone-100 pt-5">
            <p
              className={`text-sm font-semibold ${
                outcome.mastered ? 'text-emerald-700' : outcome.result.isCorrect ? 'text-sky-700' : 'text-amber-700'
              }`}
            >
              {outcome.mastered
                ? 'Đã khắc phục! Câu này rời khỏi danh sách ôn.'
                : outcome.result.isCorrect
                  ? 'Chính xác! Đúng thêm 1 lần nữa để khắc phục câu này.'
                  : 'Chưa đúng, câu này sẽ còn xuất hiện ở các phiên sau.'}
            </p>
            <Button onClick={next} autoFocus>
              {index + 1 === total ? 'Xem tổng kết' : 'Tiếp tục →'}
            </Button>
          </div>
        )}
      </div>
    </div>
  )
}
