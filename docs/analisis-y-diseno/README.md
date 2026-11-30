# Análisis y diseño de SIGEA

Documentación de análisis y diseño del sistema, con requisitos, casos de uso y modelado UML.

| Contenido | Descripción |
|---|---|
| [SIGEA_Documentacion_UML.pdf](SIGEA_Documentacion_UML.pdf) | Documento completo (70 páginas): 24 requisitos funcionales, 32 no funcionales, 23 reglas de negocio, 30 casos de uso con 14 fichas detalladas, 26 diagramas UML, diccionario de datos, despliegue, seguridad, pruebas, evidencias y matriz de trazabilidad |
| [diagramas/](diagramas) | Los 26 diagramas en SVG, listos para abrir en el navegador o insertar en otros documentos |
| [capturas/](capturas) | Capturas de la aplicación usadas en el capítulo de evidencias (datos de demostración) |
| [fuente/](fuente) | Código Python que dibuja los diagramas y arma el PDF |

## Diagramas

| Tipo | Archivos |
|---|---|
| Casos de uso | [actores](diagramas/01-actores.svg) · [visitante](diagramas/02-casos-uso-visitante.svg) · [cuenta](diagramas/03-casos-uso-cuenta.svg) · [participante](diagramas/04-casos-uso-participante.svg) · [recepción](diagramas/05-casos-uso-recepcion.svg) · [organizador](diagramas/06-casos-uso-organizador.svg) · [administrador](diagramas/07-casos-uso-administrador.svg) |
| Estructura | [paquetes](diagramas/08-paquetes.svg) · [clases del dominio](diagramas/09-clases-dominio.svg) · [clases base y enumeraciones](diagramas/10-clases-base-y-enumeraciones.svg) · [bitácoras](diagramas/11-clases-bitacoras.svg) · [contrato ICryptoService](diagramas/12-contrato-icryptoservice.svg) · [componentes](diagramas/13-componentes.svg) |
| Secuencia | [inicio de sesión](diagramas/14-secuencia-inicio-sesion.svg) · [inscripción](diagramas/15-secuencia-inscripcion.svg) · [check-in](diagramas/16-secuencia-check-in.svg) · [emisión de certificados](diagramas/17-secuencia-emision-certificados.svg) · [control de errores](diagramas/18-secuencia-control-errores.svg) |
| Estados | [evento](diagramas/19-estados-evento.svg) · [inscripción](diagramas/20-estados-inscripcion.svg) · [certificado](diagramas/21-estados-certificado.svg) |
| Actividad | [ciclo del evento](diagramas/22-actividad-ciclo-evento.svg) · [cancelación](diagramas/23-actividad-cancelacion.svg) · [inicio de sesión](diagramas/24-actividad-inicio-sesion.svg) |
| Datos y despliegue | [entidad-relación](diagramas/25-entidad-relacion.svg) · [despliegue](diagramas/26-despliegue.svg) |

## Regenerar el PDF y los diagramas

Requisitos: Windows con la fuente Segoe UI, Python 3.12+ con Pillow, Google Chrome y `pdftotext` (incluido en Git para Windows).

```powershell
cd docs/analisis-y-diseno/fuente
python construir.py          # diagramas SVG y PDF
python construir.py --svg    # solo los diagramas SVG
```

`datos.json` contiene el autor, la versión, la fecha y la URL del repositorio que aparecen en la portada.

---

Autor: **Victor Montes** · [README del proyecto](../../README.md)
