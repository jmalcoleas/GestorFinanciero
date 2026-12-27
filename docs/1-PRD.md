# 1. PRD: qué es el producto

> **En una frase:** una app de Windows que ayuda a repartir el dinero de cada mes entre gastar y ahorrar, y a saber en todo momento si el mes va bien.

Última actualización: 2026-12-27 · Documentos: **PRD** · [TRD](2-TRD.md) · [UI/UX](3-UI-UX.md) · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

**Cómo leer los estados:** ✅ funciona en la rama `version-2` · 🕓 planeado y aprobado · 💡 propuesta o idea, sin aprobar

## El problema

La mayoría de las apps de finanzas cuentan lo que ya ha pasado. Cuando avisan de que has gastado demasiado, el mes ya ha terminado.

Gestor Financiero parte de una rutina sencilla:

1. Al empezar el mes, apuntas tu ingreso.
2. Decides cuánto va a ahorros.
3. El resto es lo que puedes gastar.
4. Cada gasto se descuenta, y un semáforo te dice si vas bien.

## Para quién

Para una persona que quiere llevar sus cuentas en su propio ordenador, sin conectar su banco y sin subir sus datos a internet. No hace falta saber de contabilidad.

En un mismo ordenador puede haber varias cuentas de usuario, y cada una solo ve sus datos dentro de la app.

## Objetivos

- Saber en pocos segundos cuánto dinero queda disponible este mes.
- Ahorrar primero y gastar después.
- Ver crecer los ahorros, con sus intereses y metas.
- Que los datos sean del usuario: un archivo en su ordenador, fácil de copiar.

## Qué hace la app

### Cuenta de usuario

| N.º | Función | Estado |
|---|---|---|
| U1 | Crear una cuenta con nombre, correo, contraseña y saldos de partida | ✅ |
| U2 | Entrar y cerrar sesión | ✅ |
| U3 | Corregir los saldos de partida | ✅ |
| U4 | Esperar un poco tras varios intentos fallidos de contraseña o de código | ✅ |
| U5 | Cambiar el nombre, el correo y la contraseña | 🕓 Nuevo diseño |
| U6 | Elegir una mascota como imagen de perfil, opcional | 🕓 Nuevo diseño |
| U7 | Recibir un código de recuperación al crear la cuenta o, si ya existía, al entrar | ✅ |
| U8 | Volver a entrar con ese código si se olvida el correo o la contraseña | ✅ |
| U9 | Crear otro código, con la contraseña actual | ✅ |

### Ingresos y gastos

| N.º | Función | Estado |
|---|---|---|
| G1 | Añadir, editar y eliminar ingresos y gastos | ✅ |
| G2 | Indicar qué parte de un ingreso va a ahorros | ✅ |
| G3 | Crear categorías al escribirlas | ✅ |
| G4 | Moverse entre meses | ✅ |
| G5 | Pedir el ingreso principal al empezar el mes, con opción de omitirlo | ✅ |
| G6 | Gráfico de ingresos y gastos de 6 meses | 🕓 Fase 2 |
| G7 | Gráfico de gastos por categoría | 🕓 Fase 2 |
| G8 | Asistente guiado de inicio de mes | 🕓 Fase 5 |

### Aspecto

| N.º | Función | Estado |
|---|---|---|
| E1 | Nuevo diseño minimalista, con lo que te queda este mes en primer plano | 🕓 Nuevo diseño |
| E2 | Modo oscuro que el usuario activa o desactiva | 🕓 Nuevo diseño |
| E3 | Página Ajustes con el perfil, la apariencia, los saldos de partida, la seguridad y los datos de la app | 🕓 Nuevo diseño |
| E4 | Apuntar un gasto empezando por el importe y viendo cuánto quedaría | 🕓 Nuevo diseño |
| E5 | Verse nítida con el escalado de Windows, y poder usarse con teclado y lector de pantalla | 🕓 Escalado y accesibilidad |

### Presupuestos

| N.º | Función | Estado |
|---|---|---|
| P1 | Poner un límite de gasto por categoría y mes | ✅ |
| P2 | Copiar los presupuestos del mes anterior | ✅ |
| P3 | Semáforo por categoría y del mes completo | ✅ |
| P4 | Felicitación al cerrar un mes sin pasarse | ✅ |
| P5 | Ver cuánto dinero está presupuestado y cuánto queda sin asignar, con aviso si se presupuesta de más | 🕓 Presupuestos y semáforo |
| P6 | Marcar un presupuesto como gasto fijo, para que no altere el ritmo del mes | 🕓 Presupuestos y semáforo |
| P7 | Ver los gastos que no tienen presupuesto | 🕓 Presupuestos y semáforo |
| P8 | No crear dos veces la misma categoría por una tilde, una mayúscula o un espacio | 🕓 Presupuestos y semáforo |

### Ahorros e inversiones

| N.º | Función | Estado |
|---|---|---|
| A1 | Ver el total ahorrado y lo aportado en el mes | ✅ |
| A2 | Calcular intereses diarios con abono mensual y retención | 🕓 Fase 3 |
| A3 | Pasar dinero de ahorros a la cuenta en una emergencia | 🕓 Fase 3 |
| A4 | Registrar una inversión mensual automática, que se puede saltar un mes | 🕓 Fase 4 |
| A5 | Ver lo invertido, su valor actual y la ganancia o pérdida | 🕓 Fase 4 |
| A6 | Recorrido de metas de ahorro con una mascota | 🕓 Fase 6 |
| A7 | Ver en el recorrido la mascota elegida en el perfil | 🕓 Fase 6 |

### Datos

| N.º | Función | Estado |
|---|---|---|
| D1 | Guardar todo en un archivo local, sin instalar nada | ✅ |
| D2 | Copia automática antes de actualizar la base de datos | ✅ |
| D3 | Botones para hacer y recuperar una copia de seguridad | ✅ |

## Reglas del dinero

| Concepto | Hoy ✅ | Con ahorros e inversiones 🕓 |
|---|---|---|
| **Cuenta** | saldo inicial + ingresos − parte a ahorros − gastos | saldo inicial + ingresos − aportaciones + retiradas − gastos |
| **Ahorros** | ahorros iniciales + parte a ahorros de los ingresos | iniciales + aportaciones − retiradas + intereses netos − inversiones |
| **Disponible del mes** | ingresos − a ahorros − gastos | ingresos − aportaciones + retiradas − gastos |

Un presupuesto es un límite: no mueve dinero.

**Lo que sobra al acabar el mes** se queda en la cuenta. El disponible empieza de cero cada mes, con los ingresos de ese mes ✅. 💡 Al empezar el mes siguiente, la app podría ofrecer pasarlo a ahorros.

**Sin asignar** 🕓 = ingresos − a ahorros − total presupuestado. Si es negativo, los presupuestos superan el dinero que hay para gastar.

**Semáforo**

| | Verde | Ámbar | Rojo |
|---|---|---|---|
| **Categoría** | menos del 80 % | desde el 80 % | se ha superado el presupuesto |
| **Mes** | dentro del ritmo | más de 10 puntos por delante del ritmo del mes | más de 25 puntos por delante, o presupuesto total superado |

Ejemplo del ritmo: si ha pasado el 50 % del mes y se ha gastado el 65 %, va 15 puntos por delante, así que está en ámbar.

**Cambios previstos en el semáforo** 🕓
- Los presupuestos marcados como gasto fijo, por ejemplo un alquiler que se paga el día 1, no cuentan para el ritmo. Sí cuentan para el total presupuestado.
- Los gastos sin presupuesto se muestran aparte. Hoy el semáforo no los tiene en cuenta.
- Si el disponible del mes es negativo, el semáforo nunca dice que vas bien.

## Qué debe cumplir siempre

- **Exacta:** los importes cuadran al céntimo.
- **Privada:** funciona sin internet y no envía datos. El correo solo sirve para entrar.
- **Portable:** se copia la carpeta y funciona en otro Windows 10 u 11.
- **Sin sustos:** actualizar la app no puede perder datos.
- **Clara:** textos en español y sin palabras técnicas.

## Qué queda fuera de la versión 2

- Conectarse al banco o importar movimientos.
- Consultar la bolsa en directo: el valor de la inversión se anota a mano.
- Registrar ventas de inversiones.
- Sincronizar varios dispositivos.
- Dar consejos de inversión.

## Cómo sabremos que está bien hecha

- Los intereses calculados coinciden al céntimo con un caso real.
- Los totales son idénticos antes y después de actualizar una base de datos existente.
- Las pruebas automáticas pasan.
- Una persona nueva puede crear su cuenta y apuntar su primer gasto sin ayuda.

## Decisiones abiertas

| Decisión | Cuándo hace falta |
|---|---|
| 💡 Pasar a ahorros lo que sobró del mes anterior, y cómo se cuenta | Antes de la fase 3 |
| 💡 Recorrido ascendente en lugar de en zigzag | Fase 6 |
| 💡 Logo propio, separado de la mascota | Fase 6 |
| Nombre de la mascota principal | Fase 6 |
| Licencia del código | Fase 7 |
| 💡 Versión para móvil | Después de publicar la versión 2 |
