// Puente entre la página de un widget y Escritorio, y el tema.
// Uso: <script src="../comun/puente.js"></script> (en la cabecera, para que el tema se aplique antes de pintar).
//   Escritorio.pedir('baterias')              → le pide datos a la app
//   Escritorio.al('baterias', d => …)         → recibe cada mensaje con ese «tipo»
//   Escritorio.enviar({ accion: 'siguiente' }) → cualquier mensaje
//   Escritorio.opcion('formato', '24')        → una «opción» del widget (?formato=12 en la dirección)
//   Escritorio.al('apariencia', d => …)       → el tema o la opacidad cambiaron (ya aplicados en <html>)
//   Escritorio.diseno(['a', 'b'])             → los diseños de la página: pone <body data-diseno> (y lo cambia en vivo)
//   Escritorio.al('diseno', d => …)           → el diseño cambió (para las páginas que dibujan distinto según el diseño)
window.Escritorio = (() => {
  const puente = window.chrome && window.chrome.webview;
  const oyentes = {};
  const parametros = new URLSearchParams(location.search);
  const opcion = (nombre, porDefecto) => parametros.get(nombre) ?? porDefecto;

  const raiz = document.documentElement;

  // Tema y opacidad del fondo: llegan en la dirección y, en vivo, con {tipo:"apariencia"} (vista previa de la configuración).
  function aparecer(tema, opacidad) {
    raiz.dataset.tema = ['claro', 'auto'].includes(tema) ? tema : 'oscuro';
    const o = Number(opacidad);
    if (o > 0 && o < 1) { raiz.dataset.vidrio = ''; raiz.style.setProperty('--opacidad', String(o)); }
    else { delete raiz.dataset.vidrio; raiz.style.removeProperty('--opacidad'); }
  }
  aparecer(opcion('tema', 'oscuro'), opcion('opacidad', '1'));

  // Diseños: la página dice cuáles tiene (Escritorio.diseno([...])) y se pone en <body data-diseno>.
  let disenos = null;
  function ponerDiseno(pedido) {
    if (!disenos || !document.body) return;
    document.body.dataset.diseno = disenos.includes(pedido) ? pedido : disenos[0];
    oyentes.diseno?.forEach(f => f(document.body.dataset.diseno));
  }

  // Animaciones: al volver a verse se repite la entrada; {tipo:"salir"} la desvanece antes de esconderla.
  // Al volver llegan dos avisos (visibilitychange y {tipo:"entrar"}): se atiende uno, o la animación salta.
  let ultimaEntrada = 0;
  function entrar() {
    raiz.classList.remove('saliendo');
    const cuerpo = document.body;
    if (!cuerpo || performance.now() - ultimaEntrada < 300) return;
    ultimaEntrada = performance.now();
    cuerpo.style.animation = 'none';
    void cuerpo.offsetWidth;  // fuerza a recalcular para que la animación empiece de nuevo
    cuerpo.style.animation = '';
  }
  document.addEventListener('visibilitychange', () => { if (!document.hidden) entrar(); });
  oyentes.apariencia = [d => { aparecer(d.tema, d.opacidad); if (d.diseno) ponerDiseno(d.diseno); }];
  oyentes.salir = [() => raiz.classList.add('saliendo')];
  oyentes.entrar = [entrar];

  if (puente) {
    puente.addEventListener('message', e => {
      const d = e.data;
      if (d && typeof d === 'object' && d.tipo && oyentes[d.tipo]) oyentes[d.tipo].forEach(f => f(d));
    });
  }

  return {
    conectado: !!puente,
    enviar: mensaje => { if (puente) puente.postMessage(mensaje); },
    pedir: tema => { if (puente) puente.postMessage({ pedir: tema }); },
    al: (tipo, funcion) => { (oyentes[tipo] ||= []).push(funcion); },
    opcion,
    // Llamar desde el <body>: los diseños de la página (el primero es el de siempre). Devuelve el elegido.
    diseno: lista => { disenos = lista; ponerDiseno(opcion('diseno', lista[0])); return document.body.dataset.diseno; },
  };
})();
