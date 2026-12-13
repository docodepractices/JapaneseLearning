import type { JlptLevel, QuestionSection } from '../api/types'

export const LEVELS: JlptLevel[] = ['N5', 'N4', 'N3', 'N2', 'N1']

export const SECTION_LABEL: Record<QuestionSection, { vi: string; jp: string }> = {
  Kanji: { vi: 'Chữ Hán', jp: '漢字' },
  Vocabulary: { vi: 'Từ vựng', jp: '語彙' },
  Grammar: { vi: 'Ngữ pháp', jp: '文法' },
  Reading: { vi: 'Đọc hiểu', jp: '読解' },
}

export const percent = (part: number, total: number) => (total === 0 ? 0 : Math.round((part / total) * 100))

export const formatDateTime = (iso: string) =>
  new Date(iso).toLocaleString('vi-VN', { dateStyle: 'short', timeStyle: 'short' })

/** Phân loại phiên âm để hiển thị nhãn Hiragana / Katakana. */
export function kanaScript(text: string): 'Hiragana' | 'Katakana' | 'Kana' {
  const hira = /[ぁ-ゖ]/.test(text)
  const kata = /[ァ-ヺ]/.test(text)
  if (hira && !kata) return 'Hiragana'
  if (kata && !hira) return 'Katakana'
  return 'Kana'
}

export const formatClock = (totalSeconds: number) => {
  const s = Math.abs(Math.floor(totalSeconds))
  return `${totalSeconds < 0 ? '-' : ''}${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`
}

/** Có chứa chữ Hán (kể cả ký tự lặp 々). */
export const hasKanji = (text: string) => /[㐀-䶿一-鿿々]/.test(text)

/** "sweater" → "sweater (tiếng Anh)"; giữ nguyên nếu đã ghi rõ ngôn ngữ trong ngoặc, vd "Arbeit (tiếng Đức)". */
export const formatOrigin = (origin: string) => (origin.includes('(') ? origin : `${origin} (tiếng Anh)`)

/** Chuẩn hoá để tìm kiếm: chữ thường, bỏ dấu tiếng Việt (kana giữ nguyên, cả hai phía đều chuẩn hoá giống nhau). */
export const foldText = (text: string) =>
  text.toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[̀-ͯ]/g, '')
