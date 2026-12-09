import { LinkButton } from '../components/ui'

export function NotFoundPage() {
  return (
    <div className="py-20 text-center">
      <p lang="ja" className="text-6xl font-bold text-stone-300">
        迷子
      </p>
      <p className="mt-4 text-stone-600">Không tìm thấy trang này.</p>
      <LinkButton to="/" className="mt-6">
        Về trang chủ
      </LinkButton>
    </div>
  )
}
