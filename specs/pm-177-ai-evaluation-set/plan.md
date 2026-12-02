# Plan — pm-177-ai-evaluation-set

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T195. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
Conjunto en JSON con dos mascotas ficticias y 12 casos; prueba que valida su forma y categorías.

## 3. Persistencia, servicios y API
Sin persistencia.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
`tests/PetMate.UnitTests/Assistant/evaluation-set.json`.

## 6. Riesgos y decisiones
- Falta el ejecutor contra el proveedor real y el umbral (`threshold` nulo).

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
