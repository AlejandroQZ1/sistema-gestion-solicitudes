import { useEffect, useId, useRef } from 'react'

export default function MessageDialog({
  title,
  children,
  onClose,
  onConfirm,
  busy = false,
  confirmLabel = 'Sí',
  busyLabel = 'Procesando…',
}) {
  const dialog = useRef(null)
  const titleId = useId()
  const messageId = useId()

  useEffect(() => {
    const element = dialog.current
    element.showModal()
    return () => element.close()
  }, [])

  return (
    <dialog
      ref={dialog}
      className="message-dialog card shadow"
      aria-labelledby={titleId}
      aria-describedby={messageId}
      onCancel={(event) => {
        event.preventDefault()
        if (!busy) onClose()
      }}
    >
      <h2 className="h5 card-header" id={titleId}>{title}</h2>
      <div className="card-body" id={messageId}>{children}</div>
      <div className="card-footer d-flex justify-content-end gap-2">
        <button type="button" className="btn btn-secondary" disabled={busy} onClick={onClose}>
          {onConfirm ? 'No' : 'Aceptar'}
        </button>
        {onConfirm && (
          <button type="button" className="btn btn-danger" disabled={busy} onClick={onConfirm}>
            {busy ? busyLabel : confirmLabel}
          </button>
        )}
      </div>
    </dialog>
  )
}
