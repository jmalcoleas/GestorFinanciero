# 4. AppFlow: qué pasa paso a paso

> **En una frase:** entras, la app te pide el ingreso del mes si falta, y a partir de ahí apuntas gastos y vigilas el semáforo.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · [UI/UX](3-UI-UX.md) · **AppFlow** · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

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
    C -->|He olvidado mis datos| Q[Código de recuperación]
    Q -->|Incorrecto| Q
    Q -->|Correcto| P[Ver el correo y poner otra contraseña]
    P --> F
    D -->|Incorrectos| D
    D -->|5 fallos| W[Espera de 30 segundos o más]
    W --> D
    D -->|Correctos| F[Ventana principal]
    E --> F
    F -->|Cerrar sesión| C
    F -->|Cerrar la ventana| Z[Fin]
```

1. La app abre `gestor.db`, o lo crea si no existe. Si los datos son de una versión anterior, hace una copia y los actualiza.
2. **Con cuenta:** correo y contraseña. Si algo falla, el aviso sale en rojo en la misma pantalla y no dice cuál de los dos es incorrecto. Tras 5 fallos hay que esperar 30 segundos, y cada fallo más dobla la espera, hasta 15 minutos. Una cuenta atrás muestra lo que falta. Entrar bien borra los fallos de ese correo, no los de los demás. Todos se olvidan tras tres horas sin fallos nuevos.
3. **Con cuenta, pero sin recordar el correo o la contraseña:** ver [Recuperar la cuenta](#recuperar-la-cuenta-).
4. **Sin cuenta:** nombre, correo, contraseña de 8 caracteres o más, dinero en la cuenta y dinero ahorrado. Se crean 9 categorías iniciales y se entra directamente.
5. Al cerrar sesión se vuelve al login.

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

Hoy pueden salir varios cuadros seguidos. En la fase 5 saldrá uno como máximo cada vez que entres, por este orden: código de recuperación, inicio de mes y felicitaciones, juntas si hay varias 🕓.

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

1. Pulsas **Nuevo gasto** o **Nuevo ingreso**. En el apartado Presupuestos, **Apuntar gasto** ya trae la categoría de la fila elegida.
   - El cuadro empieza por el importe. En un gasto, dice cuánto te quedaría en el mes de la fecha. Al editar uno, el importe de antes no se cuenta dos veces.
2. La app comprueba que haya categoría, que la fecha se entienda y esté entre 2000 y 2100, que el importe sea mayor que 0 y que lo destinado a ahorros no supere el ingreso.
3. Si la categoría no existe, se crea.
4. Se guarda y se actualiza todo. Si la fecha es de otro mes, la app salta a ese mes.

**Cambios previstos** 🕓: una categoría que solo se diferencie de otra en tildes, mayúsculas o espacios se tratará como la misma.

**Desde Ahorros:** si aún no tienes ahorros, **Apuntar un ingreso** abre el mismo cuadro, pero la app se queda en Ahorros. Si lo guardado no lleva nada a ahorros, un aviso dice en qué mes de Mi mes está.

**Editar:** elige una fila y pulsa Editar, haz doble clic o pulsa Intro.
**Eliminar:** elige una fila y pulsa Eliminar o la tecla Supr. Pide confirmación. El movimiento deja de contar, pero queda guardado como inactivo.

## 4. Presupuestos ✅

1. **Nuevo presupuesto:** eliges o escribes un destino y una cantidad para el mes que estás viendo. Si esa categoría ya tenía presupuesto ese mes, se actualiza.
2. **Copiar del mes anterior:** copia los que falten y respeta los que ya tengas.
3. Cada gasto de esa categoría lo va consumiendo, y el semáforo cambia.
4. **Eliminar:** borra el límite, no los gastos.
5. **Gasto fijo** 🕓: al marcar un presupuesto como fijo, deja de contar para el ritmo del mes. Al copiar los presupuestos se copia también la marca.

## Cambiar a modo oscuro 🕓 Nuevo diseño

1. En **Ajustes**, pulsas el interruptor **Modo oscuro**.
2. La app cambia al momento, sin reiniciar y sin perder lo que estabas viendo.
3. La próxima vez se abre con el tema que dejaste, también en el login.

La app empieza en modo claro.

## Cambiar tus datos en Ajustes 🕓 Nuevo diseño

1. En la barra lateral, abres **Ajustes**.
2. **Mascota:** eliges una de las cinco y sale en tu perfil. Se puede quitar, y entonces vuelve a salir tu inicial.
3. **Nombre:** se cambia directamente.
4. **Correo o contraseña:** la app pide antes la contraseña actual. Si no es correcta, no cambia nada. El correo nuevo no puede ser el de otra cuenta.
5. **Saldos de partida:** se corrigen con **Corregir saldos** ✅.
6. **Cerrar sesión:** vuelve al login ✅.

## Recuperar la cuenta ✅

1. En el login, pulsas **He olvidado mi correo o mi contraseña** y escribes tu código de recuperación.
2. Si no es correcto, ya se ha usado o lo has cambiado por otro, sale el mismo aviso en rojo. Los fallos cuentan para la misma espera que los del login. Si le faltan caracteres, la app te lo dice y no cuenta como fallo.
3. Si es correcto, ves tu correo y pones una contraseña nueva.
4. Al pulsar **Guardar y entrar**, la contraseña cambia, el código deja de valer y entras. Tus datos no cambian. La app te muestra un código nuevo.
5. Si solo habías olvidado el correo, pulsas **Cancelar** y entras con tu contraseña de siempre. El código sigue valiendo.

Sin la contraseña y sin el código, la cuenta no se puede recuperar.

## Crear otro código de recuperación ✅

1. En **Ajustes**, pulsas **Crear código nuevo** y escribes tu contraseña actual.
2. La app muestra un código nuevo. Al pulsar **Ya lo he guardado**, el anterior deja de valer. Con **Más tarde**, no cambia nada.

## Hacer y recuperar una copia de seguridad ✅

Se abre en **Ajustes**, con **Hacer o recuperar copias**.

1. **Hacer una copia:** eliges dónde guardarla. La app comprueba que ha quedado bien. Conviene que sea fuera del ordenador, por ejemplo en un USB.
2. **Recuperar una copia:** eliges el archivo. La app comprueba que es válido y avisa de que sustituirá los datos actuales de todas las cuentas.
3. Si aceptas, guarda antes una copia de los datos actuales, recupera la elegida y vuelve al login. Hay que entrar con el correo y la contraseña que había en esa copia. Vale el código de recuperación que hubiera en esa copia, aunque ya se hubiera usado. Si después se creó otro, ese deja de valer.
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

💡 Si el mes anterior sobró dinero, el asistente podría ofrecer pasarlo a ahorros.

## 9. Recorrido de metas 🕓 Fase 6

1. Escribes tu objetivo final y la app calcula las metas.
2. La mascota que elegiste en Ajustes avanza según tus ahorros. Si no elegiste ninguna, sale el yorky. Lo invertido no cuenta.
3. Al llegar a una meta, mensaje de ánimo. Al llegar al final, celebración especial. Cada mensaje sale una sola vez.
4. Si retiras o inviertes, la mascota retrocede, pero las metas conseguidas no se pierden.
