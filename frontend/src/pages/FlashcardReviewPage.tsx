import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useReviewCard, useReviewQueue } from '../api/hooks'
import type { Flashcard } from '../api/types'
import { Card, ErrorBox, LevelBadge, LinkButton, Pressable, ProgressBar, Spinner } from '../components/ui'
import { formatOrigin, hasKanji, kanaScript, percent } from '../lib/format'

export function FlashcardReviewPage() {
  const { data, isLoading, error, refetch, isFetching } = useReviewQueue()

  if (isLoading || isFetching) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />
  return <ReviewSession key={data.map((c) => c.id).join(',')} initial={data} onReload={() => refetch()} />
}

/**
 * Một phiên ôn: mỗi thẻ hiện một lần. "Chưa nhớ" → giữ thẻ cho phiên sau; "Đã nhớ" → xoá thẻ khỏi database.
 * Phím: Space/Enter lật thẻ, 1 = Chưa nhớ, 2 = Đã nhớ.
 */
function ReviewSession({ initial, onReload }: { initial: Flashcard[]; onReload: () => void }) {
  const [queue, setQueue] = useState(initial)
  const [flipped, setFlipped] = useState(false)
  const [done, setDone] = useState({ remembered: 0, forgot: 0 })
  const review = useReviewCard()
  const card = queue[0]

  const answer = (remembered: boolean) => {
    if (!card || review.isPending) return
    review.mutate(
      { id: card.id, remembered },
      {
        onSuccess: () => {
          setDone((d) => (remembered ? { ...d, remembered: d.remembered + 1 } : { ...d, forgot: d.forgot + 1 }))
          setFlipped(false)
          setQueue((q) => q.slice(1))
        },
      },
    )
  }

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (!card) return
      if (e.key === ' ' || e.key === 'Enter') {
        e.preventDefault()
        setFlipped(true)
      }
      if (flipped && (e.key === '1' || e.key === '2')) answer(e.key === '2')
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  if (!card) {
    const reviewed = done.remembered + done.forgot
    return (
      <Card className="mx-auto max-w-xl text-center">
        <p className="text-5xl">🌸</p>
        <h1 className="mt-3 text-2xl font-bold">{reviewed > 0 ? 'Xong phiên ôn tập!' : 'Không còn thẻ nào'}</h1>
        <p className="mt-2 text-stone-600">
          {reviewed > 0 ? (
            <>
              Đã nhớ <b className="text-emerald-700">{done.remembered}</b> từ (đã xoá khỏi bộ thẻ) · Chưa nhớ{' '}
              <b className="text-rose-700">{done.forgot}</b> từ.
            </>
          ) : (
            'Bạn đã nhớ hết. Copy từ chưa biết trong đề gửi Claude để thêm thẻ mới nhé.'
          )}
        </p>
        <div className="mt-6 flex justify-center gap-3">
          {done.forgot > 0 && (
            <button onClick={onReload} className="text-sm font-semibold text-shu-700 hover:underline">
              Ôn lại các từ chưa nhớ
            </button>
          )}
          <LinkButton to="/flashcards" variant="secondary">
            Bộ flashcard
          </LinkButton>
        </div>
      </Card>
    )
  }

  const v = card.vocabulary
  const kanji = hasKanji(v.term)
  const total = initial.length

  return (
    <div className="mx-auto max-w-xl">
      <div className="mb-3 flex justify-between text-sm text-stone-500">
        <span>Ôn tập flashcard</span>
        <span>
          Còn <b className="text-ink">{queue.length}</b> thẻ
        </span>
      </div>
      <ProgressBar value={percent(total - queue.length, total)} />

      <Pressable
        onPress={() => setFlipped(true)}
        className="mt-6 block min-h-[22rem] w-full rounded-3xl bg-white p-8 text-center shadow-sm ring-1 ring-stone-200"
      >
        <div className="flex justify-center gap-2">
          <LevelBadge level={v.level} />
          {v.wordType && <span className="text-xs text-stone-500">{v.wordType}</span>}
          {card.forgotCount > 0 ? (
            <span className="text-xs text-rose-700">Chưa nhớ {card.forgotCount} lần</span>
          ) : (
            card.lastReviewedAt === null && <span className="text-xs font-semibold text-shu-700">Thẻ mới</span>
          )}
        </div>
        <p lang="ja" className="mt-8 text-6xl font-bold">
          {v.term}
        </p>

        {!flipped ? (
          <p className="mt-16 text-sm text-stone-400">Bấm vào thẻ hoặc nhấn Space để xem đáp án</p>
        ) : (
          <div className="mt-6 space-y-4 border-t border-dashed border-stone-200 pt-6">
            {kanji ? (
              <>
                <div>
                  <p lang="ja" className="text-2xl text-stone-700">
                    {v.reading}
                  </p>
                  <p className="text-xs text-stone-400">
                    {kanaScript(v.reading)}
                    {v.romaji && ` · ${v.romaji}`}
                  </p>
                </div>
                {v.hanViet && (
                  <div className="inline-flex flex-col items-center rounded-2xl bg-shu-50 px-6 py-2 ring-1 ring-shu-200">
                    <span className="text-[10px] font-semibold uppercase tracking-widest text-shu-600/70">Hán Việt</span>
                    <span className="text-3xl font-extrabold tracking-[0.15em] text-shu-700">{v.hanViet}</span>
                  </div>
                )}
                <p className="text-xl font-semibold">{v.meaning}</p>
              </>
            ) : (
              // Từ chỉ có kana: mặt trước đã là cách đọc → mặt sau tập trung vào nghĩa.
              <>
                <p className="text-2xl font-semibold">{v.meaning}</p>
                {v.origin && (
                  <p className="text-sm text-stone-600">
                    Từ gốc: <span className="font-semibold italic text-ink">{formatOrigin(v.origin)}</span>
                  </p>
                )}
                <p className="text-xs text-stone-400">
                  {kanaScript(v.reading)}
                  {v.romaji && ` · ${v.romaji}`}
                </p>
              </>
            )}
            {v.example && (
              <div className="rounded-xl bg-stone-50 p-3 text-left text-sm">
                <p lang="ja" className="text-base">
                  {v.example}
                </p>
                {v.exampleReading && (
                  <p lang="ja" className="text-stone-500">
                    {v.exampleReading}
                  </p>
                )}
                {v.exampleMeaning && <p className="mt-1 text-stone-700">{v.exampleMeaning}</p>}
              </div>
            )}
            {v.note && <p className="text-left text-sm text-stone-500">💡 {v.note}</p>}
            {card.sourceExamId && (
              <Link to={`/exams/${card.sourceExamId}`} className="inline-block text-xs text-stone-400 hover:text-shu-700">
                Từ đề luyện tập #{card.sourceExamId}
              </Link>
            )}
          </div>
        )}
      </Pressable>

      {flipped && (
        <div className="mt-4 grid grid-cols-2 gap-3">
          <button
            disabled={review.isPending}
            onClick={() => answer(false)}
            className="rounded-xl bg-rose-50 py-4 text-rose-800 ring-1 ring-rose-200 transition-colors hover:bg-rose-100"
          >
            <span className="block text-lg font-bold">Chưa nhớ</span>
            <span className="block text-xs opacity-75">giữ lại để ôn tiếp · phím 1</span>
          </button>
          <button
            disabled={review.isPending}
            onClick={() => answer(true)}
            className="rounded-xl bg-emerald-50 py-4 text-emerald-800 ring-1 ring-emerald-200 transition-colors hover:bg-emerald-100"
          >
            <span className="block text-lg font-bold">Đã nhớ</span>
            <span className="block text-xs opacity-75">xoá thẻ khỏi bộ · phím 2</span>
          </button>
        </div>
      )}
      {review.error && (
        <div className="mt-4">
          <ErrorBox error={review.error} />
        </div>
      )}
    </div>
  )
}
