import { startTransition, useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { CarIcon, CloseIcon, LogoutIcon, MenuIcon } from './Icons'

const ROLE_NAMES = { Member: 'Narys', Admin: 'Administratorius' }

/** Bendras visų puslapių maketas: Header, Content, Footer (pagal wireframe'us). */
export default function Layout() {
  const { user, isAuthenticated, isAdmin, logout } = useAuth()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)
  const toggleRef = useRef(null)

  // Esc uždaro atidarytą meniu ir grąžina fokusą į hamburger mygtuką
  useEffect(() => {
    if (!menuOpen) return
    const onKey = (e) => {
      if (e.key === 'Escape') {
        setMenuOpen(false)
        toggleRef.current?.focus()
      }
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [menuOpen])

  function handleLogout() {
    // Perėjimas į pradžią ir atsijungimas – vienu atnaujinimu. Kitaip apsaugotas puslapis
    // spėtų nukreipti į prisijungimą, o kitas naudotojas po prisijungimo grįžtų į svetimą puslapį.
    startTransition(() => {
      navigate('/', { replace: true })
      logout()
    })
  }

  return (
    <>
      <header className="site-header">
        <div className="container header-inner">
          <Link to="/" className="logo">
            <span className="logo-mark"><CarIcon /></span>
            AutoAukcionai
          </Link>

          {/* Mobile: hamburger mygtukas meniu atidaryti / uždaryti */}
          <button type="button" className="menu-toggle" ref={toggleRef} aria-expanded={menuOpen} aria-controls="main-menu"
            aria-label={menuOpen ? 'Uždaryti meniu' : 'Atidaryti meniu'} onClick={() => setMenuOpen(!menuOpen)}>
            {menuOpen ? <CloseIcon /> : <MenuIcon />}
          </button>

          {/* Paspaudus meniu punktą (mobile) meniu užsidaro */}
          <div id="main-menu" className={`header-menu${menuOpen ? ' open' : ''}`} onClick={() => setMenuOpen(false)}>
            <nav className="main-nav" aria-label="Pagrindinė navigacija">
              <ul>
                <li><NavLink to="/" end>Aukcionai</NavLink></li>
                {isAuthenticated && <li><NavLink to="/aukcionai/naujas">Naujas aukcionas</NavLink></li>}
                {isAdmin && <li><NavLink to="/admin/kategorijos">Kategorijos</NavLink></li>}
              </ul>
            </nav>
            <div className="header-user">
              {isAuthenticated ? (
                <>
                  <span>{user.userName} ({ROLE_NAMES[user.role] ?? user.role})</span>
                  <button type="button" className="header-button" onClick={handleLogout}>
                    <LogoutIcon /> Atsijungti
                  </button>
                </>
              ) : (
                <Link to="/prisijungti" className="header-button">Prisijungti</Link>
              )}
            </div>
          </div>
        </div>
        {menuOpen && <div className="menu-overlay" onClick={() => setMenuOpen(false)} />}
      </header>

      <main className="site-main">
        <div className="container">
          <Outlet />
        </div>
      </main>

      <footer className="site-footer">
        <div className="container footer-inner">
          <div className="footer-copy">
            <p><strong>© 2026 AutoAukcionai</strong></p>
            <p>KTU laboratorinis darbas</p>
          </div>
          <ul className="footer-links">
            <li><a href="/swagger">API dokumentacija</a></li>
            <li><a href="https://github.com/gabvai/Auctions">GitHub</a></li>
          </ul>
        </div>
      </footer>
    </>
  )
}
