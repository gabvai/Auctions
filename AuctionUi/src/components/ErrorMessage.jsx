/** API klaidos pranešimas: bendras tekstas ir (jei yra) klaidos prie laukų. */
export default function ErrorMessage({ error, showFieldErrors = true }) {
  if (!error) return null
  const fieldErrors = showFieldErrors ? Object.values(error.errors ?? {}).flat() : []
  return (
    <div role="alert" className="form-error">
      <p>{error.detail || error.title}</p>
      {fieldErrors.length > 0 && (
        <ul>{fieldErrors.map((m) => <li key={m}>{m}</li>)}</ul>
      )}
    </div>
  )
}

/** Konkretaus lauko klaida (422 validacija). */
export function FieldError({ error, name }) {
  const messages = error?.errors?.[name]
  if (!messages?.length) return null
  return <small className="field-error">{messages.join(' ')}</small>
}
