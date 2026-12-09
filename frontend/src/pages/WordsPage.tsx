import { useState } from 'react'
import { Link } from 'react-router'
import { useDeleteWordNote, useImportVocabularies, useWordNotes } from '../api/hooks'
import { Button, Card, EmptyState, ErrorBox, LevelBadge, PageTitle, Spinner } from '../components/ui'
import { CopyPromptButton } from '../components/CopyPromptButton'
import { RichText } from '../components/RichText'
import { formatDateTime } from '../lib/format'

const TEMPLATE = `{
  "items": [
    {
      "noteId": 1,
      "term": "慎重", "reading": "しんちょう", "romaji": "shinchou", "hanViet": "THẬN TRỌNG",
      "meaning": "thận trọng, cẩn thận", "wordType": "Tính từ đuôi な", "level": "N3",
      "example": "慎重に運転してください。", "exampleReading": "しんちょうにうんてんしてください。",
      "exampleMeaning": "Hãy lái xe cẩn thận."
    },
    { "term": "コーヒー", "reading": "コーヒー", "romaji": "koohii", "origin": "coffee", "meaning": "cà phê", "wordType": "Danh từ", "level": "N5" }
  ]
}`

/**
 * Từ mới chờ thêm: các từ ghi lại trong lúc làm đề. Copy danh sách gửi Claude → Claude soạn nghĩa và nhập
 * qua API (từ vào flashcard, ghi chú tự được đánh dấu xong). Có ô nhập JSON để dự phòng.
 */
export function WordsPage() {
  const pending = useWordNotes()
  const processed = useWordNotes({ status: 'processed' })
  const remove = useDeleteWordNote()

  return (
    <>
      <PageTitle
        title="Từ mới"
        subtitle="Những từ bạn ghi lại trong lúc làm đề. Copy danh sách gửi cho Claude để soạn nghĩa, Hán Việt, ví dụ và thêm vào flashcard."
        actions={!!pending.data?.length && <CopyPromptButton notes={pending.data} />}
      />

      {pending.isLoading ? (
        <Spinner />
      ) : pending.error ? (
        <ErrorBox error={pending.error} />
      ) : !pending.data?.length ? (
        <EmptyState title="Không có từ nào đang chờ">
          <p className="mt-2 text-sm text-stone-500">
            Khi làm đề, bôi đen chữ trong câu hỏi hoặc gõ vào ô "Từ mới" ở cuối câu để ghi lại.
          </p>
        </EmptyState>
      ) : (
        <Card className="divide-y divide-stone-100 p-0">
          {pending.data.map((n) => (
            <div key={n.id} className="group flex items-start gap-4 px-5 py-3">
              <span lang="ja" className="w-28 shrink-0 text-xl font-bold">
                {n.text}
              </span>
              <div className="min-w-0 flex-1 text-sm">
                {n.context ? (
                  <p lang="ja" className="truncate text-stone-700">
                    <RichText text={n.context} />
                  </p>
                ) : (
                  <p className="text-stone-400">Không gắn với câu hỏi nào</p>
                )}
                <p className="mt-0.5 text-xs text-stone-400">
                  {n.examId && (
                    <>
                      <LevelBadge level={n.level} />{' '}
                      <Link to={`/exams/${n.examId}`} className="hover:text-shu-700">
                        {n.examTitle} · câu {n.questionOrder}
                      </Link>{' '}
                      ·{' '}
                    </>
                  )}
                  {formatDateTime(n.createdAt)} · noteId {n.id}
                </p>
              </div>
              <button
                onClick={() => remove.mutate(n.id)}
                className="text-sm text-stone-400 opacity-0 transition-opacity group-hover:opacity-100 hover:text-rose-600 focus:opacity-100"
              >
                Xoá
              </button>
            </div>
          ))}
        </Card>
      )}

      <div className="mt-8 grid gap-6 lg:grid-cols-2">
        <ImportCard />
        <Card>
          <h2 className="font-bold">Đã thêm vào flashcard gần đây</h2>
          {processed.data?.length ? (
            <ul className="mt-3 flex flex-wrap gap-2">
              {processed.data
                .slice(-30)
                .reverse()
                .map((n) => (
                  <li key={n.id} lang="ja" className="rounded-full bg-emerald-50 px-3 py-0.5 text-sm text-emerald-800 ring-1 ring-emerald-200">
                    {n.text}
                  </li>
                ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-stone-500">Chưa có.</p>
          )}
          <Link to="/flashcards" className="mt-4 inline-block text-sm font-semibold text-shu-700 hover:underline">
            Xem bộ flashcard →
          </Link>
        </Card>
      </div>
    </>
  )
}

function ImportCard() {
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
        <h2 className="font-bold">Nhập từ vựng bằng JSON</h2>
        <button className="text-sm text-stone-500 hover:underline" onClick={() => setJson(TEMPLATE)}>
          Dùng mẫu
        </button>
      </div>
      <p className="mt-1 text-xs text-stone-500">
        Dự phòng khi Claude không gọi được API. Từ được thêm vào flashcard; ghi chú khớp theo <code>noteId</code> hoặc theo
        chữ sẽ tự được đánh dấu xong.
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
          {importVocab.data.flashcardsAdded} thẻ flashcard mới · {importVocab.data.notesResolved} ghi chú đã xử lý.
        </p>
      )}
      <Button className="mt-3" onClick={submit} disabled={!json.trim() || importVocab.isPending}>
        {importVocab.isPending ? 'Đang nhập…' : 'Nhập từ vựng'}
      </Button>
    </Card>
  )
}
