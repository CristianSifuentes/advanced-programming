// Código compartido de la serie: colores, ayudas SVG, marca, folios y referencias de página.
const ROJO = "#CE4236", TINTA = "#151515", GRIS = "#6E6A62", PAPEL = "#ECE6DA";
const NS = "http://www.w3.org/2000/svg";

function el(tag, attrs, padre, texto) {
  const e = document.createElementNS(NS, tag);
  for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
  if (texto !== undefined) e.textContent = texto;
  if (padre) padre.appendChild(e);
  return e;
}
function curva(svg, x1, y1, x2, y2, color, grosor) {
  const my = (y1 + y2) / 2;
  el("path", { d: `M${x1},${y1} C${x1},${my} ${x2},${my} ${x2},${y2}`, fill: "none", stroke: color || TINTA, "stroke-width": grosor || 2 }, svg);
}

// --- marca cristian_ en cada pie
const MARCA = `<svg viewBox="0 0 58 50"><g fill="${TINTA}">
  ${[0,1,2,3,4,5].map(i => `<rect x="${10+i*8}" y="0" width="6" height="6"/>`).join("")}
  ${[0,1,2,3,4,5].map(i => `<rect x="${10+i*8}" y="44" width="6" height="6"/>`).join("")}
  ${[0,1,2,3].map(i => `<rect x="0" y="${8+i*9}" width="6" height="7"/>`).join("")}
  </g><rect x="20" y="20" width="9" height="9" fill="#3E9B57"/></svg>
  <div><div class="nombre">cristian<b>_</b></div><div class="lema">ARTE · CÓDIGO · IA</div></div>`;

// Fondos como vectores reales (no patrones CSS: algunos visores de PDF los escalan mal).
function svgPlano(ancho, alto) {
  const svg = document.createElementNS(NS, "svg");
  svg.setAttribute("width", ancho); svg.setAttribute("height", alto);
  svg.setAttribute("viewBox", `0 0 ${ancho} ${alto}`);
  return svg;
}
function pintarFondos() {
  document.querySelectorAll(".pagina").forEach(p => {
    const svg = svgPlano(1080, 1350);
    svg.setAttribute("style", "position:absolute; left:0; top:0; z-index:-1;");
    for (let y = 18; y < 1350; y += 36) for (let x = 18; x < 1080; x += 36)
      el("circle", { cx: x, cy: y, r: 1.6, fill: "#D3CCBE" }, svg);
    p.prepend(svg);
  });
  document.querySelectorAll(".renglones").forEach(r => {
    const alto = r.clientHeight, svg = svgPlano(r.clientWidth, alto);
    for (let y = 45; y < alto; y += 46) el("rect", { x: 0, y, width: r.clientWidth, height: 1.6, fill: "#D6CEBE" }, svg);
    r.appendChild(svg);
  });
  document.querySelectorAll(".libre").forEach(l => {
    const w = l.clientWidth, h = l.clientHeight, svg = svgPlano(w, h);
    for (let y = 14; y < h; y += 28) for (let x = 14; x < w; x += 28)
      el("circle", { cx: x, cy: y, r: 1.8, fill: "#B3AB9B" }, svg);
    l.appendChild(svg);
  });
}

// Pinta lo común: la marca en cada pie, los folios "NN / TT" y las referencias data-ref.
function pintarComun() {
  pintarFondos();
  document.querySelectorAll(".marca").forEach(m => m.innerHTML = MARCA);
  const paginas = [...document.querySelectorAll(".pagina")];
  const total = String(paginas.length).padStart(2, "0");
  paginas.forEach((pag, i) => {
    const f = pag.querySelector(".folio[data-k]");
    if (f) f.innerHTML = `${String(i + 1).padStart(2, "0")} / ${total}<span class="kanji${f.hasAttribute("data-rojo") ? " rojo" : ""}">${f.dataset.k}</span>`;
  });
  document.querySelectorAll(".verificadas").forEach(v => v.textContent = typeof VERIFICADAS === "number" ? VERIFICADAS : "?");
  document.querySelectorAll("[data-ref]").forEach(r => {
    const destino = document.getElementById(r.dataset.ref);
    r.textContent = destino ? String(paginas.indexOf(destino) + 1).padStart(2, "0") : "??";
  });
}
