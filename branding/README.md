# Identidad visual: SIGEA + NEXO

Arte oficial de SIGEA y de su mascota **NEXO**, un colibrí robótico dentro de un universo académico tecnológico y galáctico.

| Carpeta | Contenido |
|---|---|
| `originales/` | Archivos fuente: `Banner.png` (banner), `LOGIN.png` (fondo de inicio de sesión) y `Logo.png` (hoja con todas las variantes del logo). |
| `variantes/` | Cada variante recortada de `Logo.png` a resolución completa y con transparencia. |

Las versiones optimizadas para la web están en [`src/SIGEA.Web/wwwroot/assets`](../src/SIGEA.Web/wwwroot/assets):

| Archivo | Uso en la aplicación |
|---|---|
| `branding/sigea-compact.png` | Logo en la barra de navegación, la barra lateral del panel y el pie de página |
| `branding/sigea-horizontal.png` | Logo con nombre completo en la pantalla de inicio de sesión |
| `branding/nexo-icon.png` | Imagen por defecto de los eventos sin galería y tarjeta de autoría |
| `branding/nexo-primary.png`, `nexo-bust.png`, `sigea-symbol.png`, `sigea-mono.png` | Variantes disponibles (README, presentaciones) |
| `branding/favicon-32.png`, `apple-touch-icon.png`, `icon-192.png`, `icon-512.png` y `../favicon.ico` | Iconos del sitio, derivados de `nexo-icon` |
| `backgrounds/login-background.jpg` (+ `-960`) | Fondo del inicio de sesión y de la portada |

Las imágenes conservan su proporción original. Para regenerarlas, recorte desde `originales/` sin estirar.
