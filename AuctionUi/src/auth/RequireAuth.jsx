import { Navigate, useLocation } from 'react-router'
import { useAuth } from './AuthContext'

/**
 * Apsaugotas maršrutas.
 * Neprisijungęs naudotojas nukreipiamas į prisijungimą; netinkama rolė – rodomas pranešimas (kaip API 403).
 */
export default function RequireAuth({ role, children }) {
  const { user } = useAuth()
  const location = useLocation()

  if (!user) {
    return <Navigate to="/prisijungti" replace state={{ from: location.pathname }} />
  }

  if (role && user.role !== role) {
    return (
      <section className="card card-narrow">
        <h1>Prieiga uždrausta</h1>
        <p className="muted">Šis puslapis skirtas tik administratoriui.</p>
      </section>
    )
  }

  return children
}
