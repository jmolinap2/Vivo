# Arquitectura

Aplicación de escritorio .NET 10 (WPF + WinForms), x64. Un solo proceso, un solo
ejecutable. Reproducción con **LibVLC** (decodificación por GPU, D3D11VA).

## Cómo se pone un video detrás de los iconos

El escritorio de Windows lo dibuja `explorer.exe` en la ventana `Progman`.
Detrás de los iconos (`SHELLDLL_DefView`) hay una ventana `WorkerW` que pinta el
fondo. Vivo se coloca ahí:

1. Se envía a `Progman` el mensaje no documentado `0x052C` (`wParam=0xD`,
   `lParam=1`). Explorer crea la ventana `WorkerW` que alberga el fondo.
2. Cada ventana de video de Vivo pasa a ser **hija de `Progman`** (`SetParent`),
   con estilo `WS_CHILD`, sin borde, sin foco (`WS_EX_NOACTIVATE`,
   `WS_EX_TOOLWINDOW`).
3. Se coloca en el orden Z **justo encima del `WorkerW` del fondo y por debajo
   de `SHELLDLL_DefView`**, así los iconos quedan por encima y el clic llega a
   Explorer, no a Vivo.

Windows 11 24H2 y posteriores (compilación ≥ 26002) cambió la jerarquía: el
`WorkerW` del fondo es hijo de `Progman`. Windows anteriores lo ponían como
hermano. `Desktop/DesktopHost.cs` resuelve ambos casos.

Las coordenadas de una ventana hija son relativas a `Progman`, que cubre todo
el escritorio virtual. Cada monitor se coloca en `Bounds − VirtualScreen.Location`.
La app declara DPI por monitor (PerMonitorV2) para trabajar siempre en píxeles
físicos.

## Módulos

```
src/Vivo
├─ Program.cs                  Punto de entrada, instancia única, arranque oculto
├─ App.xaml(.cs)               Estilos globales y ciclo de vida
├─ Core/
│  ├─ Settings.cs              Modelo + persistencia JSON (%APPDATA%\Vivo)
│  ├─ VideoCatalog.cs          Formatos admitidos, carpeta, miniaturas del shell
│  └─ Rotation.cs              Siguiente video (orden / aleatorio) y temporizador
├─ Desktop/
│  ├─ Native.cs                P/Invoke (Win32)
│  ├─ DesktopHost.cs           Localiza Progman/WorkerW y acopla ventanas
│  └─ WallpaperWindow.cs       Ventana por monitor + MediaPlayer de LibVLC
├─ Services/
│  ├─ WallpaperManager.cs      Orquesta ventanas, aplica ajustes, reacciona a eventos
│  ├─ PauseMonitor.cs          Decide qué monitores se pausan
│  ├─ LockScreenService.cs     Fotograma -> imagen de pantalla de bloqueo
│  ├─ StartupService.cs        Inicio con Windows (clave Run de HKCU)
│  └─ TrayService.cs           Icono y menú de la bandeja
└─ UI/
   ├─ MainWindow.xaml(.cs)     Biblioteca + panel de ajustes
   └─ MainViewModel.cs         Estado de la interfaz
```

## Flujo de datos

```
UI (MainViewModel) ──cambia──► Settings ──guarda──► settings.json
        │                          │
        └───────Apply()────────────▼
                          WallpaperManager
              ┌───────────────┼──────────────────┐
        WallpaperWindow   PauseMonitor      LockScreenService
        (1 por monitor)  (cada 1.5 s)      (fotograma al cambiar)
```

`WallpaperManager` es la única pieza que toca las ventanas de video. La UI y la
bandeja solo le piden acciones (`Apply`, `Next`, `TogglePause`).

## Consumo de recursos

- Decodificación por GPU (`--avcodec-hw=d3d11va`), sin audio por defecto.
- Un reproductor por monitor con video; si el monitor está tapado, **pausado**
  (decodificación detenida, ~0 % CPU).
- El sondeo de pausa es un temporizador de 1.5 s con 3 llamadas Win32 baratas.
- La ventana de configuración no reproduce video: muestra miniaturas. Cerrada,
  la interfaz WPF queda sin instanciar contenido pesado.

## Robustez (los problemas típicos de estas apps)

| Problema habitual | Qué hace Vivo |
|---|---|
| Explorer se reinicia y el fondo desaparece | Escucha `TaskbarCreated` y re-acopla las ventanas |
| Cambio de monitores / resolución / DPI | `SystemEvents.DisplaySettingsChanged` reconstruye las ventanas |
| Juegos y apps a pantalla completa con FPS bajos | Pausa por monitor (`SHQueryUserNotificationState` + ventana maximizada en primer plano) |
| Batería | Pausa con ahorro de batería activo |
| Sesión bloqueada o suspensión | Pausa al bloquear, reanuda al desbloquear / reanudar |
| La app se cierra mal | Las ventanas son hijas de Progman: al morir el proceso desaparecen y vuelve el fondo normal de Windows (no se toca el fondo configurado) |
| Dos instancias | Mutex nombrado; la segunda muestra la primera y sale |
| Videos movidos o borrados | Se omiten de la biblioteca y se conserva el fondo actual |
