# Vivo — fondos de video para Windows

Pon cualquier video (MP4, MKV, WebM, MOV, AVI, GIF) como fondo de escritorio.
Hecho para **no molestar**: consume casi nada, se pausa solo cuando no se ve y
se recupera solo de lo que suele romper este tipo de apps.

## Qué hace

| Función | Detalle |
|---|---|
| Video como fondo | Detrás de los iconos, en uno o en todos los monitores |
| Carpeta en rotación | Cambia de video cada 10 min / 1 h / al iniciar, en orden o al azar |
| Varios monitores | El mismo video en todos, o uno distinto por monitor |
| Ajuste | Llenar (recorta), Ajustar (barras negras), Centrar (tamaño original) |
| Pantalla de bloqueo | Usa un **fotograma** del video como imagen de bloqueo |
| Pausa inteligente | Pausa por monitor si una ventana lo tapa, con juegos, ahorro de batería o sesión bloqueada |
| Sin sonido | Silenciado por defecto |
| Segundo plano | Vive en la bandeja del sistema, inicia con Windows sin abrir ventana |

Pendiente (no incluido): **video animado en la pantalla de bloqueo** (ver
[docs/DECISIONES.md](docs/DECISIONES.md), sección "Pantalla de bloqueo").

## Instalación

1. Descarga **Vivo-Setup-1.0.0.exe** desde [Releases](https://github.com/jmolinap2/Vivo/releases/latest).
2. Ejecútalo. No pide permisos de administrador (se instala solo para tu usuario).
3. Marca *Iniciar Vivo con Windows* si quieres que arranque solo, sin ventana.

Requisitos: Windows 10 (2004) o Windows 11, 64 bits. No hace falta instalar .NET: viene incluido.
Desinstalar: *Configuración → Aplicaciones*. Los ajustes quedan en `%APPDATA%\Vivo` (bórralos si quieres limpiar todo).

## Uso

1. Abre Vivo y pulsa **Añadir video** (o arrastra archivos a la ventana).
2. Elige un video y pulsa **Poner como fondo**.
3. Cierra la ventana: Vivo sigue en la bandeja. Clic derecho en su icono →
   *Siguiente fondo*, *Pausar*, *Abrir*, *Salir*.

## Compilar

Requisitos: .NET SDK 10 (Windows x64). Reproduce con [LibVLC](https://www.videolan.org/vlc/libvlc.html) (LGPL 2.1), incluido como paquete NuGet.

```powershell
cd src\Vivo
dotnet build -c Release
dotnet run -c Release
```

### Generar el instalador

Requiere [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`).

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
# Resultado: dist\Vivo-Setup-1.0.0.exe
```

El script publica la app autocontenida y compila [installer/Vivo.iss](installer/Vivo.iss).
El `.exe` no se guarda en el repositorio (pesa ~100 MB): se adjunta a cada
*Release* de GitHub.

## Documentación

- [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md) — cómo funciona por dentro
- [docs/DECISIONES.md](docs/DECISIONES.md) — por qué se eligió cada cosa y qué se descartó
- [docs/PRUEBAS.md](docs/PRUEBAS.md) — lista de comprobación manual y resultados verificados
- [docs/mockup.md](docs/mockup.md) — referencia del diseño de interfaz

## Estado

Primera versión funcional. Qué se probó y qué no: [docs/PRUEBAS.md](docs/PRUEBAS.md).
