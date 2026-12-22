# Decisiones de diseño

## Tecnología: .NET 10 + WPF, LibVLC para reproducir

| Opción | Veredicto |
|---|---|
| Electron / WebView2 | Descartada: cientos de MB de RAM por proceso |
| `MediaElement` de WPF | Descartada: solo formatos con códec de Windows (sin MKV/WebM), reproduce por software en superficies WPF |
| Media Foundation directo | Descartada: mucho código propio para el mismo resultado |
| **LibVLC (LibVLCSharp)** | **Elegida**: todos los formatos, D3D11VA, dibuja en un `HWND` (necesario para ponerlo bajo los iconos), bucle y escalado integrados |

Costo aceptado: el paquete de LibVLC pesa ~100 MB descomprimido.

## Interfaz: mínima a propósito

Solo lo que alguien espera encontrar. Valores por defecto sensatos para todo
lo demás. No hay ajustes de FPS, calidad, volumen ni prioridad de proceso. Las
opciones son: video/carpeta, monitor, ajuste, sin sonido, pausa inteligente,
pantalla de bloqueo, inicio con Windows.

## Carpeta en rotación

Se vigila la carpeta (los videos nuevos aparecen solos). Cambio cada 10 min,
1 h o al iniciar; en orden o aleatorio. "Siguiente fondo" disponible desde la
interfaz y la bandeja.

**Entrada "Siguiente fondo de escritorio" del clic derecho:** ese elemento es de
Windows y solo existe con su propia presentación de imágenes. Para Vivo se
ofrece en la bandeja. Añadirlo al menú contextual de Windows 11 (el nuevo, no
"Mostrar más opciones") exige un paquete MSIX con extensión de shell; queda
fuera de alcance. Con el registro (`DesktopBackground\Shell`) aparecería solo
en el menú clásico; no se implementa para no ensuciar el registro.

## Varios monitores

Una ventana por monitor. Por defecto el mismo video en todos; opcionalmente uno
distinto por monitor. En modo carpeta todos comparten el mismo elemento actual.
Cada monitor con video decodifica su propia reproducción: el consumo crece con
el número de pantallas. Un monitor tapado por una ventana maximizada se pausa
de forma independiente.

## Pantalla de bloqueo

**Implementado (verificado como viable):** imagen fija. Vivo toma un fotograma
del video en reproducción (`MediaPlayer.TakeSnapshot`), lo guarda en
`%LOCALAPPDATA%\Vivo\lockscreen.png` y lo aplica con
`Windows.System.UserProfile.LockScreen.SetImageFileAsync`. Requisitos: la
pantalla de bloqueo debe estar en modo *Imagen* (no *Windows Spotlight* ni
*Presentación*). Es por usuario y común a todos los monitores.

**Pendiente (no implementado): video o animación en la pantalla de bloqueo.**
Windows no lo admite. Lo que existe son hacks de la comunidad que corren dentro
del proceso de inicio de sesión:

- Un mod de Windhawk que se inyecta en `LogonUI.exe` y pinta fotogramas.
- Un *credential provider* sin firmar que dibuja video detrás del inicio de sesión.
- Una presentación de imágenes con fotogramas del clip (no es video real).

Riesgos: un fallo en `LogonUI` puede dejar la pantalla de inicio de sesión
inutilizable; las actualizaciones de Windows lo rompen; no hay API soportada.
No se han evaluado ni probado. Si se retoma, hacerlo como extra opcional,
aislado de la app, con aviso y probado primero en una máquina virtual.

## Cosas que no se hacen

- No se modifica el fondo configurado de Windows (el fondo de Vivo es una capa
  encima; si Vivo se cierra, Windows muestra su fondo de siempre).
- No se tocan archivos del sistema ni se requiere administrador.
- No se reproduce audio salvo que el usuario lo active.
- No hay telemetría ni conexión de red.
