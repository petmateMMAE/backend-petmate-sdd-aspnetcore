# Plan — pm-176-ai-privacy-observability

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T194. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
El adaptador registra solo estado, latencia y tokens; los tipos con contenido redefinen `ToString`; `Cache-Control: no-store`.

## 3. Persistencia, servicios y API
Sin caché.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
Adaptador, controlador, `docs/security/cache-policy.md`, pruebas.

## 6. Riesgos y decisiones
- El uso de tokens se observa en logs; no hay métrica agregada ni alerta.

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
