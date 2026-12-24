import { useEffect, useId, useRef, useState } from 'react'
import { Icon } from './Icon'

export interface ActionMenuItem {
  label: string
  onClick: () => void
  danger?: boolean
}

let openMenuClose: (() => void) | null = null

export function ActionMenu({ items, disabled }: { items: ActionMenuItem[]; disabled?: boolean }) {
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const menuId = useId()

  useEffect(() => {
    if (!open) {
      return
    }
    const close = () => setOpen(false)
    if (openMenuClose && openMenuClose !== close) {
      openMenuClose()
    }
    openMenuClose = close

    function onPointerDown(event: MouseEvent) {
      if (rootRef.current && !rootRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    function onKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('mousedown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
      if (openMenuClose === close) {
        openMenuClose = null
      }
    }
  }, [open])

  return (
    <div className="action-menu" ref={rootRef}>
      <button
        type="button"
        className="icon-btn"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        aria-label="Więcej opcji"
        disabled={disabled}
        onClick={() => setOpen((v) => !v)}
      >
        <Icon name="dots" />
      </button>
      {open && (
        <div className="action-menu-list" id={menuId} role="menu">
          {items.map((item) => (
            <button
              key={item.label}
              type="button"
              role="menuitem"
              className={item.danger ? 'action-menu-item danger' : 'action-menu-item'}
              onClick={() => {
                setOpen(false)
                item.onClick()
              }}
            >
              {item.label}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
