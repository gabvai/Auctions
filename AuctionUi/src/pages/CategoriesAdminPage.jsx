import { useCallback, useEffect, useState } from 'react'
import { apiFetch } from '../api/client'
import ErrorMessage, { FieldError } from '../components/ErrorMessage'
import Pagination from '../components/Pagination'

/** Kategorijos kūrimo / redagavimo forma. */
function CategoryForm({ category, onSaved, onCancel }) {
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await apiFetch(category ? `/api/categories/${category.id}` : '/api/categories', {
        method: category ? 'PUT' : 'POST',
        body: { name: form.get('name'), description: form.get('description') },
      })
      e.target.reset()
      onSaved()
    } catch (err) {
      setError(err)
    }
    setBusy(false)
  }

  return (
    <form className="card form category-form" onSubmit={handleSubmit} noValidate key={category?.id ?? 'new'}>
      <h2>{category ? 'Redaguoti kategoriją' : 'Nauja kategorija'}</h2>
      <div className="field">
        <label htmlFor="cat-name">Pavadinimas</label>
        <input id="cat-name" name="name" type="text" defaultValue={category?.name ?? ''} placeholder="pvz. Universalas" />
        <small className="hint">2–100 simbolių, unikalus</small>
        <FieldError error={error} name="name" />
      </div>
      <div className="field">
        <label htmlFor="cat-description">Aprašymas</label>
        <textarea id="cat-description" name="description" rows="4" defaultValue={category?.description ?? ''} />
        <small className="hint">10–1000 simbolių</small>
        <FieldError error={error} name="description" />
      </div>
      <ErrorMessage error={error} showFieldErrors={false} />
      <div className="actions">
        <button type="submit" className="btn btn-primary" disabled={busy}>Išsaugoti</button>
        {category && <button type="button" className="btn btn-secondary" onClick={onCancel}>Atšaukti</button>}
      </div>
    </form>
  )
}

/** 06 Kategorijų valdymas (tik administratoriui). */
export default function CategoriesAdminPage() {
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [result, setResult] = useState(null)
  const [error, setError] = useState(null)
  const [editing, setEditing] = useState(null)

  const load = useCallback(() => {
    const query = new URLSearchParams({ page, pageSize: 10 })
    if (search) query.set('search', search)
    apiFetch(`/api/categories?${query}`).then(setResult).catch(setError)
  }, [page, search])

  useEffect(load, [load])

  function handleSearch(e) {
    e.preventDefault()
    setPage(1)
    setSearch(new FormData(e.currentTarget).get('search').trim())
  }

  async function remove(category) {
    if (!window.confirm(`Ištrinti kategoriją „${category.name}“?`)) return
    setError(null)
    try {
      await apiFetch(`/api/categories/${category.id}`, { method: 'DELETE' })
      load()
    } catch (err) {
      setError(err)
    }
  }

  return (
    <section>
      <h1 className="page-title">Kategorijų valdymas</h1>
      <div className="admin-layout">
        <div className="card">
          <form className="search-form" onSubmit={handleSearch} role="search">
            <label htmlFor="cat-search" className="visually-hidden">Ieškoti kategorijos</label>
            <input id="cat-search" name="search" type="search" placeholder="Ieškoti kategorijos" />
            <button type="submit" className="btn btn-secondary">Ieškoti</button>
          </form>
          <ErrorMessage error={error} />
          {result && result.items.length === 0 && <p className="muted">Kategorijų nerasta.</p>}
          {result && result.items.length > 0 && (
            <table className="table">
              <thead>
                <tr><th>Pavadinimas</th><th>Aprašymas</th><th>Aukcionų</th><th>Veiksmai</th></tr>
              </thead>
              <tbody>
                {result.items.map((c) => (
                  <tr key={c.id}>
                    <td data-label="Pavadinimas"><strong>{c.name}</strong></td>
                    <td data-label="Aprašymas" className="truncate" title={c.description}>{c.description}</td>
                    <td data-label="Aukcionų">{c.auctionCount}</td>
                    <td data-label="Veiksmai">
                      <div className="actions">
                        <button type="button" className="btn btn-secondary btn-small" onClick={() => setEditing(c)}>Redaguoti</button>
                        <button type="button" className="btn btn-secondary btn-small" onClick={() => remove(c)}
                          disabled={c.auctionCount > 0}
                          title={c.auctionCount > 0 ? 'Kategorijoje yra aukcionų – ištrinti negalima' : undefined}>
                          Ištrinti
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          <p className="hint">Kategorijos, kurioje yra aukcionų, ištrinti negalima.</p>
          {result && <Pagination page={result.page} totalPages={result.totalPages} onChange={setPage} />}
        </div>
        <CategoryForm category={editing} onSaved={() => { setEditing(null); load() }} onCancel={() => setEditing(null)} />
      </div>
    </section>
  )
}
