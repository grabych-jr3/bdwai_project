export function ErrorBanner({ message }: { message: string }) {
  return (
    <div className="alert alert-error" role="alert">
      {message}
    </div>
  )
}

export function SuccessBanner({ message }: { message: string }) {
  return (
    <div className="alert alert-success" role="status">
      {message}
    </div>
  )
}

export function Loading({ text = 'Ładowanie…' }: { text?: string }) {
  return <p className="muted loading">{text}</p>
}

export function Empty({ text }: { text: string }) {
  return <p className="empty">{text}</p>
}
