import { Link } from 'react-router'

export default function NotFoundPage() {
  return (
    <section className="card card-narrow">
      <h1>Puslapis nerastas</h1>
      <p className="muted">Tokio puslapio nėra.</p>
      <Link to="/" className="btn btn-primary">Grįžti į aukcionus</Link>
    </section>
  )
}
