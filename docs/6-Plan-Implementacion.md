# 6. Plan de implementación: en qué orden se hace

> **En una frase:** una fase cada vez, y no se pasa a la siguiente hasta revisar la anterior.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · [TRD](2-TRD.md) · [UI/UX](3-UI-UX.md) · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · **Plan**

**Estados:** ✅ terminado · 🕓 planeado · 💡 propuesta, sin aprobar

## Resumen

| Fase | Qué aporta | Estado |
|---|---|---|
| 0. Base segura | Copias automáticas, versiones de la base de datos y pruebas | ✅ |
| 1. Dos páginas | Barra lateral, Ingresos y gastos, y Ahorros | ✅ |
| Seguridad | Copias a mano, errores claros y contraseñas más fuertes | ✅ |
| Código de recuperación | Volver a entrar sin el correo o la contraseña | ✅ |
| Nuevo diseño | Mi mes, Ahorros, Ajustes y modo oscuro | 🕓 **En curso** |
| Escalado y accesibilidad | Nítida al 125 % y 150 %, teclado y lector de pantalla | 🕓 |
| Presupuestos y semáforo | Dinero sin asignar, gastos fijos y categorías sin repetir | 🕓 |
| 2. Gráficos | Ingresos y gastos, y gastos por categoría | 🕓 |
| 3. Ahorros e intereses | Intereses, aportaciones y retiradas | 🕓 |
| 4. Inversiones | Aportación mensual y valor actual | 🕓 |
| 5. Inicio de mes | Asistente guiado | 🕓 |
| 6. Mascota y recorrido | Icono nuevo, metas y celebraciones | 🕓 |
| 7. Cierre | Licencia, manual y versión 2.0.0 | 🕓 |

**Qué depende de qué:** la fase 4 necesita la 3, porque la inversión sale de los ahorros. La 5 necesita la 3 y la 4. La 6 necesita la 3 y la 4, porque el recorrido usa el saldo de ahorros. El nuevo diseño va antes de la fase 2 para no dibujar los gráficos dos veces. El escalado va después del nuevo diseño y antes de las demás, porque cada pantalla nueva aumenta el trabajo.

## Cómo se trabaja en cada fase

1. Se explica qué se va a hacer, dividido en cambios pequeños, y se aprueba. Las pantallas que aún no existen se [dibujan antes](3-UI-UX.md#cómo-se-diseña-una-pantalla-nueva).
2. Se programa cada cambio en la rama `version-2`, con sus pruebas.
3. Se prueba con copias o datos inventados, nunca con los datos reales.
4. Se guarda en GitHub con su propio commit antes de empezar el siguiente. La app debe funcionar en cada commit.
5. Al terminar la fase, se revisa todo en una versión de prueba.

**Una fase está terminada cuando** la app compila sin errores, pasan todas las pruebas, los datos antiguos siguen cuadrando, se ha revisado a mano y estos documentos están al día.

## Seguridad ✅

Terminada, sin cambios en las tablas. El detalle de cada punto está en el [TRD](2-TRD.md#seguridad).

- Botones para hacer y recuperar una copia de seguridad, con pruebas de que la recuperación funciona.
- Mensajes de error claros y captura general, para que la app no se cierre de golpe.
- Validación de los datos también al guardar, incluida la categoría del usuario.
- Espera tras 5 contraseñas incorrectas.
- Contraseñas con 600.000 iteraciones, actualizando las existentes al entrar.
- Registro local de errores, sin importes ni datos personales.
- Paquetes de pruebas actualizados y archivo de Dependabot. Los avisos empiezan cuando el archivo llegue a `master`, en la fase 7.

Los botones de copia están en un cuadro propio, que se abre desde la página Ajustes.

El bloqueo por inactividad y el cifrado del archivo quedan fuera por ahora.

## Código de recuperación ✅

Para quien olvide su correo o su contraseña. La app funciona sin internet, así que no puede enviar un correo. Se ha hecho en tres cambios:

1. ✅ **Guardarlo.** Código al azar, guardado protegido, con cambio en la base de datos y copia previa.
2. ✅ **Mostrarlo.** Una sola vez, al crear la cuenta. Las cuentas que ya existen lo reciben la próxima vez que entren. Se guarda cuando el usuario confirma que lo ha apuntado; si lo deja para más tarde, la próxima vez sale otro. La app pide guardarlo fuera del ordenador y avisa de que, sin la contraseña y sin el código, la cuenta no se puede recuperar.
3. ✅ **Usarlo.** Botón «He olvidado mi correo o mi contraseña» en el login: con el código se ve el correo y se pone una contraseña nueva. El código queda gastado y la app da otro. Comparte la espera tras 5 fallos. Desde dentro se puede crear otro código con la contraseña actual. Además, entrar en una cuenta ya no borra los fallos de las demás.

Recuperar una copia de seguridad antigua recupera también la contraseña y el código que había entonces.

## Nuevo diseño

El aspecto está definido en la [guía de estilo](3-UI-UX.md). Se hace en cinco pasos, y cada uno se revisa por separado:

1. **Colores y piezas.** `UI\Theme.cs` con los dos temas, y todas las pantallas sin colores escritos a mano ✅. Botones, tarjetas, campos de texto y tablas nuevos ✅. Avisos propios y errores debajo de cada campo ✅. Listas, fecha y calendario ✅.
2. **Mi mes, Ahorros y Ajustes.** Mi mes, con tarjeta destacada, resumen con presupuestos y selector de apartados ✅. Ahorros, con su tarjeta destacada ✅. Ajustes empieza con los saldos de partida, el código de recuperación, las copias de seguridad y cerrar sesión ✅. No se pierde ninguna función actual.
3. **Retoques.** Antes del modo oscuro, para no adaptar estas piezas dos veces:
   - Barra lateral con iconos y la página abierta más discreta ✅.
   - Mi mes con la barra de consumo, el botón **Este mes**, el total de la cuenta mejor explicado y la tabla sin la columna Tipo ✅.
   - Formularios que empiezan por el importe y dicen cuánto quedaría ✅.
4. **Modo oscuro.** Adaptación de las piezas que Windows dibuja en claro, hecha antes que los retoques ✅, interruptor en Ajustes y tema recordado. Bloques Apariencia y Acerca de.
5. **Perfil.** Cambiar el nombre, el correo y la contraseña, y elegir mascota. Bloque Seguridad y datos.

Los pasos 4 y 5 cambian la base de datos, cada uno con su copia previa: uno guarda el tema y el otro, la mascota elegida.

**Pruebas:** que los dos temas tengan todos los colores, que cumplan el contraste mínimo, que lo que quedaría después de un gasto esté bien calculado también al editarlo o al cambiar de mes, que el tema se recuerde, que no se cambie el correo ni la contraseña sin la contraseña actual, que no se repita un correo y que una mascota desconocida se rechace al guardar y no dé error al abrir. A mano: todas las pantallas y cuadros en los dos temas, con la ventana al tamaño mínimo.

## Escalado y accesibilidad

- Declarar que la app admite el escalado de Windows, para que no se vea borrosa.
- Hacer que las medidas escritas en píxeles crezcan con la pantalla.
- Ajustar la ventana inicial si no cabe en la pantalla.
- Repasar el orden del teclado y lo que lee el Narrador de Windows, incluidos los errores de los campos.
- **Pruebas:** todas las pantallas y cuadros al 100 %, 125 % y 150 %, en los dos temas, con importes largos. Los clics, el teclado y el Narrador se revisan a mano.

## Presupuestos y semáforo

Las reglas están en el [PRD](1-PRD.md#reglas-del-dinero).

- En Presupuestos, el dinero para gastar, el presupuestado y el que queda sin asignar, con un aviso si se presupuesta de más.
- Marcar un presupuesto como gasto fijo. Cambia la base de datos, con copia previa.
- Mostrar los gastos sin presupuesto, y que el semáforo nunca contradiga al disponible del mes.
- Reconocer como la misma una categoría escrita con otras tildes, mayúsculas o espacios. Unir las que ya estén repetidas queda para después de la versión 2.
- **Pruebas:** un alquiler pagado el día 1, gastos solo sin presupuesto, mes sin ingresos, presupuestos por encima del dinero disponible y totales idénticos tras la migración.

## Fase 2: gráficos

- Añadir la referencia `System.Windows.Forms.DataVisualization`.
- **Gráfico 1:** ingresos y gastos de los 6 meses que terminan en el mes elegido.
- **Gráfico 2:** gastos por categoría del mes elegido, de mayor a menor.
- Ingresos en color Bien y gastos en color Mal, en los dos temas. El gráfico 1 va en el Resumen de Mi mes, a la derecha de los presupuestos y más estrecho.
- Dos o tres importes redondos de referencia, para entender la altura de las barras.
- Mensaje cuando no haya datos.
- **Pruebas:** meses sin datos y movimientos eliminados, que no deben contar.

## Fase 3: ahorros e intereses

**Antes de programar**
- Boceto de Cuenta de ahorro. Es la primera pantalla que se prueba en Figma. Después se decide si se usa también en las fases 4, 5 y 6.
- Decidir si se puede pasar a ahorros lo que sobró de un mes anterior y cómo se cuenta. Con la fórmula prevista, esa aportación restaría del disponible del mes en que se hace, que no es donde sobró.

**Cálculo** (`Logic\SavingsInterest.cs`, sin base de datos ni pantallas)
- Interés del día = saldo del día × tipo anual ÷ 365. Una aportación cuenta desde su mismo día.
- Al cerrar el mes: sumar los días, redondear el bruto, calcular la retención y restarla.
- Aplicar el tipo vigente en cada día, y otro tipo distinto a la parte del saldo que supere el límite.
- Fechar el abono el día 1 del mes siguiente. Calcular los meses pendientes sin duplicar ninguno.
- El tipo, la retención y el límite se pueden cambiar. Un abono se puede corregir a mano.

**Reglas**
- No se puede retirar más de lo ahorrado.
- Una retirada suma a la cuenta y al disponible, pero no es un ingreso en el gráfico.

**Datos:** convertir las aportaciones actuales en movimientos de ahorro. Ver [Backend Schema](5-Backend-Schema.md#fase-3-ahorros).

**Pruebas:** un mes con saldo constante, un mes con una aportación a mitad, cambio de tipo, saldo por encima del límite, varios meses pendientes y totales idénticos tras la migración.

## Fase 4: inversiones

- Plan mensual con importe y día elegidos por el usuario, que se puede editar o pausar.
- La aportación se apunta sola al abrir la app, también con retraso, y una sola vez por mes.
- El usuario puede saltarla un mes concreto.
- Si no hay ahorros suficientes, se avisa y no se apunta.
- Reduce el saldo que genera intereses desde su fecha.
- Valor actual anotado a mano, con la ganancia o pérdida calculada.
- Aportación puntual, aparte del plan.
- Se ven la fecha en que se anotó el último valor y la próxima aportación, separada de las ya apuntadas. Las que apunta la app se marcan como automáticas y se pueden corregir.
- **Pruebas:** retrasos, meses saltados, ahorros insuficientes y que no se duplique.

## Fase 5: inicio de mes

- Asistente nuevo, `UI\MonthStartWizard.cs`, que sustituye el modo especial de `TransactionDialog`.
- Aparece si el mes no tiene **ingreso principal**. Hoy basta con cualquier ingreso para que no aparezca.
- Pasos: ingreso, parte a ahorros y recordatorio de la inversión.
- Se mantiene la opción de omitir el mes.
- Como máximo un cuadro cada vez que se entra, y las felicitaciones pendientes, juntas en uno.
- 💡 Ofrecer pasar a ahorros lo que sobró el mes anterior, según lo decidido en la fase 3.

## Fase 6: mascota y recorrido

**Mascota e icono**
- Las imágenes de las cinco mascotas ya están elegidas: cuerpo entero para el recorrido y cabeza para el perfil y el icono. Las cabezas se añaden en Nuevo diseño y los cuerpos, en esta fase.
- El recorrido usa la mascota elegida en Ajustes o, si no hay ninguna, el yorky.
- El yorky es el icono de la app y sustituye al actual. 💡 Antes de hacerlo se comparará con un símbolo sencillo a 16, 24 y 32 píxeles, y se decidirá.

**Fórmula de las metas** (`Logic`, con pruebas)
1. Si el objetivo es de 1.000 € o menos, la única meta es el objetivo.
2. Si es mayor, la primera meta es 1.000 €.
3. El salto es (objetivo − 1.000) ÷ 9, redondeado hacia arriba a múltiplos de 250. Mínimo, 250 €.
4. Se suman saltos mientras no se llegue al objetivo, que siempre es la última meta.
5. Si la penúltima meta queda a menos de medio salto del objetivo, se quita.

| Objetivo | Metas | Salto |
|---|---|---|
| 600 € | 1 | |
| 5.000 € | 9 | 500 € |
| 10.000 € | 10 | 1.000 € |
| 25.000 € | 10 | 2.750 € |

Nunca hay más de 10 metas.

**Recorrido**
- En el Resumen de Ahorros, dibujado sin librerías añadidas.
- 💡 Antes de dibujarlo se decidirá entre el zigzag y un camino que sube por etapas. La fórmula de las metas no cambia.
- El primer tramo va de 0 € a la primera meta. En cada tramo, la mascota avanza en proporción a lo ahorrado.
- Solo cuentan los ahorros, no lo invertido.

**Celebraciones**
- Cada meta se celebra una sola vez. Si baja el saldo, la mascota retrocede, pero la meta sigue conseguida.
- Al fijar o cambiar el objetivo, las metas ya superadas quedan conseguidas sin mensaje.
- Si se superan varias a la vez, hay una sola celebración conjunta.

## Fase 7: cierre

1. Elegir la licencia y añadirla.
2. Poner la versión 2.0.0.
3. Actualizar el README y enlazar estos documentos.
4. Actualizar el manual de usuario.
5. Hacer una revisión de seguridad final.
6. Crear el zip sin datos y probarlo en otra carpeta.
7. Probar la actualización con una copia de datos existentes.
8. Unir `version-2` a `master` y publicar la versión `v2.0.0`.

## Después de la versión 2 💡

- Versión para móvil.
- Exportar informes a Excel.
- Buscar y filtrar movimientos por fechas.
