import { useState } from 'react'
import type { ExamSummary, JlptLevel } from '../api/types'
import { LEVELS } from './format'

const STORAGE_KEY = 'exam-level'
/** Mục tiêu hiện tại của người học → mặc định mở tab N2. */
const DEFAULT_LEVEL: JlptLevel = 'N2'

const isLevel = (v: string | null): v is JlptLevel => !!v && (LEVELS as readonly string[]).includes(v)

/** Cấp độ đang chọn, nhớ giữa các lần mở app (dùng chung cho Tổng quan và trang Luyện đề). */
export function useSelectedLevel(): [JlptLevel, (l: JlptLevel) => void] {
  const [level, setLevel] = useState<JlptLevel>(() => {
    const saved = localStorage.getItem(STORAGE_KEY)
    return isLevel(saved) ? saved : DEFAULT_LEVEL
  })
  return [
    level,
    (l) => {
      localStorage.setItem(STORAGE_KEY, l)
      setLevel(l)
    },
  ]
}

/** Thứ tự gợi ý: đang làm dở → chưa làm → đã làm; trong mỗi nhóm theo mã đề. */
export function sortForPractice(exams: ExamSummary[]) {
  const rank = (e: ExamSummary) => (e.inProgressAttemptId ? 0 : e.completedAttempts === 0 ? 1 : 2)
  return [...exams].sort((a, b) => rank(a) - rank(b) || a.code.localeCompare(b.code))
}
