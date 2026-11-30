# Seguridad (OWASP) y contratos criptográficos

## 9. Seguridad (OWASP) y contratos criptográficos

| OWASP Top 10 (2021) | Medida implementada en SIGEA | Dónde |
|---|---|---|
| **A01 Broken Access Control** | Políticas por módulo (`Modulo.X`) generadas desde la BD; `[Permiso]` en cada controlador; control **por objeto** (un participante solo ve y cancela SUS inscripciones y certificados); el principal se revalida cada 5 minutos (si se desactiva un usuario, pierde el acceso). | `Seguridad.cs`, `Program.cs`, `InscripcionService.CancelarAsync`, `CertificadoService.GenerarPdfAsync` |
| **A02 Cryptographic Failures** | PBKDF2-HMAC-SHA256 con 210 000 iteraciones y sal de 16 bytes; comparación en tiempo constante; RSA-2048 para firmas; llave privada fuera de `wwwroot`; HSTS. | `CryptoServices.cs` |
| **A03 Injection** | EF Core parametriza todo; `ConexionBD.RespaldarAsync` usa parámetros; `Sanitizador` elimina HTML, `<script>` y protocolos `javascript:`; Razor codifica la salida; CSP sin `unsafe-inline`. | `Sanitizador.cs`, `Middlewares.cs` |
| **A04 Insecure Design** | Máquina de estados del evento, reglas de negocio en el servidor (cupo, horario, asistencia antes de certificar), tokens QR aleatorios de 192 bits. | `EventoService`, `InscripcionService` |
| **A05 Security Misconfiguration** | Cabeceras CSP, X-Frame-Options DENY, nosniff, Referrer-Policy y Permissions-Policy; páginas de error sin detalles técnicos; cookies `HttpOnly` y `SameSite`. | `CabecerasSeguridadMiddleware` |
| **A06 Vulnerable Components** | Paquetes actualizados y sin advertencias de vulnerabilidad (se reemplazó ImageSharp por SkiaSharp por avisos NU1902/NU1903). | `*.csproj` |
| **A07 Identification & Auth Failures** | Bloqueo tras 5 intentos, *rate limiting* en el login, política de contraseñas fuerte, mensaje genérico, contraseña temporal con cambio obligatorio y expiración de sesión deslizante de 2 h. | `AuthService`, `Validador.ValidarPassword` |
| **A08 Software & Data Integrity** | Certificados firmados (no repudio) y verificación pública; bitácora con **hash encadenado** que detecta registros alterados o eliminados. | `CertificadoService`, `RegistradorAuditoria` |
| **A09 Logging & Monitoring** | Auditoría automática de INSERT/UPDATE/DELETE y de eventos de negocio (LOGIN, LOGIN_FALLIDO, CHECKIN, EMITIR, REVOCAR, EXPORTAR, RESPALDO); `ErrorLogs` con referencia. | `AuditoriaInterceptor`, `ErrorLogService` |
| **A10 SSRF** | El servidor no hace peticiones a URLs ingresadas por el usuario; los enlaces virtuales solo se muestran. | — |

**Carga de archivos (OWASP File Upload)**: lista blanca de extensiones, máximo 4 MB, verificación de **firma binaria** (*magic bytes*), re-codificación con SkiaSharp (elimina EXIF y cualquier carga oculta), nombre aleatorio y protección contra *path traversal*.

**Bitácora inmutable**: cada `AuditLog` guarda `HashAnterior` y `Hash = SHA-256(contenido + HashAnterior)`. El botón «Verificar integridad» recorre la cadena: si alguien modifica o borra un registro directamente en SQL, se informa el primer registro roto.

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
