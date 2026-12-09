/** Hiển thị nội dung câu hỏi: giữ xuống dòng, phần trong __…__ được gạch chân. */
export function RichText({ text, className = '' }: { text: string; className?: string }) {
  const parts = text.split(/__(.+?)__/g)
  return (
    <span lang="ja" className={`whitespace-pre-line ${className}`}>
      {parts.map((part, i) =>
        i % 2 === 1 ? (
          <u key={i} className="decoration-shu-500 decoration-2 underline-offset-[6px]">
            {part}
          </u>
        ) : (
          part
        ),
      )}
    </span>
  )
}
