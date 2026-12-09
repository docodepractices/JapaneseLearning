import { useState } from 'react'
import { useToggleFlashcard } from '../api/hooks'
import type { Vocabulary } from '../api/types'
import { formatOrigin, kanaScript } from '../lib/format'

export function VocabularyPanel({ vocabularies, sourceQuestionId }: { vocabularies: Vocabulary[]; sourceQuestionId: number }) {
  if (vocabularies.length === 0) return null
  return (
    <section className="mt-6">
      <h3 className="mb-3 text-sm font-semibold tracking-wide text-stone-500 uppercase">Từ vựng trong câu – chọn từ cần ghi nhớ</h3>
      <div className="grid gap-3 sm:grid-cols-2">
        {vocabularies.map((v) => (
          <VocabRow key={v.id} vocab={v} sourceQuestionId={sourceQuestionId} />
        ))}
      </div>
    </section>
  )
}

function VocabRow({ vocab, sourceQuestionId }: { vocab: Vocabulary; sourceQuestionId: number }) {
  // Giữ trạng thái cục bộ để nút đổi ngay, không phụ thuộc cache của màn hình cha.
  const [flashcardId, setFlashcardId] = useState(vocab.flashcardId)
  const toggle = useToggleFlashcard()
  const saved = flashcardId !== null
  const showReading = vocab.reading !== vocab.term

  return (
    <div
      className={`flex items-start gap-3 rounded-xl p-3 ring-1 transition-colors ${
        saved ? 'bg-shu-50 ring-shu-200' : 'bg-white ring-stone-200'
      }`}
    >
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-baseline gap-x-2">
          <span lang="ja" className="text-xl font-bold">
            {vocab.term}
          </span>
          {showReading && (
            <span lang="ja" className="text-stone-600">
              {vocab.reading}
            </span>
          )}
          {vocab.hanViet && <span className="text-xs font-semibold tracking-wider text-shu-700">{vocab.hanViet}</span>}
          {vocab.origin && <span className="text-xs italic text-stone-500">← {formatOrigin(vocab.origin)}</span>}
        </div>
        <p className="mt-0.5 text-sm text-stone-700">{vocab.meaning}</p>
        <p className="mt-1 text-xs text-stone-400">
          {[vocab.wordType, !showReading ? kanaScript(vocab.reading) : null, vocab.romaji].filter(Boolean).join(' · ')}
        </p>
      </div>
      <button
        type="button"
        disabled={toggle.isPending}
        onClick={() =>
          toggle.mutate(
            { vocabularyId: vocab.id, flashcardId, sourceQuestionId },
            { onSuccess: (id) => setFlashcardId(id) },
          )
        }
        className={`shrink-0 rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
          saved ? 'bg-shu-600 text-white hover:bg-shu-700' : 'bg-stone-100 text-stone-700 hover:bg-stone-200'
        }`}
        title={saved ? 'Bỏ khỏi flashcard' : 'Thêm vào flashcard'}
      >
        {toggle.isPending ? '…' : saved ? '✓ Đã lưu' : '+ Ghi nhớ'}
      </button>
    </div>
  )
}
