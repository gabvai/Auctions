import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import ErrorMessage from '../components/ErrorMessage'

function LoginForm({ onDone, className }) {
  const { login } = useAuth()
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await login(form.get('userName'), form.get('password'))
      onDone()
    } catch (err) {
      setError(err)
      setBusy(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} className={`card form ${className}`} id="login-form">
      <h2>Prisijungimas</h2>
      <div className="field">
        <label htmlFor="login-user">Naudotojo vardas</label>
        <input id="login-user" name="userName" type="text" autoComplete="username" required />
      </div>
      <div className="field">
        <label htmlFor="login-password">Slaptažodis</label>
        <input id="login-password" name="password" type="password" autoComplete="current-password" required />
      </div>
      <ErrorMessage error={error} />
      <button type="submit" className="btn btn-primary btn-block" disabled={busy}>Prisijungti</button>
    </form>
  )
}

function RegisterForm({ onDone, className }) {
  const { register } = useAuth()
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(e) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await register(form.get('userName'), form.get('email'), form.get('password'))
      onDone()
    } catch (err) {
      setError(err)
      setBusy(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} className={`card form ${className}`} id="register-form">
      <h2>Registracija</h2>
      <div className="field">
        <label htmlFor="reg-user">Naudotojo vardas</label>
        <input id="reg-user" name="userName" type="text" autoComplete="username" required aria-describedby="reg-user-hint" />
        <small className="hint" id="reg-user-hint">3–50 simbolių: raidės, skaičiai, . _ -</small>
      </div>
      <div className="field">
        <label htmlFor="reg-email">El. paštas</label>
        <input id="reg-email" name="email" type="email" autoComplete="email" required />
      </div>
      <div className="field">
        <label htmlFor="reg-password">Slaptažodis</label>
        <input id="reg-password" name="password" type="password" autoComplete="new-password" required aria-describedby="reg-password-hint" />
        <small className="hint" id="reg-password-hint">Bent 8 simboliai, raidė ir skaičius</small>
      </div>
      <ErrorMessage error={error} />
      <button type="submit" className="btn btn-primary btn-block" disabled={busy}>Registruotis</button>
      <p className="hint">Nauji naudotojai gauna rolę „Narys“.</p>
    </form>
  )
}

/** 03 Prisijungimas ir registracija. */
export default function AuthPage() {
  const { isAuthenticated } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const returnTo = location.state?.from ?? '/'
  const [tab, setTab] = useState('login') // mobile: rodomas vienas skirtukas

  if (isAuthenticated) return <Navigate to={returnTo} replace />

  const done = () => navigate(returnTo, { replace: true })
  const tabs = [['login', 'Prisijungti', 'login-form'], ['register', 'Registruotis', 'register-form']]
  return (
    <section>
      {/* Skirtukai matomi tik mobile; desktop'e abi formos rodomos greta */}
      <div className="auth-tabs" role="tablist" aria-label="Prisijungimas arba registracija">
        {tabs.map(([key, label, controls]) => (
          <button key={key} type="button" role="tab" className="auth-tab" aria-selected={tab === key}
            aria-controls={controls} onClick={() => setTab(key)}>
            {label}
          </button>
        ))}
      </div>
      <div className="auth-grid">
        <LoginForm onDone={done} className={tab === 'login' ? '' : 'is-hidden-mobile'} />
        <RegisterForm onDone={done} className={tab === 'register' ? '' : 'is-hidden-mobile'} />
      </div>
    </section>
  )
}
