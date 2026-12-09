import type { JlptLevel, QuestionSection, ReviewRating } from '../api/types'

export const LEVELS: JlptLevel[] = ['N5', 'N4', 'N3', 'N2', 'N1']

export const SECTION_LABEL: Record<QuestionSection, { vi: string; jp: string }> = {
  Kanji: { vi: 'Chữ Hán', jp: '漢字' },
  Vocabulary: { vi: 'Từ vựng', jp: '語彙' },
  Grammar: { vi: 'Ngữ pháp', jp: '文法' },
  Reading: { vi: 'Đọc hiểu', jp: '読解' },
}

export const RATING_LABEL: Record<ReviewRating, { vi: string; key: string; tone: string }> = {
  Again: { vi: 'Quên', key: '1', tone: 'rose' },
  Hard: { vi: 'Khó', key: '2', tone: 'amber' },
  Good: { vi: 'Nhớ', key: '3', tone: 'emerald' },
  Easy: { vi: 'Dễ', key: '4', tone: 'sky' },
}

export const percent = (part: number, total: number) => (total === 0 ? 0 : Math.round((part / total) * 100))

/** "10 phút", "1 ngày", "2,5 tháng"... từ bây giờ đến thời điểm due. */
export function formatInterval(dueIso: string, from = Date.now()): string {
  const minutes = Math.max(0, Math.round((new Date(dueIso).getTime() - from) / 60000))
  if (minutes < 60) return `${Math.max(1, minutes)} phút`
  const hours = minutes / 60
  if (hours < 23.5) return `${Math.round(hours)} giờ`
  const days = Math.round(hours / 24)
  if (days < 30) return `${days} ngày`
  const months = days / 30
  if (months < 12) return `${months.toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tháng`
  return `${(days / 365).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} năm`
}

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
