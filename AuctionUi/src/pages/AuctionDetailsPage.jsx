import { useCallback, useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { apiFetch } from '../api/client'
import { FUEL_TYPES, STATUSES, TRANSMISSIONS, formatDate, formatMoney, formatNumber } from '../api/format'
import { useAuth } from '../auth/AuthContext'
import ErrorMessage from '../components/ErrorMessage'
import Modal from '../components/Modal'
import Pagination from '../components/Pagination'

/** 05 Statymo patvirtinimo modalinis langas. */
function BidConfirmModal({ summary, amount, onClose, onDone }) {
  const { auction } = summary
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function confirm() {
    setBusy(true)
    setError(null)
    try {
      await apiFetch(`/api/categories/${auction.categoryId}/auctions/${auction.id}/bids`, { method: 'POST', body: { amount } })
      onDone()
    } catch (err) {
      setError(err)
      setBusy(false)
    }
  }

  return (
    <Modal title="Patvirtinkite statymą" onClose={onClose}>
      <dl className="summary-list">
        <div><dt>Aukcionas</dt><dd>{auction.title}</dd></div>
        <div><dt>Dabartinė kaina</dt><dd>{formatMoney(summary.currentPrice)}</dd></div>
        <div><dt>Mažiausias statymas</dt><dd>{formatMoney(summary.nextMinimumBid)}</dd></div>
        <div className="summary-total"><dt>Jūsų statymas</dt><dd>{formatMoney(amount)}</dd></div>
      </dl>
      <p className="muted small">Statymą galėsite padidinti arba atšaukti, kol aukcionas vyksta.</p>
      <ErrorMessage error={error} />
      <div className="actions actions-end">
        <button type="button" className="btn btn-secondary" onClick={onClose}>Atšaukti</button>
        <button type="button" className="btn btn-primary" onClick={confirm} disabled={busy}>Patvirtinti</button>
      </div>
    </Modal>
  )
}

/** Statymo eilutė: autorius gali padidinti, autorius arba administratorius – atšaukti (tik kol aukcionas vyksta). */
function BidRow({ bid, active, onChanged, onError }) {
  const { user, isAdmin } = useAuth()
  const [editing, setEditing] = useState(false)
  const mine = user?.id === bid.bidderId
  const url = `/api/categories/${bid.categoryId}/auctions/${bid.auctionId}/bids/${bid.id}`

  async function increase(e) {
    e.preventDefault()
    const amount = Number(new FormData(e.currentTarget).get('amount'))
    try {
      await apiFetch(url, { method: 'PUT', body: { amount } })
      setEditing(false)
      onChanged()
    } catch (err) {
      onError(err)
    }
  }

  async function cancel() {
    if (!window.confirm(`Atšaukti ${formatMoney(bid.amount)} statymą?`)) return
    try {
      await apiFetch(url, { method: 'DELETE' })
      onChanged()
    } catch (err) {
      onError(err)
    }
  }

  return (
    <tr>
      <td data-label="Statytojas">{bid.bidderName}{mine && ' (jūs)'}</td>
      <td data-label="Suma"><strong>{formatMoney(bid.amount)}</strong></td>
      <td data-label="Laikas">{formatDate(bid.createdAt)}</td>
      {active && <td data-label="Veiksmai">
        {editing && (
          <form className="inline-form" onSubmit={increase}>
            <input name="amount" type="number" min={bid.amount + 0.01} step="0.01" required
              aria-label="Nauja suma, €" defaultValue={bid.amount} />
            <button type="submit" className="btn btn-primary btn-small">Išsaugoti</button>
            <button type="button" className="btn btn-secondary btn-small" onClick={() => setEditing(false)}>Atšaukti</button>
          </form>
        )}
        {!editing && (
          <div className="actions">
            {mine && <button type="button" className="btn btn-secondary btn-small" onClick={() => setEditing(true)}>Padidinti</button>}
            {(mine || isAdmin) && <button type="button" className="btn btn-secondary btn-small" onClick={cancel}>Atšaukti</button>}
          </div>
        )}
      </td>}
    </tr>
  )
}

/** 02 Aukciono detalės ir statymų sąrašas. */
export default function AuctionDetailsPage() {
  const { categoryId, auctionId } = useParams()
  const { user, isAuthenticated, isAdmin } = useAuth()
  const navigate = useNavigate()
  const [summary, setSummary] = useState(null)
  const [bids, setBids] = useState(null)
  const [bidPage, setBidPage] = useState(1)
  const [error, setError] = useState(null)
  const [actionError, setActionError] = useState(null)
  const [bidsError, setBidsError] = useState(null)
  const [bidAmount, setBidAmount] = useState(null) // ne null – atidarytas patvirtinimo langas

  const base = `/api/categories/${categoryId}/auctions/${auctionId}`

  const load = useCallback(() => {
    Promise.all([apiFetch(`${base}/summary`), apiFetch(`${base}/bids?page=${bidPage}&pageSize=10`)])
      .then(([s, b]) => { setSummary(s); setBids(b); setError(null) })
      .catch(setError)
  }, [base, bidPage])

  useEffect(load, [load])

  if (error) return <ErrorMessage error={error} />
  if (!summary) return <p className="muted">Kraunama...</p>

  const { auction, category } = summary
  const active = auction.status === 'Active'
  const canManage = user && (user.id === auction.sellerId || isAdmin)
  const isSeller = user?.id === auction.sellerId

  function openBid(e) {
    e.preventDefault()
    setActionError(null)
    setBidAmount(Number(new FormData(e.currentTarget).get('amount')))
  }

  async function deleteAuction() {
    if (!window.confirm(`Ištrinti aukcioną „${auction.title}“?`)) return
    try {
      await apiFetch(base, { method: 'DELETE' })
      navigate(`/?kategorija=${categoryId}`)
    } catch (err) {
      setActionError(err)
    }
  }

  const specs = [
    ['Markė', auction.make], ['Modelis', auction.model], ['Metai', auction.year],
    ['Rida', `${formatNumber(auction.mileageKm)} km`], ['Kuras', FUEL_TYPES[auction.fuelType]],
    ['Pavarų dėžė', TRANSMISSIONS[auction.transmission]],
    ['Variklis', auction.engineCapacity ? `${String(auction.engineCapacity).replace('.', ',')} l` : '–'],
    ['Galia', `${auction.powerKw} kW`], ['Spalva', auction.color], ['VIN', auction.vin],
    ['Miestas', auction.city], ['Pardavėjas', auction.sellerName],
  ]

  return (
    <section>
      <nav className="breadcrumb" aria-label="Kelias">
        <Link to="/">Aukcionai</Link> › <Link to={`/?kategorija=${category.id}`}>{category.name}</Link> › <span>{auction.title}</span>
      </nav>
      <h1 className="page-title">{auction.title}</h1>

      <div className="details-layout">
        <div className="details-main">
          <img src="/car.svg" alt="" className="card details-image" />
          <div className="card">
            <h2>Automobilio duomenys</h2>
            <dl className="specs">
              {specs.map(([k, v]) => <div key={k}><dt>{k}</dt><dd>{v}</dd></div>)}
            </dl>
            <h2>Aprašymas</h2>
            <p className="description">{auction.description}</p>
          </div>
        </div>

        <aside className="card bid-panel">
          <div className="bid-panel-top">
            <span className={`badge badge-${auction.status.toLowerCase()}`}>{STATUSES[auction.status]}</span>
            <span className="muted small">{summary.timeRemaining}</span>
          </div>
          <p className="price-label">{auction.status === 'Ended' ? 'Galutinė kaina' : 'Dabartinė kaina'}</p>
          <p className="price price-large">{formatMoney(summary.currentPrice)}</p>
          <ul className="facts">
            {summary.nextMinimumBid && <li>Kitas statymas nuo: <strong>{formatMoney(summary.nextMinimumBid)}</strong></li>}
            <li>Statymų: {summary.bidCount} · Dalyvių: {summary.uniqueBidders}</li>
            {summary.leadingBid && <li>Pirmauja: {summary.leadingBid.bidderName}</li>}
            {summary.winner && <li>Laimėtojas: <strong>{summary.winner.bidderName}</strong></li>}
            <li>Pradžia: {formatDate(auction.startsAt)}</li>
            <li>Pabaiga: {formatDate(auction.endsAt)}</li>
          </ul>

          {active && isAuthenticated && !isSeller && (
            <form className="form" onSubmit={openBid}>
              <div className="field">
                <label htmlFor="bid-amount">Jūsų statymas, €</label>
                <input id="bid-amount" name="amount" type="number" step="0.01" required
                  min={summary.nextMinimumBid} defaultValue={summary.nextMinimumBid} />
              </div>
              <button type="submit" className="btn btn-primary btn-block">Statyti</button>
            </form>
          )}
          {active && !isAuthenticated && (
            <p>Norėdami statyti, <Link to="/prisijungti" state={{ from: `/aukcionai/${categoryId}/${auctionId}` }}>prisijunkite</Link>.</p>
          )}
          {active && isSeller && <p className="muted small">Tai jūsų aukcionas – statyti jame negalite.</p>}

          {canManage && (
            <div className="actions owner-actions">
              {auction.status !== 'Ended' && (
                <Link to={`/aukcionai/${categoryId}/${auctionId}/redaguoti`} className="btn btn-secondary">Redaguoti</Link>
              )}
              <button type="button" className="btn btn-secondary" onClick={deleteAuction}>Ištrinti</button>
            </div>
          )}
          <ErrorMessage error={actionError} />
        </aside>
      </div>

      <div className="card bids">
        <h2>Statymai ({bids.totalCount})</h2>
        {bids.items.length === 0 ? (
          <p className="muted">Statymų dar nėra.</p>
        ) : (
          <table className="table">
            <thead>
              <tr><th>Statytojas</th><th>Suma</th><th>Laikas</th>{active && <th>Veiksmai</th>}</tr>
            </thead>
            <tbody>
              {bids.items.map((b) => (
                <BidRow key={b.id} bid={{ ...b, categoryId }} active={active}
                  onChanged={() => { setBidsError(null); load() }} onError={setBidsError} />
              ))}
            </tbody>
          </table>
        )}
        <ErrorMessage error={bidsError} />
        <Pagination page={bids.page} totalPages={bids.totalPages} onChange={setBidPage} />
      </div>

      {bidAmount !== null && (
        <BidConfirmModal summary={summary} amount={bidAmount} onClose={() => setBidAmount(null)}
          onDone={() => { setBidAmount(null); load() }} />
      )}
    </section>
  )
}
