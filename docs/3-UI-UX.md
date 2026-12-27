# 3. UI/UX: guía de estilo y pantallas

> **En una frase:** una app minimalista, con identidad propia: Ciruela de día, Noche si el usuario activa el modo oscuro, y lo que te queda este mes siempre en primer plano.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · **UI/UX** · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

**Estados:** ✅ funciona · 🕓 planeado · 💡 propuesta o idea, sin aprobar

El estilo de este documento está aprobado y se está programando en la fase [Nuevo diseño](6-Plan-Implementacion.md#nuevo-diseño). Ya están los colores, los botones, las tarjetas, los campos de texto, las listas, la fecha y su calendario, las tablas, los avisos, los errores debajo de cada campo, el login, la barra lateral, la página Ajustes, Mi mes y la tarjeta de Ahorros ✅. El resto, todavía no 🕓. La app actual se describe [al final](#cómo-es-la-app-ahora-).

Si un boceto y este documento no coinciden, manda este documento.

# Parte 1. Guía de estilo

## Los cinco principios

1. **Una cosa importante por pantalla.** En Mi mes es "Te quedan este mes". Se ve la primera y en grande.
2. **Menos es más.** Si algo no ayuda a decidir, no se muestra. Mejor espacio vacío que líneas y recuadros.
3. **Un solo botón principal por pantalla.** El resto son discretos.
4. **El color significa algo.** Verde y rojo solo se usan para el dinero y su estado, nunca de adorno.
5. **El color no va solo.** Siempre lo acompaña un texto o un signo: "Excedido", "+", "−".

## Colores

Hay dos temas con las mismas piezas. **Ciruela** es el de inicio y **Noche** es el modo oscuro.

| Pieza | Para qué se usa | Ciruela | Noche |
|---|---|---|---|
| Lateral | Barra lateral y tarjeta destacada | `#43213F` | `#100F24` |
| Texto lateral | Texto sobre Lateral | `#EBDCE8` | `#C3C0E0` |
| Lateral al pasar | Opción con el ratón encima, página activa y hueco de la barra de consumo | `#5A3155` | `#24224A` |
| Destacado | Raya de la página activa, cifra principal y barra de consumo | `#F2A65A` | `#7C6CF2` |
| Texto destacado | Texto sobre Destacado | `#3A1B36` | `#0D0C1D` |
| Fondo | Fondo de la ventana | `#F4F1F5` | `#191833` |
| Tarjeta | Tarjetas, tablas y cuadros | `#FFFFFF` | `#262449` |
| Texto | Texto normal | `#2B1A29` | `#F1F0FA` |
| Texto suave | Etiquetas y ayudas | `#6E5F6C` | `#A9A6CC` |
| Principal | Botón principal y enlaces | `#7D2E68` | `#FFC857` |
| Principal al pasar | Botón con el ratón encima | `#672455` | `#FFD67F` |
| Texto principal | Texto sobre Principal | `#FFFFFF` | `#1B1A33` |
| Bien | Ingresos y buen estado | `#256F4D` | `#6FD39B` |
| Aviso | Casi agotado | `#995A00` | `#FFB454` |
| Mal | Gastos y excedido | `#B8323F` | `#FF8A8A` |
| Ahorro | Ahorros y recorrido | `#4C5FA8` | `#6EC6F5` |
| Texto de etiqueta | Texto sobre Bien, Aviso y Mal | `#FFFFFF` | `#191833` |
| Línea | Separadores y barras vacías | `#E3DAE2` | `#3C3968` |
| Borde de campo | Contorno de los campos y botones secundarios | `#8E7C8B` | `#7E7AB0` |
| Selección | Fila elegida | `#F3E6EF` | `#35326A` |

**Reglas**
- En el código, las pantallas piden el color por su nombre de pieza. Nunca escriben un código de color. Así, cambiar de tema cambia todo.
- No se añaden colores nuevos sin apuntarlos en esta tabla.
- Los textos alcanzan un contraste mínimo de 4,5 y los contornos de campos y botones, de 3. Lo comprueba una prueba automática en los dos temas.

## Letra

**Segoe UI**, que ya viene con Windows. Solo dos grosores: normal y seminegrita.

| Uso | Tamaño | Grosor |
|---|---|---|
| Cifra principal | 24 pt | Seminegrita |
| Título de página | 15 pt | Seminegrita |
| Cifras de las tarjetas | 13 pt | Seminegrita |
| Texto, botones y campos | 10 pt | Normal |
| Saludo de la barra lateral | 10 pt | Seminegrita |
| Textos de la tarjeta destacada | 10 pt | Normal |
| Etiquetas y ayudas | 9 pt | Normal |

- Mayúscula solo en la primera palabra: "Nuevo gasto", no "Nuevo Gasto" ni "NUEVO GASTO".
- Los importes, siempre con dos decimales y el símbolo detrás: `1.500,00 €`.
- En las tablas, los importes van alineados a la derecha.

## Espacios y formas

- **Espacios:** 4, 8, 12, 16 o 24 píxeles. Entre tarjetas, 12. Dentro de una tarjeta, 16.
- **Esquinas redondeadas:** tarjetas 10, botones y campos 6, etiquetas 5.
- **Sin sombras, degradados ni marcos decorativos.** Las tarjetas se distinguen por el color de fondo.
- **Barra lateral:** 200 píxeles de ancho.

## Piezas

| Pieza | Cómo es |
|---|---|
| **Botón principal** | Fondo Principal, sin borde. Uno por pantalla o cuadro |
| **Botón secundario** | Sin fondo, con Borde de campo y Texto normal |
| **Botón de texto** | Solo texto en color Principal, para acciones menores |
| **Botón de eliminar** | Como el secundario, con el texto en color Mal. Eliminar siempre pide confirmación. También se usa para cerrar sesión, que no la pide |
| **Campo** | Fondo Tarjeta y Borde de campo. Si no se puede cambiar, fondo Fondo. Al escribir en él, el borde pasa a Principal y se hace más grueso |
| **Error en un campo** | Borde en color Mal y, justo debajo del campo, el mensaje del mismo color. Igual en las listas y la fecha |
| **Lista desplegable** | Como un campo, con una flecha a la derecha. Al abrirla, la opción elegida va en Selección. Si no se puede cambiar, sin flecha |
| **Fecha** | Como un campo, con el icono de un calendario a la derecha. Se puede escribir, cambiar de día con las flechas arriba y abajo, o elegir en el calendario con el icono, F4 o Alt+flecha abajo |
| **Calendario** | Fondo Tarjeta y Borde de campo. La semana empieza en lunes. El día elegido va en Principal y los de otros meses, en Texto suave. Abajo, **Hoy** |
| **Tarjeta destacada** | Fondo Lateral, cifra en Destacado. Una por página. Si una frase no cabe, su importe pasa entero a la línea siguiente |
| **Tarjeta** | Etiqueta en Texto suave y la cifra debajo |
| **Etiqueta de estado** | Fondo Bien, Aviso o Mal, con su palabra |
| **Barra de progreso** | 8 píxeles de alto, sobre fondo Línea. La marca del ritmo del mes es una raya en color Texto que sobresale por arriba y por abajo |
| **Barra de consumo** | Solo en la tarjeta destacada de Mi mes, con su frase debajo. Relleno Destacado sobre Lateral al pasar, siempre del mismo color: no es otro semáforo. Si se gasta de más, se queda llena ✅ |
| **Tabla** | Títulos en Texto suave, sin líneas verticales. Una línea fina entre filas. Fila elegida en Selección |
| **Opción de la barra lateral** | Un icono y el texto, en Texto lateral sobre Lateral. Con el ratón encima, fondo Lateral al pasar. La página abierta lleva ese mismo fondo, una raya Destacado de 4 píxeles a la izquierda y el texto en seminegrita ✅ |
| **Inicial del perfil** | Círculo Destacado con la primera letra del nombre |
| **Selector** | Resumen, Movimientos, Presupuestos: la opción activa, en seminegrita y subrayada en Principal |
| **Etiqueta de estado en tablas** | 22 píxeles de alto y el mismo ancho en todas |
| **Sin datos** | Una frase que explica qué hacer y un botón. Nunca una tabla o un gráfico vacíos |

**Botones en columna:** cuando van uno debajo de otro, como en Ajustes, todos tienen el ancho del más largo.

**Botones**: además del color, muestran si el ratón está encima y si se han elegido con el teclado, con un contorno en color Principal. En la barra lateral, el contorno es del color del texto. Desactivados, usan Texto suave: el principal sobre fondo Selección y los demás con el contorno en Línea.

**Gráficos:** barras lisas en Bien y Mal, con leyenda y sin efectos 3D. Dos o tres importes redondos de referencia a la izquierda, cada uno con una línea fina en color Línea, sin más cuadrícula. Los de ahorros usan Ahorro.

**Iconos:** de línea fina, de un solo color y siempre con texto al lado.

## Cómo habla la app

- De tú, con frases cortas y sin palabras técnicas.
- Los avisos dicen cómo arreglarlo: "El importe debe ser mayor que 0, por ejemplo 1.200,50".
- Los botones dicen lo que hacen: "Eliminar gasto", no "Aceptar".
- Anima, pero no riñe: "Te has pasado 7,00 € en Cenas", no "¡Has gastado demasiado!".

## Mascota e icono

- Hay cinco mascotas originales, creadas con IA para esta app: yorky, ardilla, mapache, toro y zorro. Tienen líneas finas y colores planos.
- La principal es el yorky. El icono de la app será siempre él.
- 💡 Propuesta sin decidir: usar un símbolo sencillo como icono y dejar las mascotas para el perfil, el recorrido y las celebraciones, porque a 16 píxeles la cara apenas se distingue.
- El icono lleva la cabeza sobre el color Lateral de Ciruela. En los tamaños pequeños se acerca a la cara para que se distinga.
- En Ajustes se elige una, y la misma sirve para el perfil y para el recorrido. Sin elegir ninguna, el perfil muestra la inicial del nombre y el recorrido, el yorky.
- Se podrán añadir más en el futuro.
- Cada mascota necesita dos imágenes cuadradas con fondo transparente, de 1024 píxeles: cuerpo entero mirando a la derecha y cabeza de frente.
- Deben verse bien sobre los fondos de los dos temas.
- Aparecen en el icono, la barra lateral, Ajustes, el recorrido y las celebraciones. En el resto de pantallas no, para no distraer.
- No se parecerán a personajes de series ni llevarán elementos de ellas.

## Cómo se diseña una pantalla nueva

Las pantallas que ya existen se mejoran directamente en la app. Las que aún no existen se dibujan antes de programarlas:

1. Se prepara un primer boceto con estos colores y piezas, y con datos inventados.
2. Se prueban alternativas en **Figma**, si ayuda a decidir. Es opcional.
3. La versión elegida se guarda como imagen y lo decidido se escribe en este documento.
4. Se programa con las piezas comunes de la app.

**Para que todo tenga la misma estética**
- El archivo de Figma tiene tres páginas: **Piezas**, con los dos temas; **Referencia**, con Mi mes y Ahorros como son en la app; y **Pantallas nuevas**.
- Una pantalla nueva solo usa piezas de este documento. Si falta una, primero se añade aquí.
- Cambiar una pieza la cambia en toda la app, no solo en la pantalla nueva.
- Figma es un borrador: manda este documento.

# Parte 2. Pantallas nuevas 🕓

## Navegación

- La barra lateral tiene **Mi mes** (antes "Ingresos y gastos") y **Ahorros**. Abajo, **Ajustes** ✅. Sus iconos son un calendario, un banco y un engranaje.
- Arriba aparece la inicial del nombre ✅. Cuando se pueda elegir mascota, saldrá su cabeza 🕓.

## Mi mes

```
┌──────────────┬────────────────────────────────────────────────────┐
│ Hola, Ana    │ ‹ Diciembre 2026 ›  Este mes  Nuevo ingreso [Gasto]│
│              │ Resumen   Movimientos   Presupuestos               │
│ ▌Mi mes      │ ┌──────────────────┐ ┌────────────┐ ┌────────────┐ │
│  Ahorros     │ │ Te quedan        │ │ Ingresos   │ │ Gastos     │ │
│              │ │ este mes         │ ├────────────┤ ├────────────┤ │
│              │ │ 412,50 €         │ │ A ahorros  │ │ Tu ritmo   │ │
│              │ │ ▓▓▓▓▓▓░░░        │ │            │ │            │ │
│              │ │ En la cuenta: …  │ └────────────┘ └────────────┘ │
│              │ └──────────────────┘                               │
│              │ ┌──────────────────────────┐ ┌─────────────────┐   │
│              │ │ Presupuestos             │ │ Últimos 6 meses │   │
│ Ajustes      │ │ Ocio  ▓▓▓▓▓░ Casi agotado│ │ (barras)        │   │
└──────────────┴────────────────────────────────────────────────────┘
```

Funciona ya ✅, menos los gráficos 🕓. **Este mes** vuelve al mes actual.

**Resumen** es lo que se ve al abrir:
- Tarjeta destacada: "Te quedan este mes", o "Te has pasado este mes" si es negativo, y, debajo, el total de la cuenta ✅.
- Dentro de ella, la barra de consumo con su frase: «Has gastado 787,50 € de 1.200,00 €» ✅. Los 1.200,00 € son los ingresos menos lo que va a ahorros. Sin ingresos ese mes, o si todo va a ahorros, no sale.
- El total aclara que no es solo del mes que se ve, para no confundirlo con lo que queda: «En la cuenta, con todos los meses: 2.340,00 €» ✅.
- Cuatro tarjetas: Ingresos, Gastos, A ahorros y Tu ritmo (el semáforo del mes, con palabras).
- Los presupuestos del mes con su barra. Primero, los que están peor. **Ver todos** lleva a Presupuestos.
- Los gráficos, desde la fase 2 🕓. Van a la derecha y son más estrechos que los presupuestos, que ayudan más a decidir. Hasta entonces, los presupuestos ocupan todo el ancho.

**Movimientos:** la lista completa del mes, con Editar y Eliminar al elegir una fila. Con el teclado, Intro edita y Supr elimina. Después de cada cambio se conservan la fila elegida y el sitio en la lista ✅. No hay columna Tipo, porque el signo y el color del importe ya dicen si es un ingreso o un gasto ✅.

**Presupuestos:** el semáforo del mes con su detalle y la lista completa, con Editar, Eliminar, Apuntar gasto y Copiar del mes anterior. Se usa igual que la lista de Movimientos ✅. Se añadirán el dinero para gastar, el presupuestado y el que queda sin asignar, con un aviso si se presupuesta de más, y los gastos sin presupuesto 🕓.

**Nuevo gasto** es el botón principal, porque es lo que más se usa. **Nuevo ingreso** va al lado, como secundario. En Presupuestos, el botón principal pasa a ser **Nuevo presupuesto**.

La posición de las listas y los botones se ajustará al verlo funcionando.

## Ahorros

```
┌──────────────┬────────────────────────────────────────────────────┐
│ Hola, Ana    │ Ahorros                         Retirar  [Aportar] │
│              │ Resumen   Cuenta de ahorro   Inversiones           │
│  Mi mes      │ ┌──────────────────┐ ┌────────────┐ ┌────────────┐ │
│ ▌Ahorros     │ │ Has ahorrado     │ │ Interés    │ │ Intereses  │ │
│              │ │ 1.760,00 €       │ │ estimado   │ │ cobrados   │ │
│              │ │ Este mes: +300 € │ ├────────────┤ ├────────────┤ │
│              │ │                  │ │ Invertido  │ │ Valor      │ │
│              │ └──────────────────┘ └────────────┘ └────────────┘ │
│              │ ┌────────────────────────────────────────────────┐ │
│              │ │ Tu recorrido: faltan 240 € para 2.000 €        │ │
│ Ajustes      │ │  ●╲  ╱(perro)╲  ╱○╲  ╱○╲  ╱⚑                   │ │
└──────────────┴────────────────────────────────────────────────────┘
```

Se divide en **Resumen**, **Cuenta de ahorro** e **Inversiones**. Cada tarjeta, apartado y botón aparece cuando exista su función. Hasta la fase 3 solo está el Resumen, sin selector.

De momento está la tarjeta destacada, a todo el ancho ✅. Pasará a su sitio del dibujo cuando lleguen las demás. Si aún no hay ahorros, debajo sale una frase que explica cómo empezar, con el botón **Apuntar un ingreso** ✅.

- **Resumen:** tarjeta destacada con el total ahorrado y lo aportado este mes, cuatro tarjetas y el recorrido.
- **Cuenta de ahorro** (fase 3): interés estimado del mes, intereses cobrados, tipo de interés e historial. Lo estimado siempre lleva la palabra «estimado». Botón principal: Aportar. Secundarios: Retirar y Cambiar el tipo.
- **Inversiones** (fase 4): total invertido, valor actual, ganancia o pérdida y aportaciones. Junto al valor sale la fecha en que se anotó. La próxima aportación se muestra aparte de las ya apuntadas, y las que apuntó la app sola lo dicen. Botón principal: Anotar valor. Secundarios: Aportación puntual y Editar el plan.
- **Recorrido** (fase 6, en el Resumen): camino en zigzag en color Ahorro, con las metas conseguidas, la siguiente y el objetivo final. Indica cuánto falta y se ve entero sin desplazarse. 💡 Propuesta sin decidir: un camino que sube por etapas, porque en zigzag la mitad de las metas quedan más abajo que la anterior y parece que se pierde dinero.

Al llegar a una meta sale un mensaje de ánimo. Al llegar al final, confeti y fuegos artificiales que se paran solos y se pueden cerrar.

## Ajustes

Una sola página, sin apartados ✅. Hoy tiene tres bloques: Perfil, Dinero y seguridad, y Sesión. Con el modo oscuro y los cambios del perfil pasará a cinco 🕓. De arriba abajo:

| Bloque | Contenido |
|---|---|
| **Perfil** | Mascota o inicial, nombre y correo. Botones: Elegir mascota y Editar |
| **Apariencia** | Interruptor de modo oscuro. El cambio es inmediato y se recuerda, también en el login |
| **Dinero** | Saldos de partida |
| **Seguridad y datos** | Contraseña, código de recuperación y copias de seguridad, cada uno con su botón |
| **Acerca de y sesión** | Versión de la app, dónde se guardan los datos y qué protege la contraseña, explicado sin tecnicismos. Al final, Cerrar sesión, con el texto en color Mal |

- No tiene botón principal: nada aquí es urgente.
- Al elegir mascota se ven las cinco cabezas y la opción de volver a la inicial.
- Para cambiar el correo o la contraseña se pide antes la contraseña actual.

## Cuadros y login

- Todos los cuadros tienen el mismo aspecto: título, campos, ayuda corta y los botones abajo a la derecha. El primer botón termina donde los campos ✅.
- Los avisos de la app siguen el tema, en lugar de usar los cuadros estándar de Windows ✅.
- **Intro** guarda y **Escape** cancela. En las preguntas que borran o sustituyen datos, Intro cancela.
- **Nuevo gasto y Nuevo ingreso** ✅: el título dice cuál de los dos es, también al editar. El importe es el primer campo y el cursor empieza en él. Debajo, una línea en Texto suave:
  - En un gasto, cuánto quedaría: «Te quedarán 367,50 € este mes». Si no llega, «Te pasarás 32,50 € este mes». Si la fecha es de otro mes, dice cuál: «en noviembre», o «en noviembre 2025» si es de otro año.
  - En un ingreso, la parte que entra en la cuenta. El campo de lo que va a ahorros está entre el importe y esta línea.
  - Si falta el importe o algo no se entiende, se queda vacía sin mover los demás campos. Solo pasa a una segunda línea con importes muy grandes. Lo que esté mal se explica al guardar.
- **Al entrar sale como máximo un cuadro** 🕓. Lo demás espera a la próxima vez o se muestra dentro de la página.
- El login usa una tarjeta centrada sobre el fondo, con el nombre de la app. El error de cada campo sale debajo de él, y el de entrar, debajo de los dos campos, sin abrir otra ventana ✅. Debajo, como botón de texto, «He olvidado mi correo o mi contraseña» ✅. Los textos empiezan donde las etiquetas y el botón principal termina donde los campos ✅.
- **Recuperar la cuenta** (ya funciona con el aspecto actual): dos pasos en el mismo cuadro. Primero el código. Si es correcto, el correo y los campos de la contraseña nueva.
- **Inicio de mes** (fase 5): tres pasos cortos, uno por pantalla: ingreso, parte a ahorros y recordatorio de la inversión.
- **Tu código de recuperación** (ya funciona con el aspecto actual): el código en grande, con Copiar debajo, y tres avisos cortos. Botones: Ya lo he guardado y Más tarde. Aquí Intro no confirma, para que nadie acepte sin leer. Para crear otro, antes se pide la contraseña actual en un cuadro aparte.
- **Copias de seguridad** (ya funciona con el aspecto actual): dos botones, hacer una copia y recuperarla. Recuperar avisa de que sustituye los datos actuales y guarda antes una copia de ellos.

## Tamaño

Ventana de 1120 × 720 al abrir, y de 1020 × 640 como mínimo. Todo debe caber en el tamaño mínimo.

Con el escalado de Windows al 125 % y 150 % debe verse nítida y sin textos cortados 🕓. Si la pantalla es más pequeña que la ventana, se abre ajustada a la pantalla.

# Cómo es la app ahora ✅

Hasta que se termine el nuevo diseño:

- Barra lateral con Mi mes, Ahorros y, abajo, Ajustes.
- Ajustes, con el perfil, los saldos de partida, el código de recuperación, las copias de seguridad y cerrar sesión.
- Mi mes, con Resumen, Movimientos y Presupuestos, como se describe arriba. Faltan los gráficos.
- Ahorros, con el total ahorrado y lo aportado este mes.
- Colores del tema Ciruela, todavía sin modo oscuro.
- Listas, fecha y calendario propios.
