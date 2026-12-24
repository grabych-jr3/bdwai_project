import { Icon } from './Icon'

export function ErrorBanner({ message }: { message: string }) {
  return (
    <div className="alert alert-error" role="alert">
      <Icon name="error" />
      <span>{message}</span>
    </div>
  )
}

export function SuccessBanner({ message }: { message: string }) {
  return (
    <div className="alert alert-success" role="status">
      <Icon name="success" />
      <span>{message}</span>
    </div>
  )
}

export function Loading({ text = 'Ładowanie…' }: { text?: string }) {
  return <p className="muted loading">{text}</p>
}

export function Empty({ text }: { text: string }) {
  return (
    <div className="empty">
      <Icon name="inbox" size={32} />
      <p>{text}</p>
    </div>
  )
}
