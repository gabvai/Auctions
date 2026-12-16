import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { apiFetch } from '../api/client'
import { FUEL_TYPES, STATUSES, TRANSMISSIONS, formatDate, formatMoney, formatNumber } from '../api/format'
import ErrorMessage from '../components/ErrorMessage'
import Pagination from '../components/Pagination'

// Filtrai – tokie pat kaip API AuctionQuery parametrai
const FILTER_KEYS = ['search', 'make', 'fuelType', 'transmission', 'status', 'minPrice', 'maxPrice', 'minYear', 'maxYear', 'maxMileage']

const SORTS = {
  endsAt: 'Greičiausiai baigiasi',
  '-createdAt': 'Naujausi skelbimai',
  price: 'Pigiausi',
  '-price': 'Brangiausi',
  '-year': 'Naujausi automobiliai',
  mileage: 'Mažiausia rida',
}

function AuctionCard({ auction }) {
  return (
    <article className="card auction-card">
      <img src="/car.svg" alt="" className="auction-image" />
      <div className="auction-card-body">
        <h2 className="auction-title">{auction.title}</h2>
        <p className="muted auction-specs">
          {auction.year} · {formatNumber(auction.mileageKm)} km<br />
          {FUEL_TYPES[auction.fuelType]} · {TRANSMISSIONS[auction.transmission]}<br />
          {auction.city}
        </p>
        <span className={`badge badge-${auction.status.toLowerCase()}`}>{STATUSES[auction.status]}</span>
        <p className="price-label">Dabartinė kaina</p>
        <p className="price">{formatMoney(auction.currentPrice)}</p>
        <p className="muted small">Statymų: {auction.bidCount} · Pabaiga: {formatDate(auction.endsAt)}</p>
        <Link to={`/aukcionai/${auction.categoryId}/${auction.id}`} className="btn btn-secondary btn-block">
          Plačiau
        </Link>
      </div>
    </article>
  )
}

/** 01 Aukcionų sąrašas su kategorijų filtru. Būsena (kategorija, filtrai, puslapis) laikoma adrese. */
export default function AuctionsPage() {
  const [params, setParams] = useSearchParams()
  const [categories, setCategories] = useState(null)
  const [result, setResult] = useState(null)
  const [error, setError] = useState(null)
  const [filtersOpen, setFiltersOpen] = useState(false)

  useEffect(() => {
    apiFetch('/api/categories?pageSize=50').then((page) => setCategories(page.items)).catch(setError)
  }, [])

  const categoryId = params.get('kategorija') ?? categories?.[0]?.id?.toString()
  const page = Number(params.get('page') ?? 1)
  const sort = params.get('sort') ?? 'endsAt'
  const activeFilters = FILTER_KEYS.filter((k) => params.get(k))

  const query = new URLSearchParams({ page, pageSize: 9, sort })
  activeFilters.forEach((k) => query.set(k, params.get(k)))
  const queryString = query.toString()

  useEffect(() => {
    if (!categoryId) return
    let cancelled = false
    apiFetch(`/api/categories/${categoryId}/auctions?${queryString}`)
      .then((data) => !cancelled && (setResult(data), setError(null)))
      .catch((err) => !cancelled && (setResult(null), setError(err)))
    return () => { cancelled = true }
  }, [categoryId, queryString])

  function update(changes) {
    const next = new URLSearchParams(params)
    Object.entries(changes).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    if (!('page' in changes)) next.delete('page')
    setParams(next)
  }

  function applyFilters(e) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    update(Object.fromEntries(FILTER_KEYS.map((k) => [k, form.get(k)?.trim()])))
    setFiltersOpen(false)
  }

  const clearFilters = () => update(Object.fromEntries(FILTER_KEYS.map((k) => [k, ''])))

  return (
    <section>
      <h1 className="page-title">Aukcionai</h1>

      {categories && (
        <div className="category-bar">
          <span className="category-label" id="category-label">Kategorija:</span>
          {/* Desktop – mygtukų eilutė, mobile – išskleidžiamas sąrašas */}
          <ul className="chips hide-mobile" aria-labelledby="category-label">
            {categories.map((c) => (
              <li key={c.id}>
                <button type="button" className="chip" aria-pressed={String(c.id) === categoryId}
                  onClick={() => update({ kategorija: String(c.id) })}>
                  {c.name} <span className="chip-count">({c.auctionCount})</span>
                </button>
              </li>
            ))}
          </ul>
          <div className="field show-mobile">
            <select aria-labelledby="category-label" value={categoryId}
              onChange={(e) => update({ kategorija: e.target.value })}>
              {categories.map((c) => <option key={c.id} value={c.id}>{c.name} ({c.auctionCount})</option>)}
            </select>
          </div>
        </div>
      )}

      <div className="list-layout">
        <aside className={`card filters${filtersOpen ? ' open' : ''}`} id="filters">
          <h2>Filtrai</h2>
          <form className="form" onSubmit={applyFilters} key={params.toString()}>
            <div className="field">
              <label htmlFor="f-search">Paieška</label>
              <input id="f-search" name="search" type="search" placeholder="Pavadinimas, markė, modelis"
                defaultValue={params.get('search') ?? ''} />
            </div>
            <div className="field">
              <label htmlFor="f-make">Markė</label>
              <input id="f-make" name="make" type="text" placeholder="pvz. BMW" defaultValue={params.get('make') ?? ''} />
            </div>
            <div className="field">
              <label htmlFor="f-fuel">Kuro tipas</label>
              <select id="f-fuel" name="fuelType" defaultValue={params.get('fuelType') ?? ''}>
                <option value="">Visi</option>
                {Object.entries(FUEL_TYPES).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="f-transmission">Pavarų dėžė</label>
              <select id="f-transmission" name="transmission" defaultValue={params.get('transmission') ?? ''}>
                <option value="">Visos</option>
                {Object.entries(TRANSMISSIONS).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="f-status">Būsena</label>
              <select id="f-status" name="status" defaultValue={params.get('status') ?? ''}>
                <option value="">Visos</option>
                {Object.entries(STATUSES).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
              </select>
            </div>
            {[['Kaina, €', 'minPrice', 'maxPrice'], ['Pagaminimo metai', 'minYear', 'maxYear']].map(([label, min, max]) => (
              <fieldset className="field range" key={min}>
                <legend>{label}</legend>
                <input name={min} type="number" min="0" placeholder="nuo" aria-label={`${label} nuo`}
                  defaultValue={params.get(min) ?? ''} />
                <input name={max} type="number" min="0" placeholder="iki" aria-label={`${label} iki`}
                  defaultValue={params.get(max) ?? ''} />
              </fieldset>
            ))}
            <div className="field">
              <label htmlFor="f-mileage">Didžiausia rida, km</label>
              <input id="f-mileage" name="maxMileage" type="number" min="0" placeholder="pvz. 150000"
                defaultValue={params.get('maxMileage') ?? ''} />
            </div>
            <div className="actions">
              <button type="submit" className="btn btn-primary">Taikyti</button>
              <button type="button" className="btn btn-secondary" onClick={clearFilters}>Išvalyti</button>
            </div>
          </form>
        </aside>

        <div className="list-main">
          <div className="list-toolbar">
            <button type="button" className="btn btn-secondary show-mobile" aria-expanded={filtersOpen}
              aria-controls="filters" onClick={() => setFiltersOpen(!filtersOpen)}>
              Filtrai{activeFilters.length > 0 && ` (${activeFilters.length})`}
            </button>
            {result && <p className="muted hide-mobile">Rasta aukcionų: {result.totalCount}</p>}
            <div className="field sort">
              <label htmlFor="sort" className="visually-hidden">Rikiuoti</label>
              <select id="sort" value={sort} onChange={(e) => update({ sort: e.target.value })}>
                {Object.entries(SORTS).map(([v, t]) => <option key={v} value={v}>Rikiuoti: {t}</option>)}
              </select>
            </div>
          </div>

          <ErrorMessage error={error} />
          {!error && !result && <p className="muted">Kraunama...</p>}
          {result && result.items.length === 0 && <p className="card">Pagal pasirinktus filtrus aukcionų nerasta.</p>}
          {result && result.items.length > 0 && (
            <>
              <div className="auction-grid">
                {result.items.map((a) => <AuctionCard key={a.id} auction={a} />)}
              </div>
              <Pagination page={result.page} totalPages={result.totalPages}
                onChange={(p) => update({ page: String(p) })} />
            </>
          )}
        </div>
      </div>
    </section>
  )
}
