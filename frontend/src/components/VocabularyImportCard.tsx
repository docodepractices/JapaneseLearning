import { useState } from 'react'
import { useImportVocabularies } from '../api/hooks'
import { Button, Card, ErrorBox } from './ui'

const TEMPLATE = `{
  "items": [
    {
      "term": "慎重", "reading": "しんちょう", "romaji": "shinchou", "hanViet": "THẬN TRỌNG",
      "meaning": "thận trọng, cẩn thận", "wordType": "Tính từ đuôi な", "level": "N3",
      "example": "慎重に運転してください。", "exampleReading": "しんちょうにうんてんしてください。",
      "exampleMeaning": "Hãy lái xe cẩn thận."
    },
    { "term": "コーヒー", "reading": "コーヒー", "romaji": "koohii", "origin": "coffee", "meaning": "cà phê", "wordType": "Danh từ", "level": "N5" }
  ]
}`

/**
 * Thêm từ vào flashcard bằng JSON (Claude soạn trong chat từ những từ người dùng copy từ đề).
 * Từ đã có (trùng chữ + cách đọc) thì được cập nhật, không tạo thẻ mới.
 */
export function VocabularyImportCard() {
  const [json, setJson] = useState('')
  const [parseError, setParseError] = useState<string | null>(null)
  const importVocab = useImportVocabularies()

  const submit = () => {
    setParseError(null)
    let body: unknown
    try {
      body = JSON.parse(json)
    } catch (e) {
      setParseError(`JSON không hợp lệ: ${(e as Error).message}`)
      return
    }
    importVocab.mutate(body, { onSuccess: () => setJson('') })
  }

  return (
    <Card>
      <div className="flex items-center justify-between">
        <h2 className="font-bold">Thêm từ bằng JSON</h2>
        <button className="text-sm text-stone-500 hover:underline" onClick={() => setJson(TEMPLATE)}>
          Dùng mẫu
        </button>
      </div>
      <p className="mt-1 text-xs text-stone-500">
        Copy từ chưa biết trong đề gửi Claude, dán JSON Claude trả về vào đây. Từ đã có sẽ được cập nhật thông tin.
      </p>
      <textarea
        value={json}
        onChange={(e) => setJson(e.target.value)}
        spellCheck={false}
        placeholder='{ "items": [ … ] }'
        className="mt-3 h-48 w-full rounded-lg bg-stone-50 p-3 font-mono text-xs ring-1 ring-stone-200 outline-none focus:ring-2 focus:ring-shu-500"
      />
      {(parseError || importVocab.error) && (
        <div className="mt-3">{parseError ? <ErrorBox error={new Error(parseError)} /> : <ErrorBox error={importVocab.error} />}</div>
      )}
      {importVocab.data && (
        <p className="mt-3 rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800 ring-1 ring-emerald-200">
          {importVocab.data.vocabulariesCreated} từ mới · {importVocab.data.vocabulariesUpdated} từ cập nhật ·{' '}
          {importVocab.data.flashcardsAdded} thẻ flashcard mới.
          {!!importVocab.data.items.length && (
            <span lang="ja" className="mt-1 block">
              {importVocab.data.items.map((i) => i.term).join('、')}
            </span>
          )}
        </p>
      )}
      <Button className="mt-3" onClick={submit} disabled={!json.trim() || importVocab.isPending}>
        {importVocab.isPending ? 'Đang nhập…' : 'Thêm vào flashcard'}
      </Button>
    </Card>
  )
}
