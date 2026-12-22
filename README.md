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
# Publicar autocontenido (no requiere instalar .NET)
dotnet publish -c Release -r win-x64 --self-contained -o ..\..\dist
```

## Documentación

- [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md) — cómo funciona por dentro
- [docs/DECISIONES.md](docs/DECISIONES.md) — por qué se eligió cada cosa y qué se descartó
- [docs/PRUEBAS.md](docs/PRUEBAS.md) — lista de comprobación manual y resultados verificados
- [docs/mockup.md](docs/mockup.md) — referencia del diseño de interfaz

## Estado

Primera versión funcional. Qué se probó y qué no: [docs/PRUEBAS.md](docs/PRUEBAS.md).
