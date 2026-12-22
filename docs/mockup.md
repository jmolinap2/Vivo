# Referencia de interfaz

El diseño aprobado es el mockup interactivo (artefacto "Wallpaper de video para
Windows — mockup interactivo"). Estructura:

- **Izquierda — Tus fondos:** selector *Un video* / *Carpeta en rotación*,
  zona de arrastre o panel de carpeta, cuadrícula de miniaturas con insignia
  "En uso" / "En rotación" / "Monitor N".
- **Derecha — Vista previa y ajustes:** miniatura grande, uso real de CPU/RAM,
  selector de monitor (solo si hay más de uno), Ajuste (Llenar / Ajustar /
  Centrar), interruptores (Sin sonido, Pausar cuando no se ve, Usar en la
  pantalla de bloqueo, Iniciar con Windows) y el botón principal.

Diferencia con el mockup: la ventana real no reproduce video en la vista
previa (ahorra recursos y evita el problema de superposición de ventanas de
WPF con ventanas nativas); muestra una miniatura. El escritorio es la vista
previa real. Las cifras de CPU/RAM son las reales del proceso.

Paleta: fondo `#1C1C20`, superficies `#26262B`/`#2A2A31`, texto `#F2F2F5`,
texto secundario `#AEAEBA`, acento `#7CB0FF` (texto sobre acento `#0B1220`).
