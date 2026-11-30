# Plan — pm-169 ai-provider-feasibility

> Derivado de [spec.md](spec.md). Estudio sin cambios de código. Fecha: 2026-11-29.

## 1. Contexto
- Criterios: pm-169#CA-01 a CA-04 (T187). Dependencia: pm-062.
- Resultado: [ADR-011](../../docs/decisions/ADR-011-proveedor-ia.md).

## 2. Secuencia
| Paso | Criterio | Requiere |
|---|---|---|
| 1. Revisar términos y límites en fuentes oficiales | CA-01, CA-02 | Nada |
| 2. Consultar suscripción, cuota y modelos disponibles en Azure (solo lectura) | CA-01 | Autorización del usuario |
| 3. Crear un despliegue de prueba (Azure) o una clave (externo) | CA-03 | Autorización del usuario; la clave la crea el usuario y va solo en `.env` |
| 4. Prueba en español: al menos 10 preguntas sobre dos mascotas ficticias, registrando acierto, latencia y tokens | CA-03 | Paso 3 |
| 5. Decidir en el ADR | CA-04 | Aprobación del usuario |

## 3. Diseño, persistencia y API
Sin cambios en capas, colecciones, Redis ni rutas.

## 4. Costo y dependencias
Sin paquetes nuevos. Ningún recurso se crea sin autorización expresa (Constitución §8.6).

## 5. Riesgos
- Que ningún proveedor cumpla el §11.1.3 tal como está redactado (ver ADR-011).
- Cuota insuficiente para 10 preguntas diarias por usuario.

## 6. Verificación
`scripts/check-sdd.ps1` y evidencia fechada en [checklists/gates.md](checklists/gates.md).

## 7. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
