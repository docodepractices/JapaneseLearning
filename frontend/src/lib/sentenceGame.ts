import type { Sentence, SentenceDifficulty, SentenceSetKind, SentenceSetSummary } from '../api/types'

export interface Tile {
  id: number
  text: string
}

export const DIFFICULTY_LABEL: Record<SentenceDifficulty, { vi: string; tone: string }> = {
  Easy: { vi: 'Dễ', tone: 'bg-emerald-50 text-emerald-800 ring-emerald-200' },
  Medium: { vi: 'Vừa', tone: 'bg-amber-50 text-amber-800 ring-amber-200' },
  Hard: { vi: 'Khó', tone: 'bg-rose-50 text-rose-800 ring-rose-200' },
}

export const KIND_LABEL: Record<SentenceSetKind, { vi: string; hint: string }> = {
  Conversation: { vi: 'Giao tiếp', hint: 'Ghép câu đáp lại người kia' },
  Jlpt: { vi: 'JLPT ★', hint: 'Dạng 文の文法2 của đề thi' },
  Pattern: { vi: 'Mẫu câu', hint: 'Ghép cả câu từ nghĩa tiếng Việt' },
}

export type PlayMode = 'continue' | 'all' | 'mistakes'

/** Câu cần chơi theo chế độ: tiếp tục (câu chưa chơi), làm lại tất cả, ôn câu lần gần nhất còn sai. */
export function queueFor(sentences: Sentence[], mode: PlayMode): Sentence[] {
  if (mode === 'continue') return sentences.filter((s) => s.playCount === 0)
  if (mode === 'mistakes') return sentences.filter((s) => (s.lastMistakes ?? 0) > 0)
  return sentences
}

/** Trạng thái bộ: chưa làm / đang làm / xong. */
export function setStatus(s: SentenceSetSummary): 'new' | 'progress' | 'done' {
  if (s.played === 0) return 'new'
  return s.played < s.total ? 'progress' : 'done'
}

/** Mọi thứ tự được chấp nhận: thứ tự chuẩn + các thứ tự thay thế. */
export const validOrders = (s: Sentence) => [s.chunks, ...s.alternatives]

const matchesPrefix = (order: string[], picked: string[]) => picked.every((t, i) => order[i] === t)

/** Ô có chữ `text` có phải là ô đúng tiếp theo không (theo bất kỳ thứ tự hợp lệ nào). */
export const isNextCorrect = (orders: string[][], picked: string[], text: string) =>
  orders.some((o) => matchesPrefix(o, picked) && o[picked.length] === text)

/** Chữ của ô đúng tiếp theo (dùng cho gợi ý). */
export const nextText = (orders: string[][], picked: string[]) =>
  orders.find((o) => matchesPrefix(o, picked))?.[picked.length] ?? null

function shuffle<T>(items: T[]): T[] {
  const a = [...items]
  for (let i = a.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1))
    ;[a[i], a[j]] = [a[j], a[i]]
  }
  return a
}

/** Ô đúng + ô nhiễu, xáo trộn; tránh trường hợp xáo ra đúng luôn thứ tự của câu. */
export function buildTiles(s: Sentence): Tile[] {
  const tiles = [...s.chunks, ...s.distractors].map((text, id) => ({ text, id }))
  const orders = validOrders(s)
  let result = shuffle(tiles)
  for (let i = 0; i < 10; i++) {
    const texts = result.slice(0, s.chunks.length).map((t) => t.text)
    if (!orders.some((o) => o.every((t, k) => texts[k] === t))) break
    result = shuffle(tiles)
  }
  return result
}
