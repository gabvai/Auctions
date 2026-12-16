// API klientas: visos užklausos į REST API eina per apiFetch().
// Prideda JWT žetoną (Authorization: Bearer) ir klaidas (application/problem+json) paverčia ApiError.

const TOKEN_KEY = 'auctionToken'

export const tokenStorage = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (token) => localStorage.setItem(TOKEN_KEY, token),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

/** API klaida su HTTP kodu ir problem+json informacija. */
export class ApiError extends Error {
  constructor(status, problem) {
    super(problem?.detail || problem?.title || `HTTP ${status}`)
    this.status = status
    this.title = problem?.title
    this.detail = problem?.detail
    // Validacijos klaidos pagal laukus: { userName: ["..."], password: ["..."] }
    this.errors = problem?.errors ?? {}
  }
}

// Iškviečiama, kai API grąžina 401 su žetonu (pasibaigęs ar nebegaliojantis) – nustato AuthContext
let onUnauthorized = () => {}
export function setUnauthorizedHandler(handler) {
  onUnauthorized = handler
}

export async function apiFetch(path, { method = 'GET', body } = {}) {
  const headers = { Accept: 'application/json, application/problem+json' }
  const token = tokenStorage.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  let response
  try {
    response = await fetch(path, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined })
  } catch {
    throw new ApiError(0, { title: 'Nepavyko susisiekti su serveriu', detail: 'Patikrinkite, ar API paleistas.' })
  }

  if (response.status === 204) return null

  const isJson = (response.headers.get('Content-Type') ?? '').includes('json')
  const data = isJson ? await response.json() : null

  if (!response.ok) {
    if (response.status === 401 && token) onUnauthorized()
    throw new ApiError(response.status, data)
  }
  return data
}
