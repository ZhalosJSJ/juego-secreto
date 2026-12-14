# Cambios

## 0.10.0

- Tema y acento por escritorio: en Configuración → Escritorios, cada escritorio puede tener su propio tema (oscuro, claro o como Windows) y su color de acento. Sin ellos usa los generales. En Configuración → General hay además un color de acento general. Al cambiar de escritorio, los widgets que siguen en pantalla cambian de color en el momento.
- Escritorios de fábrica: General, Trabajo (acento azul) y Juegos (oscuro, acento rojo, con reloj, rendimiento, reproductor y baterías). Se pueden cambiar o quitar. En una configuración anterior, «Solo widgets» pasa a llamarse General si no se tocó, y se agrega Juegos.
- Horario por escritorio: franjas como «lun-vie, 09:00 a 18:00». Al empezar una franja, la app cambia sola a ese escritorio. Si usted cambia a otro a mano, se respeta hasta la próxima franja. Al terminar puede quedarse, volver al escritorio anterior, pasar a libre o ir a otro. Una franja con «hasta» menor que «desde» sigue después de la medianoche.
- General ya no apila los widgets a la derecha: cada uno queda donde lo dejó en el modo libre, y lo que mueva estando en General se guarda aparte. Una configuración que traía General apilado de fábrica se pone al día sola; si lo vuelve a apilar en Configuración → Escritorios, se respeta.
- «Pausar horario» en el menú de la bandeja. Al reanudar no cambia nada hasta la próxima franja.
- Carpeta de aplicaciones: muestra arriba el nombre que se le puso en la configuración. Antes siempre decía «Aplicaciones», y con dos carpetas no se distinguían. Mientras se escribe el nombre, cambia en vivo.
- Reproductor: ya no deja un error en el registro cuando la app que reproducía cierra su sesión justo mientras se lee.

## 0.9.0

- Efecto de vidrio en los widgets incluidos: «Acrílico» (vidrio esmerilado) o «Desenfoque», en Configuración → General. Se mantiene aunque el widget no esté activo, a diferencia de Mica.
- Opacidad del fondo y tamaño del contenido por widget, en Configuración → Widgets. La opacidad deja el texto nítido y también funciona sin efecto. El tamaño vale para todos los widgets, también el Gran Sabio.
- Reproductor: cinco diseños nuevos, para un total de diez. «Casete» tiene etiqueta de papel y carretes que giran; «cristal» pone la carátula difuminada detrás de una tarjeta de vidrio; «columna» tiene la carátula grande arriba, para widgets altos; «terminal» es una consola verde con líneas de barrido; «ondas» tiene un ecualizador detrás de todo.
- Widgets escondidos: la suspensión del navegador fallaba en la 0.8.2 y dejaba «disposed» en el registro. Ahora bajar la memoria y suspender son pasos independientes, y si algo falla queda el detalle exacto en el registro.
- En Configuración → Widgets → «Diseño» hay diseños para casi todos los widgets incluidos, y cambian en vivo:
  - **Reloj:** clásico, digital, analógico y en palabras («Son las cinco y cuarto»).
  - **Baterías:** lista, anillos y compacto.
  - **Rendimiento:** barras, anillos, gráfica de los últimos 60 segundos y compacto.
  - **Notas:** simple, nota adhesiva y cuaderno.
  - **Carpeta:** cuadrícula, lista y dock.
- Reproductor: en su tarjeta de la configuración se eligen los diseños por los que pasa su botón; los demás quedan ocultos.
- Animaciones: los widgets aparecen con un fundido al abrirse o volver a mostrarse, y se desvanecen al ocultarlos con triple clic o al cambiar de escritorio. Son solo de opacidad y cortas, para que no se noten tirones.
- Mientras se arrastra un widget con acrílico se usa el desenfoque simple, porque el acrílico va a tirones al moverse.
- Vista previa en vivo: el tema, el efecto, la opacidad y el tamaño se ven al instante en los widgets mientras se editan. Si se cierra la configuración sin guardar, vuelven a como estaban.

## 0.8.2

- Widgets escondidos (triple clic o «Ocultar widgets»): su navegador se suspende y baja su memoria, y se detienen las baterías, el rendimiento y la carpeta de aplicaciones mientras no se vean. Al volver a mostrarlos se reanudan con los datos de ese momento. El reproductor sigue si hay atajos de música.
- Carpeta de aplicaciones: ya no revisa las ventanas cada 2 segundos. Windows avisa cuando una ventana aparece, se hace visible, recibe su título, se esconde, se cierra o pasa al frente, y además hay una revisión de respaldo cada 10 segundos.
- Arranque escalonado: al iniciar, primero aparecen los widgets livianos (reloj, notas, rendimiento) y unos 4 segundos después el Gran Sabio, el reproductor, las baterías y la carpeta, para no competir con el inicio de Windows.

## 0.8.1

- Triple clic en una parte vacía del fondo del escritorio: los widgets se esconden y queda solo el fondo; otro triple clic los vuelve a mostrar, sin quitarle el foco a lo que esté usando. Los widgets siguen funcionando mientras están ocultos, y al cambiar de escritorio o reiniciar la app vuelven a verse.
- También desde la bandeja («Ocultar widgets») y con un atajo de teclado (acción `ocultar` en `atajos`).
- Se apaga en Configuración → General o con `"ocultarConTripleClic": false` en `config.json`.
- Aplicaciones: las elegidas perdían el ícono y no se abrían después de que el programa se actualizaba (Discord pasa a otra carpeta «app-x.y.z» y borra la anterior; las apps de la Tienda, como Claude o WhatsApp, cambian de carpeta con cada versión). Ahora la carpeta guarda la ruta de lo que está abierto, busca sola la versión nueva cuando la guardada ya no existe y abre las apps de la Tienda por su identificador (antes daba «Acceso denegado»).

## 0.8.0

- Widget nuevo «Aplicaciones» (carpeta, como las del celular): una cuadrícula de íconos con las aplicaciones que están abiertas ahora (Discord, Chrome, Brave, música, video…). Un clic trae la ventana al frente; con varias ventanas, el siguiente clic pasa a la otra, y un número en el ícono dice cuántas hay.
- Dos modos (botón ✎): «Todo lo abierto», que sigue lo que abre y cierra, o «Las que yo elija», con las aplicaciones que usted deje en la carpeta (botón «+» con lo que está abierto, «—» para quitar). Las elegidas que están cerradas se ven atenuadas y se abren con un clic.
- Puede haber varias carpetas (por ejemplo, «Trabajo» y «Juegos»): Bandeja → Widgets → Agregar widget incluido. Lo elegido se guarda en `estado.json`. El título se cambia con `"opciones": { "titulo": "Trabajo" }`.
- No muestra las aplicaciones de la Tienda que viven dentro de ApplicationFrameHost (Calculadora, Configuración…).

## 0.7.4

- Reproductor: lo que suena en un navegador (YouTube en Brave, por ejemplo) mostraba el logo del navegador en lugar de la carátula. Ahora la app busca la carátula del álbum en iTunes con el título y el artista (sin lo que agregan los videos, como «(Official Video)»), solo acepta la que coincide con la canción y la guarda mientras la pista siga igual. Si no la encuentra, se queda con la miniatura del navegador, salvo que sea un logo con esquinas transparentes: entonces no muestra imagen.
- Apps que no son navegadores (Spotify…) siguen usando su propia carátula, sin consultar nada.
- Se desactiva en Configuración → General → *Reproductor y navegadores* o con `"reproductor": { "caratulasEnLinea": false }` en `config.json`. Lo único que sale del equipo es el título y el artista.

## 0.7.3

- Mezclador: en dispositivos de salida sin medidor de nivel o sin volumen general (auriculares Bluetooth, salidas virtuales), `Activate` devuelve `E_NOINTERFACE`, que .NET entrega como `InvalidCastException: Specified cast is not valid`, y la lectura entera fallaba. Ahora esas dos cosas son opcionales: el panel muestra los programas y, si lo hay, el general.

## 0.7.2

- Al arrancar por primera vez ofrece crear un acceso directo en el escritorio de Windows; también desde la bandeja y desde Configuración → General. Al instalar o actualizar, el acceso pasa a apuntar a la copia instalada; al desinstalar se quita.
- Reproductor con navegadores: Configuración → General muestra los navegadores Chromium del equipo y activa en ellos (con el navegador cerrado) la opción «Hardware Media Key Handling», que Brave trae apagada y sin la cual lo que suena en el navegador no llega a los controles multimedia de Windows ni al reproductor.

## 0.7.1

- Mezclador: las filas de los programas conservaban una clave en la primera lectura y otra en las siguientes, y además se reordenaban al sonar o callarse; el deslizador se «soltaba» al arrastrarlo. Ahora la clave es estable, el orden es por nombre y nada se mueve mientras se arrastra.
- Mezclador: si no se puede leer, el panel muestra el motivo (y queda en `registro.log`); una sesión que muere a mitad de la lectura ya no arruina las demás.
- Primera versión publicada en GitHub Releases: desde aquí, las copias instaladas se actualizan solas.

## 0.7.0

- Sistema de estilos común para los widgets (`comun/estilo.css` y `comun/puente.js`) y tema claro, oscuro o automático.
- Reloj con fecha, segundos y formato de 12 o 24 horas (`opciones`).
- Widget de notas que guarda en un archivo (por defecto en la carpeta de datos; se puede apuntar a OneDrive).
- Fondos de pantalla por escritorio (`fondos`), con restauración al salir.
- Atajo `activar:<widget>` para traer un widget al frente (por ejemplo, el Gran Sabio para hablarle).
- La app busca versiones nuevas en GitHub Releases, avisa y las instala; «Buscar actualizaciones» en la bandeja.
- «Ver registro» en la bandeja.
- Infraestructura: solución `Escritorio.slnx`, `global.json`, `Directory.Build.props`, `.editorconfig`, verificación de formato en CI, artefacto con la versión en el nombre y publicación automática de versiones al cambiar la versión en `main`.

## 0.6.0

- Las configuraciones de versiones anteriores se completan solas con los widgets incluidos que falten.
- Menú «Widgets» en la bandeja y ventana «Configuración…» con pestañas.
- Atajos de teclado globales, escritorio automático (`activarCon`), atenuar al hablar y widget de rendimiento.

## 0.5.0

- Un `.exe` nuevo reemplaza la versión instalada y quita la anterior.

## 0.4.0

- Reproductor con cinco diseños y mezclador de volúmenes por programa.

## 0.3.0

- Escritorios: distribuciones con nombre de widgets y ventanas; `--escritorio`.

## 0.2.0

- Reescritura como app nativa en C#: widgets fijos, organizar ventanas, baterías Bluetooth, instalación sin instalador.
