import { Link, useParams } from 'react-router'

// Langai, kurių turinys bus realizuotas 4 dalyje. Kol kas – tik maršrutas ir pavadinimas.

/** 02 Aukciono detalės ir statymų sąrašas (statymo patvirtinimo modalas – šiame lange). */
export function AuctionDetailsPage() {
  const { categoryId, auctionId } = useParams()
  return (
    <section>
      <h1 className="page-title">Aukciono detalės</h1>
      <p className="muted">Kategorija {categoryId}, aukcionas {auctionId}.</p>
    </section>
  )
}

/** 04 Aukciono kūrimo ir redagavimo forma (ta pati forma abiem atvejams). */
export function AuctionFormPage() {
  const { auctionId } = useParams()
  return (
    <section>
      <h1 className="page-title">{auctionId ? 'Redaguoti aukcioną' : 'Naujas aukcionas'}</h1>
    </section>
  )
}

/** 06 Kategorijų valdymas (tik administratoriui). */
export function CategoriesAdminPage() {
  return (
    <section>
      <h1 className="page-title">Kategorijų valdymas</h1>
    </section>
  )
}

export function NotFoundPage() {
  return (
    <section className="card card-narrow">
      <h1>Puslapis nerastas</h1>
      <p className="muted">Tokio puslapio nėra.</p>
      <Link to="/" className="btn btn-primary">Grįžti į aukcionus</Link>
    </section>
  )
}
