import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useDueCards, useReviewCard } from '../api/hooks'
import type { Flashcard, ReviewRating } from '../api/types'
import { Card, ErrorBox, LevelBadge, LinkButton, ProgressBar, Spinner } from '../components/ui'
import { RATING_LABEL, formatInterval, formatOrigin, hasKanji, kanaScript, percent } from '../lib/format'

export function FlashcardReviewPage() {
  const { data, isLoading, error, refetch, isFetching } = useDueCards()

  if (isLoading || isFetching) return <Spinner />
  if (error || !data) return <ErrorBox error={error} />
  return <ReviewSession key={data.map((c) => c.id).join(',')} initial={data} onReload={() => refetch()} />
}

const RATING_STYLE: Record<ReviewRating, string> = {
  Again: 'bg-rose-50 text-rose-800 ring-rose-200 hover:bg-rose-100',
  Hard: 'bg-amber-50 text-amber-800 ring-amber-200 hover:bg-amber-100',
  Good: 'bg-emerald-50 text-emerald-800 ring-emerald-200 hover:bg-emerald-100',
  Easy: 'bg-sky-50 text-sky-800 ring-sky-200 hover:bg-sky-100',
}

function ReviewSession({ initial, onReload }: { initial: Flashcard[]; onReload: () => void }) {
  const [queue, setQueue] = useState(initial)
  const [flipped, setFlipped] = useState(false)
  const [reviewed, setReviewed] = useState(0)
  const review = useReviewCard()
  const card = queue[0]

  const rate = (rating: ReviewRating) => {
    if (!card || review.isPending) return
    review.mutate(
      { id: card.id, rating },
      {
        onSuccess: (updated) => {
          setReviewed((n) => n + 1)
          setFlipped(false)
          // "Quên" → học lại cuối phiên (đến hạn lại sau 10 phút).
          setQueue((q) => (rating === 'Again' ? [...q.slice(1), updated] : q.slice(1)))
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
      if (flipped) {
        const rating = (Object.keys(RATING_LABEL) as ReviewRating[]).find((r) => RATING_LABEL[r].key === e.key)
        if (rating) rate(rating)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  if (!card) {
    return (
      <Card className="mx-auto max-w-xl text-center">
        <p className="text-5xl">🌸</p>
        <h1 className="mt-3 text-2xl font-bold">{reviewed > 0 ? 'Xong phiên ôn tập!' : 'Không có thẻ nào đến hạn'}</h1>
        <p className="mt-2 text-stone-600">
          {reviewed > 0 ? `Bạn đã ôn ${reviewed} lượt thẻ.` : 'Hãy làm đề và lưu thêm từ cần ghi nhớ nhé.'}
        </p>
        <div className="mt-6 flex justify-center gap-3">
          <LinkButton to="/exams">Luyện đề</LinkButton>
          <button onClick={onReload} className="text-sm font-semibold text-shu-700 hover:underline">
            Kiểm tra lại thẻ đến hạn
          </button>
        </div>
      </Card>
    )
  }

  const v = card.vocabulary
  const kanji = hasKanji(v.term)
  const total = reviewed + queue.length

  return (
    <div className="mx-auto max-w-xl">
      <div className="mb-3 flex justify-between text-sm text-stone-500">
        <span>Ôn tập flashcard</span>
        <span>
          Còn <b className="text-ink">{queue.length}</b> thẻ
        </span>
      </div>
      <ProgressBar value={percent(reviewed, total)} />

      <button
        type="button"
        onClick={() => setFlipped(true)}
        className="mt-6 block min-h-[22rem] w-full cursor-default rounded-3xl bg-white p-8 text-center shadow-sm ring-1 ring-stone-200"
      >
        <div className="flex justify-center gap-2">
          <LevelBadge level={v.level} />
          {v.wordType && <span className="text-xs text-stone-500">{v.wordType}</span>}
          {card.lastReviewedAt === null && <span className="text-xs font-semibold text-shu-700">Thẻ mới</span>}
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
                {v.hanViet && <p className="text-sm font-bold tracking-[0.2em] text-shu-700">{v.hanViet}</p>}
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
      </button>

      {flipped && (
        <div className="mt-4 grid grid-cols-4 gap-2">
          {card.previews.map((p) => (
            <button
              key={p.rating}
              disabled={review.isPending}
              onClick={() => rate(p.rating)}
              className={`rounded-xl py-3 ring-1 transition-colors ${RATING_STYLE[p.rating]}`}
            >
              <span className="block font-bold">{RATING_LABEL[p.rating].vi}</span>
              <span className="block text-xs opacity-75">{formatInterval(p.dueAt)}</span>
              <span className="hidden text-[10px] opacity-50 sm:block">phím {RATING_LABEL[p.rating].key}</span>
            </button>
          ))}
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
