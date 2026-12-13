import { useEffect, useRef, type ButtonHTMLAttributes, type ReactNode } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/client'

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger'

const VARIANT: Record<Variant, string> = {
  primary: 'bg-shu-600 text-white hover:bg-shu-700 disabled:bg-stone-300',
  secondary: 'bg-white text-ink ring-1 ring-stone-300 hover:bg-stone-50 disabled:text-stone-400',
  ghost: 'text-stone-600 hover:bg-stone-100 hover:text-ink',
  danger: 'bg-white text-rose-700 ring-1 ring-rose-200 hover:bg-rose-50',
}

const base =
  'inline-flex items-center justify-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-shu-500'

export function Button({
  variant = 'primary',
  className = '',
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }) {
  return <button {...props} className={`${base} ${VARIANT[variant]} ${className}`} />
}

/** Chữ trong `el` đang được bôi đen (người dùng kéo chuột để copy, không phải bấm). */
function selectingIn(el: HTMLElement) {
  const sel = window.getSelection()
  return !!sel && !sel.isCollapsed && sel.toString().trim() !== '' && !!sel.anchorNode && el.contains(sel.anchorNode)
}

/**
 * Vùng bấm được nhưng vẫn bôi đen/copy chữ được, kể cả khi bị khoá. Dùng thay `<button>` cho nội dung cần copy
 * (đáp án, ô chữ, thẻ flashcard): trình duyệt không cho bôi đen chữ trong `<button>`, nhất là khi `disabled`.
 * Kéo chuột bôi đen không tính là bấm. Khoá thì có `aria-disabled` (style bằng `aria-disabled:`).
 */
export function Pressable({
  onPress,
  disabled = false,
  className = '',
  children,
}: {
  onPress: () => void
  disabled?: boolean
  className?: string
  children: ReactNode
}) {
  return (
    <div
      role="button"
      tabIndex={disabled ? -1 : 0}
      aria-disabled={disabled || undefined}
      onClick={(e) => {
        if (!disabled && !selectingIn(e.currentTarget)) onPress()
      }}
      onKeyDown={(e) => {
        if (disabled || e.target !== e.currentTarget || (e.key !== 'Enter' && e.key !== ' ')) return
        e.preventDefault()
        e.stopPropagation()
        onPress()
      }}
      className={`select-text ${disabled ? '' : 'cursor-pointer'} ${className}`}
    >
      {children}
    </div>
  )
}

export function LinkButton({
  to,
  variant = 'primary',
  className = '',
  children,
}: {
  to: string
  variant?: Variant
  className?: string
  children: ReactNode
}) {
  return (
    <Link to={to} className={`${base} ${VARIANT[variant]} ${className}`}>
      {children}
    </Link>
  )
}

export function Card({
  className = '',
  tone = 'default',
  children,
}: {
  className?: string
  tone?: 'default' | 'amber'
  children: ReactNode
}) {
  const toneClass = tone === 'amber' ? 'bg-amber-50 ring-amber-200' : 'bg-white ring-stone-200/80'
  return <div className={`rounded-2xl p-5 shadow-sm ring-1 ${toneClass} ${className}`}>{children}</div>
}

/** Mã đề dạng "N3-0001": phần cấp độ nền đậm, phần số nền trắng. */
export function ExamCode({ code }: { code: string | null }) {
  if (!code) return null
  const [level, num] = code.split('-')
  return (
    <span className="inline-flex shrink-0 overflow-hidden rounded-md font-mono text-xs font-bold ring-1 ring-ink">
      <span className="bg-ink px-1.5 py-0.5 text-white">{level}</span>
      <span className="bg-white px-1.5 py-0.5 text-ink">{num}</span>
    </span>
  )
}

export function LevelBadge({ level }: { level: string | null }) {
  if (!level) return null
  return (
    <span className="inline-flex items-center rounded-md bg-ink px-1.5 py-0.5 text-xs font-bold tracking-wide text-white">
      {level}
    </span>
  )
}

export function ProgressBar({ value, tone = 'shu' }: { value: number; tone?: 'shu' | 'emerald' }) {
  return (
    <div className="h-2 w-full overflow-hidden rounded-full bg-stone-200">
      <div
        className={`h-full rounded-full transition-all duration-500 ${tone === 'shu' ? 'bg-shu-500' : 'bg-emerald-500'}`}
        style={{ width: `${Math.min(100, Math.max(0, value))}%` }}
      />
    </div>
  )
}

export function Spinner({ label = 'Đang tải…' }: { label?: string }) {
  return (
    <div className="flex items-center justify-center gap-3 py-16 text-stone-500">
      <span className="size-5 animate-spin rounded-full border-2 border-stone-300 border-t-shu-600" />
      {label}
    </div>
  )
}

export function ErrorBox({ error }: { error: unknown }) {
  const message = error instanceof Error ? error.message : 'Đã có lỗi xảy ra.'
  const details = error instanceof ApiError ? error.details : []
  return (
    <div className="rounded-xl bg-rose-50 p-4 text-sm text-rose-800 ring-1 ring-rose-200">
      <p className="font-semibold">{message}</p>
      {details.length > 0 && (
        <ul className="mt-2 list-disc space-y-0.5 pl-5">
          {details.map((d) => (
            <li key={d}>{d}</li>
          ))}
        </ul>
      )}
    </div>
  )
}

export function PageTitle({
  title,
  subtitle,
  actions,
}: {
  title: ReactNode
  subtitle?: ReactNode
  actions?: ReactNode
}) {
  return (
    <div className="mb-6 flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">{title}</h1>
        {subtitle && <p className="mt-1 text-stone-500">{subtitle}</p>}
      </div>
      {actions && <div className="flex gap-2">{actions}</div>}
    </div>
  )
}

/**
 * Popup xác nhận (modal `<dialog>`): Esc hoặc bấm nền để huỷ. Hiện khi `open`; `error` hiện ngay trong popup.
 */
export function ConfirmDialog({
  open,
  title,
  children,
  confirmLabel = 'Xác nhận',
  busy = false,
  error,
  onConfirm,
  onCancel,
}: {
  open: boolean
  title: string
  children?: ReactNode
  confirmLabel?: string
  busy?: boolean
  error?: unknown
  onConfirm: () => void
  onCancel: () => void
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const d = ref.current
    if (!d) return
    if (open && !d.open) d.showModal()
    if (!open && d.open) d.close()
  }, [open])

  return (
    <dialog
      ref={ref}
      onCancel={(e) => {
        e.preventDefault()
        if (!busy) onCancel()
      }}
      onClick={(e) => {
        if (e.target === e.currentTarget && !busy) onCancel()
      }}
      className="m-auto w-[calc(100%-2rem)] max-w-md rounded-2xl bg-white p-0 text-ink shadow-xl backdrop:bg-black/40"
    >
      <div className="p-6">
        <h2 className="text-lg font-bold">{title}</h2>
        {children && <div className="mt-2 text-sm text-stone-600">{children}</div>}
        {error != null && (
          <div className="mt-3">
            <ErrorBox error={error} />
          </div>
        )}
        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={onCancel} disabled={busy} autoFocus>
            Huỷ
          </Button>
          <Button
            onClick={onConfirm}
            disabled={busy}
            className="!bg-rose-600 hover:!bg-rose-700 disabled:!bg-stone-300"
          >
            {busy ? 'Đang xoá…' : confirmLabel}
          </Button>
        </div>
      </div>
    </dialog>
  )
}

export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="rounded-2xl border-2 border-dashed border-stone-200 px-6 py-12 text-center">
      <p className="font-semibold text-stone-700">{title}</p>
      {children && <div className="mt-2 text-sm text-stone-500">{children}</div>}
    </div>
  )
}
