import { useState } from 'react'
import { Link } from 'react-router'
import { exportExam, useDeleteExam, useExams, useImportExam, useSyncContent } from '../api/hooks'
import { Button, Card, ErrorBox, ExamCode, PageTitle, Spinner } from '../components/ui'

const TEMPLATE = `{
  "title": "JLPT N4 – Đề số 1",
  "description": "Mô tả ngắn",
  "level": "N4",
  "durationMinutes": 30,
  "questions": [
    {
      "section": "Kanji",
      "content": "この __漢字__ の よみかたは？",
      "explanation": "Giải thích vì sao đáp án đúng…",
      "options": [
        { "content": "かんじ", "isCorrect": true },
        { "content": "かんし", "explanation": "Vì sao sai (tuỳ chọn)" }
      ]
    }
  ]
}`

export function AdminPage() {
  const [json, setJson] = useState('')
  const [parseError, setParseError] = useState<string | null>(null)
  const importExam = useImportExam()
  const exams = useExams()
  const del = useDeleteExam()

  const submit = () => {
    setParseError(null)
    let body: unknown
    try {
      body = JSON.parse(json)
    } catch (e) {
      setParseError(`JSON không hợp lệ: ${(e as Error).message}`)
      return
    }
    importExam.mutate(body, { onSuccess: () => setJson('') })
  }

  const download = async (id: number, title: string) => {
    const data = await exportExam(id)
    const url = URL.createObjectURL(new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' }))
    const a = Object.assign(document.createElement('a'), { href: url, download: `${title}.json` })
    a.click()
    URL.revokeObjectURL(url)
  }

  return (
    <>
      <PageTitle title="Quản lý đề thi" subtitle="Nhập đề mới bằng JSON, xuất hoặc xoá đề có sẵn." />

      <SyncCard />

      <div className="grid gap-6 lg:grid-cols-[3fr_2fr]">
        <Card>
          <div className="mb-3 flex items-center justify-between">
            <h2 className="font-bold">Nhập đề từ JSON</h2>
            <div className="flex gap-2 text-sm">
              <label className="cursor-pointer font-semibold text-shu-700 hover:underline">
                Chọn file…
                <input
                  type="file"
                  accept=".json,application/json"
                  className="hidden"
                  onChange={async (e) => {
                    const file = e.target.files?.[0]
                    if (file) setJson(await file.text())
                    e.target.value = ''
                  }}
                />
              </label>
              <button className="text-stone-500 hover:underline" onClick={() => setJson(TEMPLATE)}>
                Dùng mẫu
              </button>
            </div>
          </div>
          <textarea
            value={json}
            onChange={(e) => setJson(e.target.value)}
            spellCheck={false}
            placeholder="Dán nội dung JSON của đề vào đây…"
            className="h-96 w-full rounded-lg bg-stone-50 p-3 font-mono text-xs ring-1 ring-stone-200 outline-none focus:ring-2 focus:ring-shu-500"
          />
          <p className="mt-2 text-xs text-stone-500">
            Phần gạch chân trong câu hỏi viết trong <code>__hai dấu gạch dưới__</code>. Mỗi câu phải có đúng 1 đáp án đúng.
            Section: Kanji | Vocabulary | Grammar | Reading.
          </p>
          {(parseError || importExam.error) && (
            <div className="mt-3">{parseError ? <ErrorBox error={new Error(parseError)} /> : <ErrorBox error={importExam.error} />}</div>
          )}
          {importExam.data && (
            <p className="mt-3 rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800 ring-1 ring-emerald-200">
              Đã nhập đề {importExam.data.code} ({importExam.data.questionCount} câu) · {importExam.data.vocabulariesCreated} từ mới ·{' '}
              {importExam.data.vocabulariesUpdated} từ cập nhật.{' '}
              <Link to={`/exams/${importExam.data.examId}`} className="font-semibold underline">
                Xem đề
              </Link>
            </p>
          )}
          <Button className="mt-4" onClick={submit} disabled={!json.trim() || importExam.isPending}>
            {importExam.isPending ? 'Đang nhập…' : 'Nhập đề'}
          </Button>
        </Card>

        <Card>
          <h2 className="mb-3 font-bold">Đề hiện có</h2>
          {exams.isLoading && <Spinner />}
          <ul className="divide-y divide-stone-100">
            {exams.data?.map((e) => (
              <li key={e.id} className="flex items-center gap-2 py-2.5 text-sm">
                <ExamCode code={e.code} />
                <Link to={`/exams/${e.id}`} className="flex-1 truncate font-medium hover:text-shu-700">
                  {e.title}
                </Link>
                <button className="text-stone-500 hover:text-ink" onClick={() => download(e.id, `${e.code} ${e.title}`)}>
                  Xuất
                </button>
                <button
                  className="text-stone-400 hover:text-rose-600"
                  onClick={() =>
                    confirm(`Xoá đề "${e.title}"? Lịch sử làm bài của đề cũng bị xoá (flashcard được giữ lại).`) &&
                    del.mutate(e.id)
                  }
                >
                  Xoá
                </button>
              </li>
            ))}
          </ul>
        </Card>
      </div>
    </>
  )
}

/** Đồng bộ thư mục content/ (nơi lưu gốc đề + từ vựng trong repo) vào database. */
function SyncCard() {
  const sync = useSyncContent()
  const r = sync.data
  return (
    <Card className="mb-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-bold">Thư mục content</h2>
          <p className="text-sm text-stone-500">
            Đề (<code>content/exams/Nx/</code>), từ vựng (<code>content/vocabularies/</code>) và câu ghép
            (<code>content/sentences/Nx/</code>) lưu dạng JSON trong source code,
            tự đồng bộ khi khởi động backend. Bấm để đồng bộ ngay sau khi thêm file.
          </p>
        </div>
        <Button variant="secondary" onClick={() => sync.mutate()} disabled={sync.isPending}>
          {sync.isPending ? 'Đang đồng bộ…' : 'Đồng bộ thư mục content'}
        </Button>
      </div>
      {sync.error && (
        <div className="mt-3">
          <ErrorBox error={sync.error} />
        </div>
      )}
      {r && (
        <div className="mt-3 space-y-2 text-sm">
          {r.root === null ? (
            <p className="text-amber-700">Không tìm thấy thư mục content (cấu hình Content:Path).</p>
          ) : (
            <p className="rounded-lg bg-emerald-50 p-3 text-emerald-800 ring-1 ring-emerald-200">
              {r.examsImported.length ? `Nhập ${r.examsImported.length} đề mới: ${r.examsImported.join(', ')}` : 'Không có đề mới'} ·{' '}
              {r.examsUnchanged} đề đã có · {r.vocabularyFiles} file từ vựng ({r.vocabulariesCreated} từ mới, {r.flashcardsAdded} thẻ mới)
              {' '}· câu ghép: {r.sentences.sets} bộ, {r.sentences.created} câu mới, {r.sentences.updated} cập nhật, {r.sentences.removed} xoá
            </p>
          )}
          {r.errors.map((e) => (
            <p key={e} className="rounded-lg bg-rose-50 p-2 font-mono text-xs text-rose-800 ring-1 ring-rose-200">
              {e}
            </p>
          ))}
        </div>
      )}
    </Card>
  )
}
