import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { apiFetch, setUnauthorizedHandler, tokenStorage } from '../api/client'
import { ROLES } from './roles'

/** Iš JWT žetono perskaito naudotoją: sub (ID), name, role, exp. Parašą tikrina tik serveris. */
function readToken(token) {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
    const json = decodeURIComponent(
      [...atob(payload)].map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0')).join(''),
    )
    const claims = JSON.parse(json)
    if (claims.exp * 1000 <= Date.now()) return null // žetonas pasibaigęs
    return { id: Number(claims.sub), userName: claims.name, role: claims.role, expiresAt: claims.exp * 1000 }
  } catch {
    return null
  }
}

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    const token = tokenStorage.get()
    const parsed = token ? readToken(token) : null
    if (token && !parsed) tokenStorage.clear()
    return parsed
  })

  const logout = useCallback(() => {
    tokenStorage.clear()
    setUser(null)
  }, [])

  const login = useCallback(async (userName, password) => {
    const result = await apiFetch('/api/auth/login', { method: 'POST', body: { userName, password } })
    tokenStorage.set(result.accessToken)
    setUser(readToken(result.accessToken))
  }, [])

  const register = useCallback(
    async (userName, email, password) => {
      await apiFetch('/api/auth/register', { method: 'POST', body: { userName, email, password } })
      await login(userName, password) // po registracijos iškart prisijungiama
    },
    [login],
  )

  // API grąžino 401 su žetonu – žetonas nebegalioja, naudotojas atjungiamas
  useEffect(() => setUnauthorizedHandler(logout), [logout])

  // Žetonui pasibaigus naudotojas atjungiamas automatiškai
  useEffect(() => {
    if (!user) return
    const timer = setTimeout(logout, user.expiresAt - Date.now())
    return () => clearTimeout(timer)
  }, [user, logout])

  // Paleidus programą patikrinama, ar žetone nurodytas naudotojas dar egzistuoja (401 → atjungiama)
  useEffect(() => {
    if (tokenStorage.get()) apiFetch('/api/auth/me').catch(() => {})
  }, [])

  const value = useMemo(
    () => ({
      user,
      isAuthenticated: user !== null,
      isAdmin: user?.role === ROLES.admin,
      login,
      register,
      logout,
    }),
    [user, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react/only-export-components
export function useAuth() {
  return useContext(AuthContext)
}
