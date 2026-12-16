/** Puslapiavimas pagal API PagedResponse (page, totalPages). */
export default function Pagination({ page, totalPages, onChange }) {
  if (totalPages <= 1) return null
  const pages = Array.from({ length: totalPages }, (_, i) => i + 1)
  return (
    <nav className="pagination" aria-label="Puslapiai">
      <button type="button" className="page-btn" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        ‹ <span className="hide-mobile">Ankstesnis</span>
      </button>
      {pages.map((p) => (
        <button key={p} type="button" className="page-btn" aria-current={p === page ? 'page' : undefined}
          onClick={() => onChange(p)}>
          {p}
        </button>
      ))}
      <button type="button" className="page-btn" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        <span className="hide-mobile">Kitas</span> ›
      </button>
    </nav>
  )
}
