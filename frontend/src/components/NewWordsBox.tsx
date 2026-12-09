import { useEffect, useState } from 'react'
import { useAddWordNote, useDeleteWordNote, useWordNotes } from '../api/hooks'

interface Props {
  questionId: number
  attemptId?: number
  /** Vùng cho phép bôi đen chữ để thêm nhanh (thường là cả câu hỏi). */
  container: React.RefObject<HTMLElement | null>
}

const MAX_SELECTION = 30

/**
 * Ghi nhanh từ chưa biết trong câu hỏi: bôi đen chữ trong đề rồi bấm "+", hoặc gõ tay.
 * Từ được lưu kèm câu hỏi; sau đó gửi danh sách cho Claude soạn nghĩa và thêm vào flashcard.
 */
export function NewWordsBox({ questionId, attemptId, container }: Props) {
  const { data: notes } = useWordNotes()
  const add = useAddWordNote()
  const remove = useDeleteWordNote()
  const [text, setText] = useState('')
  const [selection, setSelection] = useState('')

  useEffect(() => {
    const onChange = () => {
      const sel = window.getSelection()
      const value = sel?.toString().trim() ?? ''
      const inside = !!sel?.anchorNode && !!container.current?.contains(sel.anchorNode)
      setSelection(inside && value.length > 0 && value.length <= MAX_SELECTION && !value.includes('\n') ? value : '')
    }
    document.addEventListener('selectionchange', onChange)
    return () => document.removeEventListener('selectionchange', onChange)
  }, [container])

  const mine = notes?.filter((n) => n.questionId === questionId) ?? []

  const save = (value: string) => {
    const word = value.trim()
    if (!word) return
    add.mutate(
      { text: word, questionId, attemptId },
      {
        onSuccess: () => {
          // Chỉ xoá ô nhập nếu chính chữ trong ô vừa được lưu (người dùng có thể đang gõ từ khác).
          setText((t) => (t.trim() === word ? '' : t))
          if (selection === word) {
            setSelection('')
            window.getSelection()?.removeAllRanges()
          }
        },
      },
    )
  }

  return (
    <div className="mt-6 border-t border-dashed border-stone-200 pt-4">
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-xs font-semibold tracking-wide text-stone-500 uppercase">Từ mới</span>
        {mine.map((n) => (
          <span
            key={n.id}
            className="inline-flex items-center gap-1 rounded-full bg-shu-50 py-0.5 pr-1 pl-3 text-sm ring-1 ring-shu-200"
          >
            <span lang="ja">{n.text}</span>
            <button
              type="button"
              title="Bỏ từ này"
              onClick={() => remove.mutate(n.id)}
              className="flex size-5 items-center justify-center rounded-full text-stone-400 hover:bg-shu-100 hover:text-rose-600"
            >
              ×
            </button>
          </span>
        ))}

        {selection && (
          <button
            type="button"
            // Giữ vùng bôi đen khi bấm.
            onMouseDown={(e) => e.preventDefault()}
            onClick={() => save(selection)}
            className="rounded-full bg-shu-600 px-3 py-0.5 text-sm font-semibold text-white hover:bg-shu-700"
          >
            + <span lang="ja">「{selection}」</span>
          </button>
        )}

        <form
          className="flex min-w-48 flex-1 items-center gap-1"
          onSubmit={(e) => {
            e.preventDefault()
            save(text)
          }}
        >
          <input
            value={text}
            onChange={(e) => setText(e.target.value)}
            onKeyDown={(e) => e.key === 'Escape' && e.currentTarget.blur()}
            maxLength={100}
            lang="ja"
            placeholder={mine.length ? 'Thêm từ…' : 'Bôi đen chữ trong đề hoặc gõ từ chưa biết (Enter lưu, Esc thoát)…'}
            className="w-full rounded-lg bg-stone-50 px-3 py-1 text-sm ring-1 ring-stone-200 outline-none focus:ring-2 focus:ring-shu-500"
          />
          {text.trim() && (
            <button type="submit" className="px-2 text-sm font-semibold text-shu-700">
              Lưu
            </button>
          )}
        </form>
      </div>
    </div>
  )
}
