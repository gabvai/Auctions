// API reikšmių vertimas į lietuvišką tekstą ir formatavimas.

export const FUEL_TYPES = {
  Petrol: 'Benzinas',
  Diesel: 'Dyzelinas',
  Hybrid: 'Hibridas',
  PluginHybrid: 'Įkraunamas hibridas',
  Electric: 'Elektra',
  Lpg: 'Dujos (LPG)',
}

export const TRANSMISSIONS = { Automatic: 'Automatinė', Manual: 'Mechaninė' }

export const STATUSES = { Upcoming: 'Netrukus', Active: 'Vyksta', Ended: 'Pasibaigė' }

const money = new Intl.NumberFormat('lt-LT', { style: 'currency', currency: 'EUR', maximumFractionDigits: 2 })
const number = new Intl.NumberFormat('lt-LT')
const dateTime = new Intl.DateTimeFormat('lt-LT', { dateStyle: 'short', timeStyle: 'short' })

export const formatMoney = (value) => money.format(value)
export const formatNumber = (value) => number.format(value)
export const formatDate = (iso) => dateTime.format(new Date(iso))

/** UTC laikas → <input type="datetime-local"> reikšmė vietos laiku. */
export function toLocalInput(iso) {
  const d = new Date(iso)
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
