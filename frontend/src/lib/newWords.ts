import type { WordNote } from '../api/types'

const clip = (s: string, n: number) => (s.length > n ? `${s.slice(0, n)}…` : s)

/** Văn bản để dán vào chat với Claude: mỗi từ kèm noteId và câu chứa nó (để chọn đúng nghĩa). */
export function buildNewWordsPrompt(notes: WordNote[]): string {
  const lines = notes.map((n, i) => {
    const ctx = n.context ? ` — ${n.examCode ?? ''} câu ${n.questionOrder}: ${clip(n.context.replace(/__/g, '').replace(/\s+/g, ' ').trim(), 80)}` : ''
    return `${i + 1}. ${n.text} (noteId ${n.id})${ctx}`
  })
  return ['Thêm các từ mới sau vào flashcard (POST /api/vocabularies/import, kèm noteId):', ...lines].join('\n')
}
