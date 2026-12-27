# 3. UI/UX: guía de estilo y pantallas

> **En una frase:** una app minimalista, con identidad propia: Ciruela de día, Noche si el usuario activa el modo oscuro, y lo que te queda este mes siempre en primer plano.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · **UI/UX** · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

**Estados:** ✅ funciona · 🕓 planeado · 💡 propuesta o idea, sin aprobar

El estilo de este documento está aprobado y se está programando en la fase [Nuevo diseño](6-Plan-Implementacion.md#nuevo-diseño). Ya están los colores, los botones, las tarjetas, los campos de texto, las tablas, los avisos, los errores debajo de cada campo, el login, la barra lateral, la página Ajustes, Mi mes y la tarjeta de Ahorros ✅. El resto, todavía no 🕓. La app actual se describe [al final](#cómo-es-la-app-ahora-).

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
| Lateral al pasar | Opción con el ratón encima | `#5A3155` | `#24224A` |
| Destacado | Página activa y cifra principal | `#F2A65A` | `#7C6CF2` |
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
| **Error en un campo** | Borde en color Mal y, justo debajo del campo, el mensaje del mismo color. En las listas y la fecha, de momento solo el mensaje |
| **Tarjeta destacada** | Fondo Lateral, cifra en Destacado. Una por página |
| **Tarjeta** | Etiqueta en Texto suave y la cifra debajo |
| **Etiqueta de estado** | Fondo Bien, Aviso o Mal, con su palabra |
| **Barra de progreso** | 8 píxeles de alto, sobre fondo Línea. La marca del ritmo del mes es una raya en color Texto que sobresale por arriba y por abajo |
| **Tabla** | Títulos en Texto suave, sin líneas verticales. Una línea fina entre filas. Fila elegida en Selección |
| **Opción de la barra lateral** | Texto lateral sobre Lateral. La página abierta, en Destacado; con el ratón encima, en Lateral al pasar |
| **Inicial del perfil** | Círculo Destacado con la primera letra del nombre |
| **Selector** | Resumen, Movimientos, Presupuestos: la opción activa, en seminegrita y subrayada en Principal |
| **Etiqueta de estado en tablas** | 22 píxeles de alto y el mismo ancho en todas |
| **Sin datos** | Una frase que explica qué hacer y un botón. Nunca una tabla o un gráfico vacíos |

**Botones en columna:** cuando van uno debajo de otro, como en Ajustes, todos tienen el ancho del más largo.

**Botones**: además del color, muestran si el ratón está encima y si se han elegido con el teclado, con un contorno en color Principal. En la barra lateral, el contorno es del color del texto. Desactivados, usan Texto suave: el principal sobre fondo Selección y los demás con el contorno en Línea.

**Gráficos:** barras lisas en Bien y Mal, con leyenda, sin cuadrícula ni efectos 3D. Los de ahorros usan Ahorro.

**Iconos:** de línea fina, de un solo color y siempre con texto al lado.

## Cómo habla la app

- De tú, con frases cortas y sin palabras técnicas.
- Los avisos dicen cómo arreglarlo: "El importe debe ser mayor que 0, por ejemplo 1.200,50".
- Los botones dicen lo que hacen: "Eliminar gasto", no "Aceptar".
- Anima, pero no riñe: "Te has pasado 7,00 € en Cenas", no "¡Has gastado demasiado!".

## Mascota e icono

- Hay cinco mascotas originales, creadas con IA para esta app: yorky, ardilla, mapache, toro y zorro. Tienen líneas finas y colores planos.
- La principal es el yorky. El icono de la app será siempre él.
- El icono lleva la cabeza sobre el color Lateral de Ciruela. En los tamaños pequeños se acerca a la cara para que se distinga.
- En Ajustes se elige una, y la misma sirve para el perfil y para el recorrido. Sin elegir ninguna, el perfil muestra la inicial del nombre y el recorrido, el yorky.
- Se podrán añadir más en el futuro.
- Cada mascota necesita dos imágenes cuadradas con fondo transparente, de 1024 píxeles: cuerpo entero mirando a la derecha y cabeza de frente.
- Deben verse bien sobre los fondos de los dos temas.
- Aparecen en el icono, la barra lateral, Ajustes, el recorrido y las celebraciones. En el resto de pantallas no, para no distraer.
- No se parecerán a personajes de series ni llevarán elementos de ellas.

# Parte 2. Pantallas nuevas 🕓

## Navegación

- La barra lateral tiene **Mi mes** (antes "Ingresos y gastos") y **Ahorros**. Abajo, **Ajustes** ✅.
- Arriba aparece la inicial del nombre ✅. Cuando se pueda elegir mascota, saldrá su cabeza 🕓.

## Mi mes

```
┌──────────────┬────────────────────────────────────────────────────┐
│ Hola, Ana    │ ‹ Diciembre 2026 ›   Hoy     Nuevo ingreso [Gasto] │
│              │ Resumen   Movimientos   Presupuestos               │
│ ▌Mi mes      │ ┌──────────────────┐ ┌────────────┐ ┌────────────┐ │
│  Ahorros     │ │ Te quedan        │ │ Ingresos   │ │ Gastos     │ │
│              │ │ este mes         │ ├────────────┤ ├────────────┤ │
│              │ │ 412,50 €         │ │ A ahorros  │ │ Tu ritmo   │ │
│              │ │ En la cuenta: …  │ └────────────┘ └────────────┘ │
│              │ └──────────────────┘                               │
│              │ ┌─────────────────┐ ┌──────────────────────────┐   │
│              │ │ Últimos 6 meses │ │ Presupuestos             │   │
│ Ajustes      │ │ (barras)        │ │ Ocio  ▓▓▓▓▓░ Casi agotado│   │
└──────────────┴────────────────────────────────────────────────────┘
```

Todo funciona ya, menos los gráficos ✅.

**Resumen** es lo que se ve al abrir:
- Tarjeta destacada: "Te quedan este mes", o "Te has pasado este mes" si es negativo, y, debajo, el total de la cuenta.
- Cuatro tarjetas: Ingresos, Gastos, A ahorros y Tu ritmo (el semáforo del mes, con palabras).
- Los presupuestos del mes con su barra. Primero, los que están peor. **Ver todos** lleva a Presupuestos.
- Los gráficos, desde la fase 2 🕓. Hasta entonces, los presupuestos ocupan todo el ancho.

**Movimientos:** la lista completa del mes, con Editar y Eliminar al elegir una fila. Con el teclado, Intro edita y Supr elimina. Después de cada cambio se conservan la fila elegida y el sitio en la lista.

**Presupuestos:** el semáforo del mes con su detalle y la lista completa, con Editar, Eliminar, Apuntar gasto y Copiar del mes anterior. Se usa igual que la lista de Movimientos.

**Nuevo gasto** es el botón principal, porque es lo que más se usa. **Nuevo ingreso** va al lado, como secundario. En Presupuestos, el botón principal pasa a ser **Nuevo presupuesto**.

La posición de las listas y los botones se ajustará al verlo funcionando.

## Ahorros

```
┌──────────────┬────────────────────────────────────────────────────┐
│ Hola, Ana    │ Ahorros                         Retirar  [Aportar] │
│              │ Resumen   Cuenta de ahorro   Inversiones           │
│  Mi mes      │ ┌──────────────────┐ ┌────────────┐ ┌────────────┐ │
│ ▌Ahorros     │ │ Has ahorrado     │ │ Interés    │ │ Intereses  │ │
│              │ │ 1.760,00 €       │ │ estimado   │ │ acumulados │ │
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
- **Cuenta de ahorro** (fase 3): interés estimado del mes, intereses acumulados, tipo de interés e historial. Botón principal: Aportar. Secundarios: Retirar y Cambiar el tipo.
- **Inversiones** (fase 4): total invertido, valor actual, ganancia o pérdida y aportaciones. Botón principal: Anotar valor. Secundarios: Aportación puntual y Editar el plan.
- **Recorrido** (fase 6, en el Resumen): camino en zigzag en color Ahorro, con las metas conseguidas, la siguiente y el objetivo final. Indica cuánto falta y se ve entero sin desplazarse.

Al llegar a una meta sale un mensaje de ánimo. Al llegar al final, confeti y fuegos artificiales que se paran solos y se pueden cerrar.

## Ajustes

Una sola página, sin apartados ✅. Cada parte aparece cuando exista su función: faltan el aspecto, los botones del perfil y la contraseña 🕓. De arriba abajo:

| Bloque | Contenido |
|---|---|
| **Perfil** | Mascota o inicial, nombre y correo. Botones: Elegir mascota y Editar |
| **Aspecto** | Interruptor de modo oscuro. El cambio es inmediato y se recuerda, también en el login |
| **Dinero y seguridad** | Saldos de partida, contraseña, código de recuperación y copias de seguridad, cada uno con su botón |
| **Sesión** | Cerrar sesión, con el texto en color Mal |

- No tiene botón principal: nada aquí es urgente.
- Al elegir mascota se ven las cinco cabezas y la opción de volver a la inicial.
- Para cambiar el correo o la contraseña se pide antes la contraseña actual.

## Cuadros y login

- Todos los cuadros tienen el mismo aspecto: título, campos, ayuda corta y los botones abajo a la derecha.
- Los avisos de la app siguen el tema, en lugar de usar los cuadros estándar de Windows ✅.
- **Intro** guarda y **Escape** cancela. En las preguntas que borran o sustituyen datos, Intro cancela.
- El login usa una tarjeta centrada sobre el fondo, con el nombre de la app. El error de cada campo sale debajo de él, y el de entrar, debajo de los dos campos, sin abrir otra ventana ✅. Debajo, como botón de texto, «He olvidado mi correo o mi contraseña» ✅.
- **Recuperar la cuenta** (ya funciona con el aspecto actual): dos pasos en el mismo cuadro. Primero el código. Si es correcto, el correo y los campos de la contraseña nueva.
- **Inicio de mes** (fase 5): tres pasos cortos, uno por pantalla: ingreso, parte a ahorros y recordatorio de la inversión.
- **Tu código de recuperación** (ya funciona con el aspecto actual): el código en grande, con Copiar debajo, y tres avisos cortos. Botones: Ya lo he guardado y Más tarde. Aquí Intro no confirma, para que nadie acepte sin leer. Para crear otro, antes se pide la contraseña actual en un cuadro aparte.
- **Copias de seguridad** (ya funciona con el aspecto actual): dos botones, hacer una copia y recuperarla. Recuperar avisa de que sustituye los datos actuales y guarda antes una copia de ellos.

## Tamaño

Ventana de 1120 × 720 al abrir, y de 1020 × 640 como mínimo. Todo debe caber en el tamaño mínimo.

# Cómo es la app ahora ✅

Hasta que se termine el nuevo diseño:

- Barra lateral con Mi mes, Ahorros y, abajo, Ajustes.
- Ajustes, con el perfil, los saldos de partida, el código de recuperación, las copias de seguridad y cerrar sesión.
- Mi mes, con Resumen, Movimientos y Presupuestos, como se describe arriba. Faltan los gráficos.
- Ahorros, con el total ahorrado y lo aportado este mes.
- Colores del tema Ciruela, todavía sin modo oscuro.
- Las listas desplegables y la fecha aún tienen el aspecto de Windows.
