import { useState } from 'react'
import type { WordNote } from '../api/types'
import { buildNewWordsPrompt } from '../lib/newWords'
import { Button } from './ui'

/** Copy danh sách từ mới thành đoạn văn bản để dán vào chat với Claude. */
export function CopyPromptButton({ notes, variant = 'primary' }: { notes: WordNote[]; variant?: 'primary' | 'secondary' }) {
  const [copied, setCopied] = useState(false)
  return (
    <Button
      variant={variant}
      onClick={async () => {
        await navigator.clipboard.writeText(buildNewWordsPrompt(notes))
        setCopied(true)
        setTimeout(() => setCopied(false), 2000)
      }}
    >
      {copied ? '✓ Đã copy' : `Copy ${notes.length} từ gửi Claude`}
    </Button>
  )
}
