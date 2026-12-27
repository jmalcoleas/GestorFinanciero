# 5. Backend Schema: qué datos se guardan

> **En una frase:** todo está en un archivo con 6 tablas, y casi todas cuelgan del usuario.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · [UI/UX](3-UI-UX.md) · [AppFlow](4-AppFlow.md) · **Backend Schema** · [Plan](6-Plan-Implementacion.md)

**Estados:** ✅ funciona · 🕓 planeado · 💡 propuesta o idea, sin aprobar

La app no tiene servidor. Su "backend" es el archivo `datos/gestor.db`, junto al programa. Una **tabla** es como una hoja de cálculo: cada fila es un dato y cada columna, un detalle de ese dato.

## Tablas actuales (versión 2) ✅

```mermaid
erDiagram
    users ||--o{ categories : tiene
    users ||--o{ transactions : apunta
    users ||--o{ budgets : fija
    users ||--o{ month_celebrations : recibe
    users ||--o{ income_prompt_skips : omite
    categories ||--o{ transactions : clasifica
    categories ||--o{ budgets : limita

    users {
        INTEGER id PK
        TEXT name
        TEXT email UK
        TEXT password_hash
        REAL initial_balance
        REAL initial_savings
        TEXT recovery_id UK
        TEXT recovery_hash
    }
    categories {
        INTEGER id PK
        TEXT name
        TEXT type
        INTEGER user_id FK
    }
    transactions {
        INTEGER id PK
        REAL amount
        REAL savings_amount
        TEXT date
        TEXT description
        INTEGER category_id FK
        INTEGER user_id FK
    }
    budgets {
        INTEGER id PK
        INTEGER user_id FK
        INTEGER category_id FK
        INTEGER year
        INTEGER month
        REAL amount
    }
    month_celebrations {
        INTEGER user_id PK
        INTEGER year PK
        INTEGER month PK
    }
    income_prompt_skips {
        INTEGER user_id PK
        INTEGER year PK
        INTEGER month PK
    }
```

| Tabla | Qué guarda | Reglas que impone la base de datos |
|---|---|---|
| `users` | Personas con cuenta, sus saldos de partida y su código de recuperación protegido | El correo no se repite, sin distinguir mayúsculas. `recovery_id` tampoco |
| `categories` | Nombres como "Alimentación" o "Salario" | Solo de tipo `income` o `expense` |
| `transactions` | Cada ingreso o gasto | La parte a ahorros está entre 0 y el importe |
| `budgets` | Límite por categoría y mes | Mayor que 0, y uno por categoría y mes |
| `month_celebrations` | Meses ya felicitados | Uno por usuario y mes |
| `income_prompt_skips` | Meses en los que se omitió el ingreso | Uno por usuario y mes |

**Detalles**
- `users`, `categories` y `transactions` tienen además `is_active`. Al eliminar un movimiento se pone a 0 en lugar de borrarlo.
- `users`, `categories`, `transactions` y `budgets` guardan también la fecha de creación y la de modificación.
- `recovery_id` son los 4 primeros caracteres del código de recuperación y dice de qué cuenta es. `recovery_hash` es el resto, protegido como la contraseña. Las dos están vacías si la cuenta aún no tiene código o acaba de gastarlo.
- Un movimiento es ingreso o gasto según el tipo de su categoría.
- Los totales no se guardan: se calculan a partir de los movimientos.
- Hay un índice por usuario y fecha para que la lista del mes cargue rápido.

## Cómo cambia la base de datos

El archivo lleva un número de versión. Al abrir la app:

1. Si el número es menor que el que espera la app, se guarda una copia en `datos/copias`.
2. Se aplican los cambios que faltan, en orden. Si uno falla, se deshace entero.
3. Si el número es mayor, la app avisa y no abre los datos.

| Versión | Qué cambió |
|---|---|
| 1 | Las 6 tablas, creadas por `schema.sql` |
| 2 | `users` gana `recovery_id` y `recovery_hash` |

Cada fase que cambie tablas usa **el siguiente número libre**. Por eso aquí no se asignan números a las fases futuras.

## Tablas planeadas 🕓

Los nombres y columnas pueden ajustarse al programar cada fase.

### Nuevo diseño

| Tabla | Qué guardará |
|---|---|
| `app_settings` | Ajustes de la app, como el tema: nombre del ajuste y valor |

Es un ajuste de la app y no de cada usuario, porque el login ya debe salir con el tema elegido antes de saber quién entra.

- `users` gana la columna `mascot`, con el nombre interno de la mascota elegida. Queda vacía si no se ha elegido ninguna. El recorrido de la fase 6 usará la misma.
- El nombre, el correo y la contraseña usan las columnas que ya existen.

### Presupuestos y semáforo

- `budgets` gana la marca `is_fixed`, para los gastos fijos. Los presupuestos que ya existan quedan sin marcar.
- Las categorías no cambian de tabla: que no se repitan se comprueba en el código, porque la base de datos no reconoce como iguales las tildes ni las mayúsculas con tilde. Las que ya estén repetidas se conservan.

### Fase 3: ahorros

| Tabla | Qué guardará |
|---|---|
| `savings_movements` | Usuario, fecha, tipo (`deposit`, `withdrawal`, `interest`, `investment`), importe, interés bruto y retención, ingreso de origen, descripción e `is_active` |
| `savings_rates` | Usuario, fecha de inicio, tipo anual, retención, límite de saldo y tipo por encima del límite |

- Cada `savings_amount` mayor que 0 se convierte en un `deposit` enlazado a su ingreso. Después, esa columna deja de usarse.
- Editar o eliminar un ingreso actualiza su aportación.
- Los totales deben ser idénticos antes y después.
- 💡 Si se permite pasar a ahorros lo que sobró de un mes anterior, hay que poder distinguir esa aportación: no debe restar del disponible del mes en que se hace. Se decide antes de crear la tabla.

### Fase 4: inversiones

| Tabla | Qué guardará |
|---|---|
| `investment_plans` | Usuario, importe, día del mes, fecha de inicio y si está activo |
| `investment_valuations` | Usuario, fecha y valor anotado a mano |
| `investment_skips` | Meses en los que el usuario ha saltado la inversión |

Cada aportación será una fila de tipo `investment` en `savings_movements`. Si el usuario elimina una aportación automática, no debe volver a crearse sola ese mes.

### Fase 5: inicio de mes

- `transactions` gana la marca `is_main`, para distinguir el ingreso principal de los demás.

### Fase 6: recorrido

| Tabla | Qué guardará |
|---|---|
| `savings_goal_settings` | Usuario y objetivo final |
| `savings_goal_reached` | Usuario, importe de la meta, fecha y si ya se celebró |

Las metas no se guardan una a una: se calculan con la fórmula del [plan](6-Plan-Implementacion.md#fase-6-mascota-y-recorrido).

## Mejoras propuestas 💡

- Rechazar en la base de datos los movimientos con importe 0 o negativo. Hoy lo impiden la pantalla y la comprobación al guardar.

Que la categoría sea del mismo usuario se comprueba al guardar, en `Repository`. Las tablas no lo impiden por sí solas.
