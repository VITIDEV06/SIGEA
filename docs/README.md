# Documentación técnica de SIGEA

| Sección | Documento | Contenido |
|---|---|---|
| Análisis y diseño | [SIGEA_Documentacion_UML.pdf](analisis-y-diseno/SIGEA_Documentacion_UML.pdf) | Documento completo de 70 páginas: requisitos, casos de uso, 26 diagramas UML, diccionario de datos, seguridad, pruebas y trazabilidad. Diagramas en SVG y código generador en [analisis-y-diseno](analisis-y-diseno) |
| Presentación | [SIGEA_Presentacion.pdf](presentacion/SIGEA_Presentacion.pdf) | Presentación del proyecto en 17 diapositivas, también en [PowerPoint](presentacion/SIGEA_Presentacion.pptx) |
| Arquitectura | [arquitectura.md](architecture/arquitectura.md) | Introducción y alcance, arquitectura en capas, diagrama de clases con relaciones, contrato `ICryptoService` y diagrama de componentes |
| | [modelo-dinamico.md](architecture/modelo-dinamico.md) | Diagramas de actividad, de estados (Evento e Inscripción) y de secuencia |
| Desarrollo | [instalacion-local.md](development/instalacion-local.md) | Requisitos de hardware y software, paquetes y pasos de instalación |
| | [requisitos-y-casos-de-uso.md](development/requisitos-y-casos-de-uso.md) | Requisitos funcionales y no funcionales, actores y casos de uso |
| | [calidad-y-pruebas.md](development/calidad-y-pruebas.md) | SOLID, DRY, control de errores y pruebas automatizadas |
| Referencia técnica | [base-de-datos.md](technical-reference/base-de-datos.md) | Diagrama E/R, diccionario de datos, script y respaldos |
| | [seguridad.md](technical-reference/seguridad.md) | OWASP Top 10, carga de archivos y bitácora inmutable |
| Despliegue | [despliegue.md](deployment/despliegue.md) | Docker Compose, variables, volúmenes, HTTPS, health checks y otras plataformas |

Recursos: [capturas](assets/screenshots) · [ejemplos generados por el sistema](examples) · [identidad visual](../branding)

Los diagramas de los documentos Markdown están escritos en [Mermaid](https://mermaid.js.org/) y GitHub los muestra directamente. Los del PDF de análisis y diseño son SVG generados con Python.

---

[README del proyecto](../README.md)
