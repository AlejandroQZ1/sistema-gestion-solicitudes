export default function Pagination({ pagina, totalPaginas, onChange }) {
  return (
    <nav className="d-flex flex-wrap justify-content-end align-items-center gap-2" aria-label="Paginación">
      <button className="btn btn-sm btn-outline-secondary" type="button" disabled={pagina <= 1} onClick={() => onChange(pagina - 1)}>
        Anterior
      </button>
      <span>Página {pagina} de {totalPaginas}</span>
      <button className="btn btn-sm btn-outline-secondary" type="button" disabled={pagina >= totalPaginas} onClick={() => onChange(pagina + 1)}>
        Siguiente
      </button>
    </nav>
  )
}
