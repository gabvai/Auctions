import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { apiFetch } from '../api/client'
import { FUEL_TYPES, TRANSMISSIONS, toLocalInput } from '../api/format'
import { useAuth } from '../auth/AuthContext'
import ErrorMessage, { FieldError } from '../components/ErrorMessage'

const EMPTY = {
  title: '', description: '', make: '', model: '', year: '', mileageKm: '', fuelType: 'Petrol',
  transmission: 'Automatic', engineCapacity: '', powerKw: '', color: '', vin: '', city: '',
  startingPrice: '', minIncrement: '', startsAt: '', endsAt: '',
}

/** Formos laukas su etikete, užuomina ir API klaida. */
function Field({ id, label, hint, error, children, wide }) {
  return (
    <div className={`field${wide ? ' field-wide' : ''}`}>
      <label htmlFor={id}>{label}</label>
      {children}
      {hint && <small className="hint">{hint}</small>}
      <FieldError error={error} name={id} />
    </div>
  )
}

/** 04 Aukciono kūrimo ir redagavimo forma (ta pati abiem atvejams). */
export default function AuctionFormPage() {
  const { categoryId, auctionId } = useParams()
  const editing = Boolean(auctionId)
  const { user, isAdmin } = useAuth()
  const navigate = useNavigate()

  const [categories, setCategories] = useState([])
  const [selectedCategory, setSelectedCategory] = useState(categoryId ?? '')
  const [values, setValues] = useState(editing ? null : EMPTY)
  const [auction, setAuction] = useState(null)
  const [loadError, setLoadError] = useState(null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    // Kuriant – visos kategorijos pasirinkimui; redaguojant – tik esama (jos keisti negalima)
    const request = editing
      ? apiFetch(`/api/categories/${categoryId}`).then((c) => [c])
      : apiFetch('/api/categories?pageSize=50').then((page) => page.items)
    request
      .then((items) => {
        setCategories(items)
        setSelectedCategory((c) => c || String(items[0]?.id ?? ''))
      })
      .catch(setLoadError)
  }, [editing, categoryId])

  useEffect(() => {
    if (!editing) return
    apiFetch(`/api/categories/${categoryId}/auctions/${auctionId}`)
      .then((a) => {
        setAuction(a)
        setValues({
          ...a,
          engineCapacity: a.engineCapacity ?? '',
          startsAt: toLocalInput(a.startsAt),
          endsAt: toLocalInput(a.endsAt),
        })
      })
      .catch(setLoadError)
  }, [editing, categoryId, auctionId])

  if (loadError) return <ErrorMessage error={loadError} />
  if (!values) return <p className="muted">Kraunama...</p>

  if (editing && !(user.id === auction.sellerId || isAdmin)) {
    return (
      <section className="card card-narrow">
        <h1>Prieiga uždrausta</h1>
        <p className="muted">Redaguoti aukcioną gali tik jo pardavėjas arba administratorius.</p>
      </section>
    )
  }
  if (editing && auction.status === 'Ended') {
    return (
      <section className="card card-narrow">
        <h1>Redaguoti negalima</h1>
        <p className="muted">Aukcionas pasibaigė – jo rezultatas galutinis.</p>
        <Link to={`/aukcionai/${categoryId}/${auctionId}`} className="btn btn-primary">Grįžti į aukcioną</Link>
      </section>
    )
  }

  const electric = values.fuelType === 'Electric'
  const pricesLocked = editing && auction.bidCount > 0
  const set = (name) => (e) => setValues((v) => ({ ...v, [name]: e.target.value }))
  const num = (v) => (v === '' || v === null ? null : Number(String(v).replace(',', '.')))

  async function handleSubmit(e) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    const body = {
      title: values.title, description: values.description, make: values.make, model: values.model,
      year: num(values.year), mileageKm: num(values.mileageKm), fuelType: values.fuelType,
      transmission: values.transmission, engineCapacity: electric ? null : num(values.engineCapacity),
      powerKw: num(values.powerKw), color: values.color, vin: values.vin, city: values.city,
      startingPrice: num(values.startingPrice), minIncrement: num(values.minIncrement),
      startsAt: values.startsAt ? new Date(values.startsAt).toISOString() : null,
      endsAt: values.endsAt ? new Date(values.endsAt).toISOString() : null,
    }
    const target = editing ? categoryId : selectedCategory
    try {
      const saved = await apiFetch(
        editing ? `/api/categories/${categoryId}/auctions/${auctionId}` : `/api/categories/${target}/auctions`,
        { method: editing ? 'PUT' : 'POST', body },
      )
      navigate(`/aukcionai/${target}/${saved.id}`)
    } catch (err) {
      setError(err)
      setBusy(false)
      window.scrollTo(0, 0)
    }
  }

  const input = (name, type = 'text', extra = {}) => (
    <input id={name} name={name} type={type} value={values[name]} onChange={set(name)}
      aria-invalid={Boolean(error?.errors?.[name])} {...extra} />
  )

  return (
    <section className="form-page">
      <h1 className="page-title">{editing ? 'Redaguoti aukcioną' : 'Naujas aukcionas'}</h1>
      <ErrorMessage error={error} showFieldErrors={false} />

      <form className="card form" onSubmit={handleSubmit} noValidate>
        <fieldset className="form-section">
          <legend>Skelbimas</legend>
          <div className="form-grid">
            <Field id="category" label="Kategorija" hint={editing ? 'Redaguojant kategorijos keisti negalima' : null}>
              <select id="category" value={selectedCategory} disabled={editing}
                onChange={(e) => setSelectedCategory(e.target.value)}>
                {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </Field>
            <Field id="title" label="Pavadinimas" error={error} wide>{input('title', 'text', { maxLength: 200, required: true })}</Field>
            <Field id="description" label="Aprašymas" error={error} wide>
              <textarea id="description" rows="5" value={values.description} onChange={set('description')}
                placeholder="Būklė, komplektacija, istorija..." aria-invalid={Boolean(error?.errors?.description)} />
            </Field>
          </div>
        </fieldset>

        <fieldset className="form-section">
          <legend>Automobilis</legend>
          <div className="form-grid">
            <Field id="make" label="Markė" error={error}>{input('make')}</Field>
            <Field id="model" label="Modelis" error={error}>{input('model')}</Field>
            <Field id="year" label="Pagaminimo metai" error={error}>{input('year', 'number', { min: 1900, max: 2100 })}</Field>
            <Field id="mileageKm" label="Rida, km" error={error}>{input('mileageKm', 'number', { min: 0 })}</Field>
            <Field id="fuelType" label="Kuro tipas" error={error}>
              <select id="fuelType" value={values.fuelType} onChange={set('fuelType')}>
                {Object.entries(FUEL_TYPES).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
              </select>
            </Field>
            <fieldset className="field radio-group">
              <legend>Pavarų dėžė</legend>
              <div className="radios">
                {Object.entries(TRANSMISSIONS).map(([v, t]) => (
                  <label key={v} className="radio">
                    <input type="radio" name="transmission" value={v} checked={values.transmission === v}
                      onChange={set('transmission')} /> {t}
                  </label>
                ))}
              </div>
            </fieldset>
            <Field id="engineCapacity" label="Variklio tūris, l" error={error}
              hint={electric ? 'Elektromobiliui nenurodomas' : null}>
              {input('engineCapacity', 'number', { min: 0.5, max: 10, step: 0.1, disabled: electric, value: electric ? '' : values.engineCapacity })}
            </Field>
            <Field id="powerKw" label="Galia, kW" error={error}>{input('powerKw', 'number', { min: 1 })}</Field>
            <Field id="color" label="Spalva" error={error}>{input('color')}</Field>
            <Field id="vin" label="VIN" error={error} hint="17 simbolių, be I, O, Q">
              {input('vin', 'text', { maxLength: 17, autoCapitalize: 'characters' })}
            </Field>
            <Field id="city" label="Miestas" error={error}>{input('city')}</Field>
          </div>
        </fieldset>

        <fieldset className="form-section">
          <legend>Aukcionas</legend>
          {pricesLocked && <p className="hint">Aukcione jau yra statymų, todėl kainų keisti negalima.</p>}
          <div className="form-grid">
            <Field id="startingPrice" label="Pradinė kaina, €" error={error}>
              {input('startingPrice', 'number', { min: 1, step: 0.01, disabled: pricesLocked })}
            </Field>
            <Field id="minIncrement" label="Min. statymo žingsnis, €" error={error}>
              {input('minIncrement', 'number', { min: 1, step: 0.01, disabled: pricesLocked })}
            </Field>
            <Field id="startsAt" label="Pradžia" error={error}>{input('startsAt', 'datetime-local')}</Field>
            <Field id="endsAt" label="Pabaiga" error={error}>{input('endsAt', 'datetime-local')}</Field>
          </div>
        </fieldset>

        <div className="actions">
          <button type="submit" className="btn btn-primary" disabled={busy}>Išsaugoti</button>
          <button type="button" className="btn btn-secondary" onClick={() => navigate(-1)}>Atšaukti</button>
        </div>
      </form>
    </section>
  )
}
