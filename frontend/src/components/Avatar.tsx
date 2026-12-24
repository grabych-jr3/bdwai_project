export function Avatar({ name }: { name: string }) {
  const parts = name.trim().split(/\s+/)
  const first = parts[0]?.charAt(0) ?? ''
  const last = parts.length > 1 ? parts[parts.length - 1].charAt(0) : ''

  return (
    <span className="avatar" aria-hidden="true">
      {(first + last).toUpperCase()}
    </span>
  )
}
