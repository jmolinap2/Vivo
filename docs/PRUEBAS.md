# Pruebas

Estado de verificación al 2026-12-21, en Windows 11 build 26300 (≥ 24H2),
3 monitores (1280×720, 1707×960, 1707×960), videos H.264 4K de origen.

## Verificado en un equipo real

| Qué | Resultado |
|---|---|
| Video detrás de los iconos en los 3 monitores (jerarquía 24H2: hijas de `Progman`, debajo de `SHELLDLL_DefView`, encima del `WorkerW` del fondo) | OK. Antes de corregir el orden Z las ventanas quedaban *debajo* del fondo y no se veían |
| Ventana de configuración: biblioteca, miniaturas del shell, insignia "En uso" | OK |
| Reproducción real (la imagen cambia entre capturas) en monitores visibles; monitores tapados sin cambio de imagen | OK |
| Fotograma → pantalla de bloqueo (`LockScreen.SetImageFileAsync`, app sin empaquetar) | Windows **aceptó** la imagen (sin error). No se bloqueó la sesión para ver el resultado |
| Modo carpeta con "Al iniciar": cada arranque elige otro video | OK (ambos videos de la carpeta se alternaron) |
| Instancia única | OK (segundo arranque no abre otro proceso) |

## Ajuste hecho por medición

Con 3 monitores y video 4K, LibVLC usaba **2,1 GB** de RAM. `--avcodec-threads=1`
(con decodificación por GPU los hilos extra solo multiplican los búferes) lo
dejó en **~550 MB** (≈180 MB por monitor). Con video 1080p el consumo es mucho
menor. Es el principal factor de coste: videos de menor resolución y menos
monitores con video distinto bajan el consumo.

## No probado aún

- Reinicio de `explorer.exe` (reacción a `TaskbarCreated`).
- Cambio en caliente de monitores/resolución/DPI.
- Pausa por juegos a pantalla completa y por ahorro de batería (lógica
  implementada con `SHQueryUserNotificationState` y el indicador del sistema).
- Que la imagen de bloqueo se vea al bloquear (depende de que la pantalla de
  bloqueo esté en modo *Imagen*, no *Spotlight*).
- Inicio con Windows (clave Run) y el menú de la bandeja.
- Windows anteriores a 24H2 (rama de `WorkerW` hermano en `DesktopHost`).

## Lista de comprobación manual

1. Añadir un MP4 y un MKV; poner cada uno como fondo.
2. Con 2+ monitores: video distinto por monitor; "Todos" vuelve a unificar.
3. Maximizar una ventana en un monitor → ese fondo se pausa (CPU de Vivo ≈ 0).
4. Abrir un juego a pantalla completa → todo se pausa; al salir, reanuda.
5. Bloquear (Win+L) y desbloquear → reanuda; con "Usar en la pantalla de bloqueo" ver el fotograma.
6. `taskkill /f /im explorer.exe` (Explorer vuelve solo) → el fondo reaparece.
7. Carpeta en rotación: "Siguiente fondo" desde la interfaz y la bandeja.
8. Cerrar la ventana → sigue en la bandeja; "Salir" quita el video y vuelve el fondo de Windows.
