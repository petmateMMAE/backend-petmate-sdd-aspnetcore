# ADR-011 — Proveedor de IA del asistente

> Estado: **Propuesto, sin decisión** (2026-11-29). Spec: [pm-169](../../specs/pm-169-ai-provider-feasibility/spec.md). Regla: Constitución §11.1.3.

## 1. Evidencia en fuentes oficiales (consultadas el 2026-11-29, mediante extracción automática; confirmar antes de decidir)

| Tema | Azure (modelos vendidos por Azure en Foundry) | Groq |
|---|---|---|
| Entrenamiento | No usa prompts ni respuestas sin permiso | El acuerdo (22-06-2026, §4.2) lo prohíbe sin permiso |
| Retención | Modelos sin estado; las funciones con estado guardan en el recurso del cliente | No retiene inferencia por defecto; registros de fallos o abuso hasta 30 días, desactivables |
| Revisión por personas | **Sí, posible** en muestras marcadas por monitoreo de abuso; la exención se retirará para modelos lanzados desde el 01-11-2026 | No se menciona en las páginas leídas (no equivale a una garantía) |
| Ubicación | En la geografía elegida, salvo despliegues Global o DataZone | Datos retenidos en Google Cloud, Estados Unidos |
| Cuota gratuita | Nivel 0 sin derecho a aumentos; columna de estudiantes «N/A» en las tablas batch; cuota real sin verificar | Tabla vista: `openai/gpt-oss-120b` 30 RPM, 1.000 RPD, 8.000 TPM, 200.000 TPD; **no se confirmó que sea del plan gratuito** (la página habla del plan Developer) |
| Otras condiciones | Consumo con cargo a créditos | El acuerdo indica que los servicios no son para uso de consumidores y exige 18 años; falta revisar si afecta a esta app y la política de uso aceptable |

Fuentes: <https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy>, <https://learn.microsoft.com/en-us/azure/foundry/openai/quotas-limits>, <https://console.groq.com/docs/your-data>, <https://console.groq.com/docs/legal/services-agreement>, <https://console.groq.com/docs/rate-limits>.

Gemini gratuito: descartado según fuentes de terceros que indican uso del contenido para mejorar productos.

## 2. Conflictos abiertos
1. **Resuelto (2026-11-30):** la enmienda 1.4.1 admite revisión humana solo para investigar abusos; Azure deja de estar descartado por esa causa.
2. La cláusula de Groq sobre uso de consumidores puede impedir usarlo en la app. Requiere lectura completa.

## 3. Cuenta de Azure consultada (2026-11-30, solo lectura, autorizada)

La sesión activa (`Azure subscription 1`) es de tipo `FreeTrial_2014-09-01`, **no Azure for Students**; no contiene el grupo `rg-petmate-prod` y tiene `Microsoft.CognitiveServices` sin registrar. Es la única suscripción de la sesión. No se consultó cuota ni modelos: no sería evidencia para pm-169#CA-01. Falta iniciar sesión con la suscripción de estudiantes del proyecto.

## 4. Decisión
Pendiente.
