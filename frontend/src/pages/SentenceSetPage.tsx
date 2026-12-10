import { useEffect, useMemo, useState } from 'react'
import { Link, useParams } from 'react-router'
import { useSentenceResult, useSentenceSet } from '../api/hooks'
import type { Sentence, SentenceSetKind, SentenceSetSummary } from '../api/types'
import { Button, Card, ErrorBox, ExamCode, LinkButton, Pressable, ProgressBar, Spinner } from '../components/ui'
import {
  DIFFICULTY_LABEL,
  KIND_LABEL,
  buildTiles,
  isNextCorrect,
  nextText,
  queueFor,
  setStatus,
  validOrders,
  type PlayMode,
  type Tile,
} from '../lib/sentenceGame'

export function SentenceSetPage() {
  const id = Number(useParams().id)
  const { data, isLoading, error } = useSentenceSet(id)
  // Hàng đợi chốt lúc bấm bắt đầu, để kết quả lưu giữa chừng không làm đổi lượt đang chơi.
  const [queue, setQueue] = useState<Sentence[] | null>(null)

  if (isLoading) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />

  const start = (mode: PlayMode) => setQueue(queueFor(data.sentences, mode))

  if (queue)
    return (
      <Session
        key={queue.map((s) => s.id).join(',')}
        set={data.set}
        sentences={queue}
        onExit={() => setQueue(null)}
      />
    )
  return <Overview set={data.set} sentences={data.sentences} onStart={start} />
}

// ---------- Tổng quan bộ ----------

function Overview({
  set: s,
  sentences,
  onStart,
}: {
  set: SentenceSetSummary
  sentences: Sentence[]
  onStart: (mode: PlayMode) => void
}) {
  const status = setStatus(s)
  return (
    <div className="mx-auto max-w-2xl">
      <Link to="/sentences" className="text-sm font-semibold text-stone-500 hover:text-ink">
        ← Danh sách bộ
      </Link>
      <Card className="mt-3">
        <div className="flex flex-wrap items-center gap-2">
          <ExamCode code={s.code} />
          <span className="rounded-md bg-stone-100 px-1.5 py-0.5 text-xs font-semibold text-stone-600">{KIND_LABEL[s.kind].vi}</span>
          <span className={`rounded-md px-1.5 py-0.5 text-xs font-semibold ring-1 ${DIFFICULTY_LABEL[s.difficulty].tone}`}>
            {DIFFICULTY_LABEL[s.difficulty].vi}
          </span>
        </div>
        <h1 className="mt-3 text-2xl font-bold">{s.title}</h1>
        {s.description && <p className="mt-1 text-stone-600">{s.description}</p>}
        <KindGuide kind={s.kind} />

        <div className="mt-5 grid grid-cols-3 gap-2 text-center">
          <Stat label="Đã làm" value={`${s.played}/${s.total}`} />
          <Stat label="Không sai" value={s.perfect} tone="text-emerald-700" />
          <Stat label="Còn sai" value={s.pending} tone={s.pending > 0 ? 'text-rose-700' : undefined} />
        </div>
        {s.total > 0 && (
          <div className="mt-3">
            <ProgressBar value={(s.perfect / s.total) * 100} tone="emerald" />
          </div>
        )}

        <div className="mt-6 flex flex-wrap justify-end gap-2">
          {status === 'done' ? (
            <>
              {s.pending > 0 && <Button onClick={() => onStart('mistakes')}>Ôn {s.pending} câu còn sai</Button>}
              <Button variant={s.pending > 0 ? 'secondary' : 'primary'} onClick={() => onStart('all')}>
                Làm lại cả bộ
              </Button>
            </>
          ) : (
            <>
              {status === 'progress' && s.pending > 0 && (
                <Button variant="secondary" onClick={() => onStart('mistakes')}>
                  Ôn {s.pending} câu sai
                </Button>
              )}
              <Button onClick={() => onStart('continue')}>
                {status === 'new' ? `Bắt đầu (${sentences.length} câu)` : `Làm tiếp ${s.total - s.played} câu`}
              </Button>
            </>
          )}
        </div>
      </Card>
    </div>
  )
}

function KindGuide({ kind }: { kind: SentenceSetKind }) {
  const text: Record<SentenceSetKind, string> = {
    Conversation: 'Đọc câu của người kia, rồi ghép câu đáp theo nghĩa tiếng Việt. Chú ý văn phong: thân mật, lịch sự hay kính ngữ.',
    Jlpt: 'Giống đề thi: xếp 4 ô vào chỗ trống cho đúng câu, rồi xem ô nào nằm ở vị trí ★. Nghĩa tiếng Việt được ẩn như trong đề thật.',
    Pattern: 'Đọc nghĩa tiếng Việt, ghép cả câu tiếng Nhật. Có thể có ô gây nhiễu.',
  }
  return <p className="mt-3 rounded-lg bg-stone-50 p-3 text-sm text-stone-600 ring-1 ring-stone-200">{text[kind]}</p>
}

function Stat({ label, value, tone }: { label: string; value: string | number; tone?: string }) {
  return (
    <div className="rounded-xl bg-stone-50 py-2 ring-1 ring-stone-200">
      <p className={`text-xl font-bold tabular-nums ${tone ?? ''}`}>{value}</p>
      <p className="text-xs text-stone-500">{label}</p>
    </div>
  )
}

// ---------- Một lượt chơi ----------

interface Played {
  sentence: Sentence
  mistakes: number
}

function Session({ set, sentences, onExit }: { set: SentenceSetSummary; sentences: Sentence[]; onExit: () => void }) {
  const [index, setIndex] = useState(0)
  const [played, setPlayed] = useState<Played[]>([])
  const sentence = sentences[index]

  if (!sentence) return <SessionSummary played={played} onExit={onExit} />

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-4 flex items-center gap-3">
        <button onClick={onExit} className="text-sm font-semibold text-stone-500 hover:text-ink">
          ← Dừng
        </button>
        <ExamCode code={set.code} />
        <div className="flex-1">
          <ProgressBar value={(index / sentences.length) * 100} />
        </div>
        <span className="text-sm font-semibold text-stone-500 tabular-nums">
          {index + 1}/{sentences.length}
        </span>
      </div>
      <Round
        key={sentence.id}
        kind={set.kind}
        sentence={sentence}
        isLast={index === sentences.length - 1}
        onNext={(mistakes) => {
          setPlayed((p) => [...p, { sentence, mistakes }])
          setIndex((i) => i + 1)
        }}
      />
    </div>
  )
}

/** Ghép một câu: bấm đúng thì ô vào câu, bấm sai thì báo sai và cho chọn tiếp. */
function Round({
  kind,
  sentence,
  isLast,
  onNext,
}: {
  kind: SentenceSetKind
  sentence: Sentence
  isLast: boolean
  onNext: (mistakes: number) => void
}) {
  const tiles = useMemo(() => buildTiles(sentence), [sentence])
  const orders = useMemo(() => validOrders(sentence), [sentence])
  const [pickedIds, setPickedIds] = useState<number[]>([])
  const [mistakes, setMistakes] = useState(0)
  const [wrong, setWrong] = useState<{ id: number; n: number } | null>(null)
  const [showMeaning, setShowMeaning] = useState(kind !== 'Jlpt')
  const save = useSentenceResult()

  const byId = (id: number) => tiles.find((t) => t.id === id)!
  const picked = pickedIds.map((id) => byId(id).text)
  const done = picked.length === sentence.chunks.length
  const available = tiles.filter((t) => !pickedIds.includes(t.id))

  const accept = (tile: Tile, extraMistakes = 0) => {
    const ids = [...pickedIds, tile.id]
    setPickedIds(ids)
    setWrong(null)
    if (ids.length === sentence.chunks.length) {
      setShowMeaning(true)
      save.mutate({ id: sentence.id, mistakes: mistakes + extraMistakes })
    }
  }

  const choose = (tile: Tile) => {
    if (done || pickedIds.includes(tile.id)) return
    if (isNextCorrect(orders, picked, tile.text)) {
      accept(tile)
    } else {
      setMistakes((m) => m + 1)
      setWrong((w) => ({ id: tile.id, n: (w?.n ?? 0) + 1 }))
    }
  }

  /** Gợi ý ô tiếp theo (tính một lần sai). */
  const hint = () => {
    const text = nextText(orders, picked)
    const tile = available.find((t) => t.text === text)
    if (!tile || done) return
    setMistakes((m) => m + 1)
    accept(tile, 1)
  }

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
      if (done && e.key === 'Enter') {
        e.preventDefault()
        onNext(mistakes)
        return
      }
      const n = Number(e.key)
      if (!done && n >= 1 && n <= 9 && tiles[n - 1]) choose(tiles[n - 1])
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  const wrongTile = wrong ? byId(wrong.id) : null
  const starText = sentence.star !== null ? sentence.chunks[sentence.star] : null

  return (
    <Card className="p-6">
      {sentence.playCount > 0 && (
        <p className="mb-2 text-xs text-stone-400">
          Lần trước: {sentence.lastMistakes === 0 ? 'không sai' : `sai ${sentence.lastMistakes}`}
        </p>
      )}

      {/* Đề bài theo loại bộ */}
      {kind === 'Conversation' && sentence.context && (
        <div className="mb-4">
          <div className="inline-block max-w-full rounded-2xl rounded-tl-sm bg-stone-100 px-4 py-2.5">
            <p lang="ja" className="text-lg">
              {sentence.context}
            </p>
            {sentence.contextMeaning && <p className="text-sm text-stone-500">{sentence.contextMeaning}</p>}
          </div>
          <p className="mt-4 text-sm font-semibold text-stone-500">Bạn trả lời:</p>
        </div>
      )}
      {kind === 'Jlpt' && <p className="mb-2 text-sm font-semibold text-stone-500">＿★＿ に入るものはどれですか。Xếp 4 ô vào chỗ trống:</p>}

      {showMeaning ? (
        <p className="text-xl font-semibold">{sentence.meaning}</p>
      ) : (
        <button onClick={() => setShowMeaning(true)} className="text-sm font-semibold text-stone-400 hover:text-shu-700">
          👁 Xem nghĩa tiếng Việt
        </button>
      )}

      {/* Câu đang ghép (kèm phần cho sẵn của dạng JLPT) */}
      <div
        className={`mt-5 flex min-h-16 flex-wrap items-center gap-x-2 gap-y-5 rounded-xl border-2 p-3 pb-5 transition-colors ${
          done ? 'border-emerald-300 bg-emerald-50' : 'border-dashed border-stone-300 bg-stone-50'
        }`}
      >
        {sentence.prefix && (
          <span lang="ja" className="text-lg">
            {sentence.prefix}
          </span>
        )}
        {sentence.chunks.map((_, i) => {
          const text = picked[i]
          const isStar = sentence.star === i
          return (
            <span key={i} className="relative">
              {text !== undefined ? (
                <span
                  lang="ja"
                  className={`inline-block rounded-lg px-3 py-2 text-lg text-white ${
                    done ? (isStar ? 'bg-shu-600' : 'bg-emerald-600') : 'bg-ink'
                  }`}
                >
                  {text}
                </span>
              ) : (
                <span className="inline-block h-11 w-14 rounded-lg border-2 border-dashed border-stone-300 align-middle" />
              )}
              {isStar && (
                <span className="absolute -bottom-4.5 left-1/2 -translate-x-1/2 text-sm font-bold text-shu-600">★</span>
              )}
            </span>
          )
        })}
        {sentence.suffix && (
          <span lang="ja" className="text-lg">
            {sentence.suffix}
          </span>
        )}
      </div>

      {/* Thông báo */}
      <div className="mt-3 min-h-6 text-sm font-medium" aria-live="polite">
        {done ? (
          <span className="text-emerald-700">
            ✓ Chính xác! {mistakes === 0 ? 'Không sai lần nào 🎉' : `Sai ${mistakes} lần.`}
            {starText && (
              <>
                {' '}
                Đáp án ★: <b lang="ja" className="text-shu-700">「{starText}」</b>
              </>
            )}
          </span>
        ) : wrongTile ? (
          <span className="text-rose-700">
            ✗ <span lang="ja">「{wrongTile.text}」</span> chưa đúng ở vị trí này — chọn ô khác nhé.
          </span>
        ) : (
          <span className="text-stone-400">Bấm ô chữ (hoặc phím 1–9) theo thứ tự.</span>
        )}
      </div>

      {/* Các ô chữ */}
      {!done && (
        <>
          <div className="mt-4 flex flex-wrap gap-2">
            {tiles.map((t, i) => {
              const used = pickedIds.includes(t.id)
              const isWrong = wrong?.id === t.id
              return (
                <Pressable
                  key={isWrong ? `${t.id}-${wrong.n}` : t.id}
                  onPress={() => choose(t)}
                  disabled={used}
                  className={`relative rounded-xl px-4 py-2.5 text-lg shadow-sm ring-1 transition-colors ${
                    used
                      ? 'invisible'
                      : isWrong
                        ? 'animate-shake bg-rose-50 text-rose-800 ring-2 ring-rose-400'
                        : 'bg-white ring-stone-300 hover:bg-shu-50 hover:ring-shu-500'
                  }`}
                >
                  <span lang="ja">{t.text}</span>
                  {i < 9 && <span className="absolute top-0.5 right-1.5 text-[10px] text-stone-300">{i + 1}</span>}
                </Pressable>
              )
            })}
          </div>
          <div className="mt-5 flex items-center justify-between text-sm">
            <span className="text-stone-500">
              Sai: <b className={mistakes > 0 ? 'text-rose-700' : ''}>{mistakes}</b>
            </span>
            <button onClick={hint} className="font-semibold text-stone-500 hover:text-shu-700">
              💡 Gợi ý ô tiếp theo (+1 lỗi)
            </button>
          </div>
        </>
      )}

      {/* Giải thích sau khi ghép xong */}
      {done && (
        <div className="mt-4 space-y-3">
          {sentence.reading && (
            <p lang="ja" className="text-stone-500">
              {sentence.reading}
            </p>
          )}
          {(sentence.grammar || sentence.note) && (
            <div className="rounded-xl bg-amber-50 p-4 text-sm ring-1 ring-amber-200">
              {sentence.grammar && (
                <p lang="ja" className="font-bold text-amber-900">
                  {sentence.grammar}
                </p>
              )}
              {sentence.note && <p className="mt-1 text-amber-900">{sentence.note}</p>}
            </div>
          )}
          {sentence.alternatives.length > 0 && (
            <p className="text-xs text-stone-500">
              Cách sắp xếp khác cũng đúng:{' '}
              {sentence.alternatives.map((a) => (
                <span key={a.join('')} lang="ja" className="mr-2">
                  {a.join('')}
                </span>
              ))}
            </p>
          )}
          <div className="flex justify-end">
            <Button onClick={() => onNext(mistakes)} autoFocus>
              {isLast ? 'Xem kết quả' : 'Câu tiếp'} → <span className="text-xs opacity-70">Enter</span>
            </Button>
          </div>
        </div>
      )}
    </Card>
  )
}

function SessionSummary({ played, onExit }: { played: Played[]; onExit: () => void }) {
  const perfect = played.filter((p) => p.mistakes === 0).length
  const total = played.reduce((n, p) => n + p.mistakes, 0)
  const missed = played.filter((p) => p.mistakes > 0)

  return (
    <div className="mx-auto max-w-2xl">
      <Card className="text-center">
        <p className="text-5xl">{perfect === played.length ? '🎉' : '🌸'}</p>
        <h1 className="mt-3 text-2xl font-bold">Xong lượt!</h1>
        <p className="mt-2 text-stone-600">
          {perfect}/{played.length} câu không sai lần nào · tổng {total} lần sai
        </p>
        <div className="mt-6 flex justify-center gap-3">
          <Button onClick={onExit}>Về tổng quan bộ</Button>
          <LinkButton to="/sentences" variant="secondary">
            Chọn bộ khác
          </LinkButton>
        </div>
      </Card>

      {missed.length > 0 && (
        <div className="mt-6">
          <h2 className="mb-2 font-bold">Câu còn sai — có thể ôn lại từ trang tổng quan bộ</h2>
          <div className="space-y-2">
            {missed.map(({ sentence: s, mistakes }) => (
              <div key={s.id} className="rounded-xl bg-white px-4 py-3 ring-1 ring-stone-200">
                <div className="flex items-start justify-between gap-3">
                  <p lang="ja" className="text-lg">
                    {s.text}
                  </p>
                  <span className="shrink-0 text-sm font-semibold text-rose-700">sai {mistakes}</span>
                </div>
                <p className="text-sm text-stone-500">{s.meaning}</p>
                {s.grammar && (
                  <p lang="ja" className="mt-1 text-xs font-semibold text-amber-800">
                    {s.grammar}
                  </p>
                )}
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}
