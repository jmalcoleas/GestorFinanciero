# 4. AppFlow: qué pasa paso a paso

> **En una frase:** entras, la app te pide el ingreso del mes si falta, y a partir de ahí apuntas gastos y vigilas el semáforo.

Última actualización: 2026-12-26 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · [UI/UX](3-UI-UX.md) · **AppFlow** · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

**Estados:** ✅ funciona · 🕓 planeado · 💡 propuesta o idea, sin aprobar

GitHub muestra los diagramas dibujados. En un editor de texto se ven como código, pero debajo de cada uno están los mismos pasos escritos.

## 1. Abrir la app y entrar ✅

```mermaid
flowchart TD
    A[Abrir la app] --> B[Preparar los datos]
    B -->|Falla| X[Aviso y se cierra]
    B -->|Archivo dañado| R[Ofrece recuperar una copia]
    R -->|Sí| B
    R -->|No| X
    B -->|Bien| C{¿Tienes cuenta?}
    C -->|Sí| D[Correo y contraseña]
    C -->|No| E[Crear cuenta con saldos de partida]
    D -->|Incorrectos| D
    D -->|5 fallos seguidos| W[Espera de 30 segundos o más]
    W --> D
    D -->|Correctos| F[Ventana principal]
    E --> F
    F -->|Cerrar sesión| C
    F -->|Cerrar la ventana| Z[Fin]
```

1. La app abre `gestor.db`, o lo crea si no existe. Si los datos son de una versión anterior, hace una copia y los actualiza.
2. **Con cuenta:** correo y contraseña. Si algo falla, el aviso sale en rojo en la misma pantalla y no dice cuál de los dos es incorrecto. Tras 5 fallos seguidos hay que esperar 30 segundos, y cada fallo más dobla la espera, hasta 15 minutos. Una cuenta atrás muestra lo que falta.
3. **Sin cuenta:** nombre, correo, contraseña de 8 caracteres o más, dinero en la cuenta y dinero ahorrado. Se crean 9 categorías iniciales y se entra directamente.
4. Al cerrar sesión se vuelve al login.

## 2. Lo primero al entrar ✅

```mermaid
flowchart TD
    A[Entrar] --> B[Mostrar el mes actual]
    B --> K{¿Tienes código de recuperación?}
    K -->|Sí| C
    K -->|No| L[Mostrar un código nuevo]
    L -->|Ya lo he guardado| M[Guardarlo protegido]
    L -->|Más tarde| C
    M --> C{¿Hay algún ingreso este mes?}
    C -->|Sí| F
    C -->|No, y ya se omitió| F
    C -->|No| D[Pedir el ingreso principal]
    D -->|Guardar| E[Guardar ingreso y parte a ahorros]
    D -->|Omitir o cerrar| G[No volver a preguntar este mes]
    E --> F{¿Algún mes cumplido sin felicitar?}
    G --> F
    F -->|Sí| H[Felicitación]
    F -->|No| I[Usar la app]
    H --> I
```

1. Se muestra el mes actual.
2. Si la cuenta no tiene código de recuperación, porque es nueva o de una versión anterior, la app muestra uno para que lo guardes fuera del ordenador. Solo vale si pulsas **Ya lo he guardado**. Con **Más tarde**, la próxima vez que entres saldrá otro distinto.
3. Si no hay ningún ingreso este mes y no lo has omitido antes, la app lo pide. Cerrar ese cuadro cuenta como omitirlo.
4. Se revisan los 3 meses anteriores. Si alguno tenía presupuestos y no te pasaste en ninguno, te felicita una sola vez.

## 3. Apuntar un gasto o un ingreso ✅

```mermaid
flowchart TD
    A[Nuevo gasto o Nuevo ingreso] --> B[Rellenar el cuadro]
    B --> C{¿Datos correctos?}
    C -->|No| D[Aviso de qué corregir]
    D --> B
    C -->|Sí| E[Crear la categoría si es nueva]
    E --> F[Guardar]
    F --> G{¿Es del mes que estás viendo?}
    G -->|Sí| H[Actualizar cifras y semáforo]
    G -->|No| I[Saltar a ese mes]
    I --> H
```

1. Pulsas **Nuevo gasto** o **Nuevo ingreso**. En la pestaña Presupuestos, **Apuntar gasto** ya trae la categoría elegida.
2. La app comprueba que haya categoría, que el importe sea mayor que 0 y que lo destinado a ahorros no supere el ingreso.
3. Si la categoría no existe, se crea.
4. Se guarda y se actualiza todo. Si la fecha es de otro mes, la app salta a ese mes.

**Editar:** elige una fila y pulsa Editar, o haz doble clic.
**Eliminar:** pide confirmación. El movimiento deja de contar, pero queda guardado como inactivo.

## 4. Presupuestos ✅

1. **Nuevo presupuesto:** eliges o escribes un destino y una cantidad para el mes que estás viendo. Si esa categoría ya tenía presupuesto ese mes, se actualiza.
2. **Copiar del mes anterior:** copia los que falten y respeta los que ya tengas.
3. Cada gasto de esa categoría lo va consumiendo, y el semáforo cambia.
4. **Eliminar:** borra el límite, no los gastos.

## Cambiar a modo oscuro 🕓 Nuevo diseño

1. En **Ajustes**, pulsas el interruptor **Modo oscuro**.
2. La app cambia al momento, sin reiniciar y sin perder lo que estabas viendo.
3. La próxima vez se abre con el tema que dejaste, también en el login.

La app empieza en modo claro.

## Cambiar tus datos en Ajustes 🕓 Nuevo diseño

1. En la barra lateral, abres **Ajustes**.
2. **Foto:** eliges una imagen y la app guarda una copia pequeña. Se puede quitar, y entonces vuelve a salir tu inicial.
3. **Nombre:** se cambia directamente.
4. **Correo o contraseña:** la app pide antes la contraseña actual. Si no es correcta, no cambia nada. El correo nuevo no puede ser el de otra cuenta.
5. **Saldos de partida:** se corrigen igual que ahora.
6. **Cerrar sesión:** vuelve al login.

## Hacer y recuperar una copia de seguridad ✅

Se abre con **Copias de seguridad**, en la barra lateral.

1. **Hacer una copia:** eliges dónde guardarla. La app comprueba que ha quedado bien. Conviene que sea fuera del ordenador, por ejemplo en un USB.
2. **Recuperar una copia:** eliges el archivo. La app comprueba que es válido y avisa de que sustituirá los datos actuales de todas las cuentas.
3. Si aceptas, guarda antes una copia de los datos actuales, recupera la elegida y vuelve al login. Hay que entrar con el correo y la contraseña que había en esa copia.
4. Si algo falla, se conservan los datos que había.

## 5. Intereses de los ahorros 🕓 Fase 3

```mermaid
flowchart TD
    A[Abrir la app] --> B{¿Ha terminado algún mes sin abono calculado?}
    B -->|No| F[Seguir]
    B -->|Sí| C[Sumar el interés de cada día]
    C --> D[Redondear y restar la retención]
    D --> E[Apuntar el abono con fecha del día 1]
    E --> B
```

1. El interés de cada día es: saldo del día × tipo anual ÷ 365.
2. Al terminar el mes se suman los días, se redondea y se resta la retención.
3. El abono se apunta con fecha del día 1 del mes siguiente. Si pasas varios meses sin abrir la app, calcula todos los que falten, sin repetir ninguno.
4. Si el banco paga una cantidad algo distinta, se puede corregir.

Ejemplo: 1.000 € durante 30 días al 3 % dan 2,47 € de interés. Con una retención del 19 % (0,47 €) quedan 2,00 €.

## 6. Retirar ahorros en una emergencia 🕓 Fase 3

1. En Cuenta de ahorro, pulsas retirar y escribes la cantidad.
2. No se puede retirar más de lo ahorrado.
3. El dinero pasa a la cuenta y al disponible del mes.
4. No cuenta como ingreso en el gráfico, porque no es dinero nuevo.

## 7. Inversión mensual 🕓 Fase 4

```mermaid
flowchart TD
    A[Abrir la app] --> B{¿Ha llegado el día de invertir y no está apuntada?}
    B -->|No| Z[Seguir]
    B -->|Sí| C{¿Has saltado este mes?}
    C -->|Sí| Z
    C -->|No| D{¿Hay ahorros suficientes?}
    D -->|No| E[Avisar y no apuntarla]
    D -->|Sí| F[Restar de ahorros y sumar a invertido]
    E --> Z
    F --> Z
```

1. Tú eliges el importe y el día del mes.
2. Llegado el día, se apunta sola al abrir la app, aunque sea con retraso, y una sola vez por mes.
3. Si has saltado ese mes, no se apunta.
4. La app solo lleva la cuenta: **no compra nada ni mueve dinero real**.

## 8. Inicio de mes guiado 🕓 Fase 5

Sustituirá al cuadro que pide el ingreso principal al entrar:

1. Ingreso principal del mes.
2. Cuánto va a ahorros.
3. Recordatorio de la inversión: se apuntará sola, salvo que la saltes ese mes.

También se podrá omitir el mes entero.

## 9. Recorrido de metas 🕓 Fase 6

1. Escribes tu objetivo final y la app calcula las metas.
2. La mascota avanza según tus ahorros. Lo invertido no cuenta.
3. Al llegar a una meta, mensaje de ánimo. Al llegar al final, celebración especial. Cada mensaje sale una sola vez.
4. Si retiras o inviertes, la mascota retrocede, pero las metas conseguidas no se pierden.
