# 2. TRD: cómo está hecha por dentro

> **En una frase:** un programa de Windows en C#, dividido en tres capas (pantallas, reglas y datos), que guarda todo en un único archivo.

Última actualización: 2026-12-27 · Documentos: [PRD](1-PRD.md) · **TRD** · [UI/UX](3-UI-UX.md) · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

**Estados:** ✅ funciona · 🕓 planeado · 💡 propuesta o idea, sin aprobar

## Las tres capas

```mermaid
flowchart TD
    UI["Pantallas (UI)<br/>Lo que se ve y se pulsa"]
    LOGIC["Reglas (Logic y Security)<br/>Semáforo, dinero, contraseñas"]
    DATA["Datos (Data)<br/>La única parte que usa la base de datos"]
    DB[("datos/gestor.db")]
    UI --> LOGIC
    UI --> DATA
    DATA --> DB
```

- Las **pantallas** piden y muestran datos. No contienen consultas SQL.
- Las **reglas** calculan. No saben nada de pantallas ni de la base de datos.
- Los **datos** leen y escriben. Todo el SQL está en `Repository.cs`, `Migrations.cs` y `schema.sql`.

Hoy parte de los cálculos sigue en las consultas y en las páginas. **Los cálculos nuevos van en `Logic`**, con pruebas. Así se pueden comprobar solos y reutilizar en otra versión de la app.

## Tecnología

| Pieza | Elección | Motivo |
|---|---|---|
| Lenguaje | C# 7.3 | El que admite el proyecto actual |
| Plataforma | .NET Framework 4.7.2 | Viene con Windows 10 y 11 actualizados: no hay que instalar nada |
| Pantallas | Windows Forms, creadas por código | Sencillo y sin archivos de diseñador |
| Base de datos | SQLite (`System.Data.SQLite.Core` 1.0.119) | Un solo archivo, sin servidor |
| Pruebas | MSTest 4.5.3 | Se integra con Visual Studio |
| Gráficos 🕓 | `System.Windows.Forms.DataVisualization` | Incluido en .NET Framework |

## Dónde está cada cosa

| Archivo | Qué hace |
|---|---|
| `Program.cs` | Arranca, prepara los datos y repite: login → ventana → cerrar sesión |
| **Data** | |
| `AppLog.cs` | Registro local de errores, sin datos personales |
| `Backups.cs` | Hace, comprueba y recupera copias de seguridad |
| `Db.cs` | Localiza, abre o crea la base de datos |
| `ErrorMessages.cs` | Convierte los errores en avisos sencillos |
| `Migrations.cs` | Actualiza la base de datos por versiones, con copia previa |
| `Models.cs` | Usuario, categoría, movimiento y presupuesto |
| `Repository.cs` | Todas las consultas |
| **Logic** | |
| `Dates.cs` | Lee las fechas escritas y dice con qué día empieza la hoja del calendario |
| `Indicator.cs` | Semáforo, parte gastada del mes y lo que quedaría tras un gasto (`Indicator`), y formato del dinero (`Money`) |
| `Validation.cs` | Reglas que cumplen los datos antes de guardarse, y `UserException`, el error con mensaje para el usuario |
| **Security** | |
| `LoginThrottle.cs` | Espera tras varias contraseñas o códigos incorrectos |
| `PasswordHasher.cs` | Protección de contraseñas |
| `RecoveryCode.cs` | Crea y lee los códigos de recuperación |
| **UI** | |
| `LoginForm.cs` | Entrar y crear cuenta |
| `MainForm.cs` | Marco: barra lateral y avisos al abrir |
| `IncomeExpensesPage.cs` | Mi mes: selector de mes, resumen, movimientos, presupuestos y semáforo |
| `SavingsPage.cs` | Ahorros: el total ahorrado y lo aportado este mes |
| `SettingsPage.cs` | Ajustes: perfil, saldos de partida, código de recuperación, copias y cerrar sesión |
| `TransactionDialog.cs` | Añadir y editar movimientos, e ingreso principal |
| `BudgetDialog.cs` | Añadir y editar presupuestos |
| `BalancesDialog.cs` | Saldos de partida |
| `BackupDialog.cs` | Hacer y recuperar copias de seguridad |
| `RecoveryCodeDialog.cs` | Muestra un código de recuperación nuevo |
| `RecoverAccountDialog.cs` | Volver a entrar con el código y poner una contraseña nueva |
| `CurrentPasswordDialog.cs` | Pide la contraseña actual antes de un cambio delicado |
| `AttemptLabel.cs` | Aviso en rojo y cuenta atrás de la espera, comunes a las pantallas que piden contraseña o código |
| `NoticeDialog.cs` | Avisos y preguntas de la app |
| `FormGrid.cs` | Filas de campos de los cuadros, con su error debajo |
| `CelebrationForm.cs` | Felicitación por mes cumplido |
| `DropList.cs` | Lista desplegable con los colores de la app |
| `DateBox.cs` | Campo de fecha y su calendario |
| `WindowsTheme.cs` | Pide a Windows que oscurezca las barras de título y de desplazamiento |
| `Pieces.cs` | Piezas dibujadas por la app: botón, contorno de campo, tarjeta, barra de progreso, opción de la barra lateral, selector de apartados, frase con importe de la tarjeta destacada, frase para las listas vacías e inicial del perfil |
| `Theme.cs` | Los colores de los dos temas |
| `Ui.cs` | Letras, cuadros, botones, tablas y formas de abrir un aviso |
| **database** | |
| `schema.sql` | Tablas de la versión 1. No se modifica |
| `GestionFinanciera2.sql` | Prototipo antiguo de SQL Server, solo histórico |

## Normas técnicas

**Dinero**
- En el código se usa siempre `decimal`. En la base de datos se guarda como `REAL`. No se cambia a céntimos enteros en la versión 2: los importes ya cuadran, porque se redondean al leerlos, y obligaría a rehacer todas las tablas. Se volverá a mirar si algún día se importan movimientos del banco.
- Lo que escribe el usuario y lo que se lee de la base de datos se redondea a 2 decimales, con el 5 hacia arriba (`MidpointRounding.AwayFromZero`).
- El importe máximo es 99.999.999,99 €.
- Al escribir un importe, la coma separa los decimales. Los puntos separan miles si delante hay de una a tres cifras, sin empezar por 0, y detrás grupos de tres: `1.200` son mil doscientos. Si no, un punto solo separa decimales: `55.5` son 55,50, y `0.500`, 0,50. Cualquier otra mezcla de puntos y comas se rechaza, como `1,200.50` o `1.200.00`.

**Fechas:** se guardan como texto `aaaa-mm-dd`. Al escribirlas va primero el día, separado por `/`, `-` o `.`, o todo seguido: `27122026`. Un año de dos cifras es de este siglo.

**Consultas**
- Los valores van siempre como parámetros, nunca pegados al texto del SQL.
- Las consultas de datos personales filtran por usuario.
- Todo lo que se guarda pasa antes por `Validation`, aunque la pantalla ya lo haya comprobado.

**Errores**
- Los errores previstos usan `UserException`, con un mensaje escrito para el usuario.
- Los demás pasan por `Ui.Guard`, que los apunta en el registro y muestra un aviso sin detalles técnicos.
- Lo que hay que corregir en un campo se explica debajo de él con `FormGrid.ShowError`.
- Los avisos y preguntas se abren con `Ui.Inform`, `Ui.Warn` y `Ui.Confirm`. El cuadro de Windows solo queda como último recurso, si el propio falla.
- Nunca se apuntan en el registro datos escritos por el usuario.

**Base de datos**
- `schema.sql` no se toca. Cada cambio es una migración nueva en `Migrations.cs`, con su prueba.
- Cada migración se aplica entera o no se aplica.
- Antes de actualizar una base existente se guarda una copia en `datos/copias`.
- La app no abre datos creados con una versión más nueva.

**Colores y temas**
- `UI\Theme.cs` guarda los colores de los dos temas, con las mismas piezas que la [guía de estilo](3-UI-UX.md#colores) ✅. Las pantallas los piden por su nombre a `Theme.Current` y nunca escriben un código de color. Las reglas de `Logic` no saben de colores.
- De momento siempre se usa Ciruela.
- El cambio de tema se aplicará sin reiniciar 🕓.
- Lo que Windows dibuja en claro ya sigue el tema ✅:
  - Las listas son las de Windows, con su teclado y su lector de pantalla, pero las dibuja la app. Solo el borde fino de la lista abierta es de Windows.
  - La fecha y su calendario son piezas propias, porque los de Windows no admiten colores.
  - Las barras de título y de desplazamiento usan la versión oscura de Windows. Las de desplazamiento son grises, no azuladas. El color exacto de la barra de título necesita Windows 11.
  - Siguen con el aspecto de Windows el menú del botón derecho en los campos y las ventanas para elegir un archivo.

**Escalado de Windows** 🕓
- Hoy la app no declara que admite el escalado. Al 125 % o 150 %, Windows la amplía como una imagen y se ve borrosa.
- Hay que declararlo y hacer que las medidas escritas en píxeles crezcan con la pantalla. Las piezas nuevas no deben añadir medidas que no se puedan ampliar.
- Se comprueba al 100 %, 125 % y 150 %.

**Iconos:** los de la letra `Segoe MDL2 Assets`, que viene con Windows 10 y 11. No hace falta añadir imágenes. Los usan las listas, la fecha, el calendario y la barra lateral ✅.

**Mascotas** 🕓
- Las imágenes van dentro del programa, reducidas para que no ocupe de más. No se aceptan imágenes del usuario.
- La base de datos guarda solo el nombre interno de la mascota elegida, no la imagen.
- Si no hay ninguna elegida, o la guardada no existe en esa versión de la app, se muestra la inicial del nombre.
- Todas están en una única lista. Añadir una consiste en añadir sus imágenes y apuntarla ahí.

**Código**
- El proyecto es de estilo antiguo: cada `.cs` nuevo se añade a mano en `GestorFinancieroApp.csproj`.
- `Db.Initialize(carpeta)` permite probar con datos aparte de los reales.

## Seguridad

| Tema | Cómo funciona |
|---|---|
| Contraseñas | PBKDF2-SHA256, 600.000 iteraciones y una sal distinta por usuario. Las guardadas con menos iteraciones se renuevan al entrar, sin cambiar la contraseña |
| Intentos fallidos | Tras 5 fallos hay que esperar 30 segundos. Cada fallo posterior dobla la espera, hasta 15 minutos. El contador es el mismo para el login, el código de recuperación y la contraseña actual, y suma los fallos de todas las cuentas. Acertar solo borra los de ese correo o código, para que nadie ponga el contador a cero entrando en su cuenta. Se olvidan todos tras tres horas sin fallos nuevos |
| Mensaje al fallar el login | No revela si el correo existe, y tarda lo mismo en los dos casos |
| Código de recuperación | 20 caracteres al azar. Los 4 primeros dicen de qué cuenta es y se guardan legibles. Los otros 16 son el secreto (80 bits) y se guardan protegidos como la contraseña. Así se comprueba una sola cuenta, sin necesitar el correo. Solo vale desde que el usuario confirma que lo ha apuntado, si la contraseña no ha cambiado mientras tanto. Al copiarlo se pide a Windows que no lo deje en el historial del portapapeles |
| Usar el código | La contraseña nueva se guarda y el código se gasta en la misma orden, así que no queda a medias ni sirve dos veces. El aviso es el mismo si no existe, está mal o ya se ha gastado. Si le faltan caracteres, se avisa de eso y no cuenta como intento |
| Crear otro código | Exige la contraseña actual, también al guardarlo, y anula el anterior |
| Inyección SQL | Consultas con parámetros |
| Validación de datos | En las pantallas y otra vez en `Repository`, antes de guardar: importes, fechas, textos, correo y tipo |
| Separación entre cuentas | Las consultas filtran por usuario. Al guardar se comprueba que la categoría y el movimiento son suyos |
| Errores | Aviso claro, sin texto técnico. Una captura general evita que la app se cierre de golpe |
| Registro | `datos/registro.log`: fecha, tipo de error y parte del programa. Sin importes, nombres, correos, rutas ni el texto original del error. Máximo 256 KB, más el archivo anterior |
| Copias a mano | Se comprueban al crearlas y al recuperarlas. Recuperar trabaja sobre un duplicado, guarda antes los datos actuales y, si falla, deja lo que había |
| Datos dañados | Si `gestor.db` no se puede abrir, la app ofrece recuperar una copia |
| Dependencias | Avisos con Dependabot cuando `.github/dependabot.yml` llegue a `master`, la rama que lee GitHub |
| Cambiar el correo o la contraseña desde dentro 🕓 | Se hará en Nuevo diseño, pidiendo antes la contraseña actual |

**Límites de estas medidas**
- La espera por intentos fallidos vive en memoria: cerrar y abrir la app la reinicia, y abrirla dos veces da dos contadores. Frena a quien prueba a mano, no a quien tenga el archivo.
- Las copias no van cifradas. Quien tenga el archivo puede leerlo y también cambiarlo, por ejemplo para poner su propia contraseña o su propio código de recuperación. No conviene recuperar una copia que haya pasado por otras manos.
- Las copias automáticas y las que se hacen al recuperar se acumulan en `datos/copias`. Se pueden borrar a mano.
- Al crear una cuenta, la app dice si ese correo ya tiene una. Al entrar no lo dice.

**Un límite que conviene conocer:** la contraseña protege la entrada a la app, no el archivo. Quien pueda copiar `gestor.db` puede leer su contenido con otro programa. La protección recomendada es la del sistema: cuenta de Windows con contraseña y cifrado de disco. Cifrar el archivo dentro de la app queda descartado por ahora, porque complicaría llevarla a otro ordenador o supondría perder los datos al olvidar la contraseña.

La app no se conecta a internet, así que no necesita cifrado de comunicaciones.

## Pruebas

Hay 285 pruebas automáticas. Cubren:

- Migraciones: base nueva, base existente, fallo a mitad, versión más nueva y segundo arranque.
- Semáforo, con palabras y con el orden del resumen, y mes cumplido.
- Colores: los dos temas completos y con el contraste mínimo de la guía de estilo.
- Piezas: botones, contornos, campos que se ocultan, errores debajo del campo, avisos, barra de progreso, opción de la barra lateral, orden del tabulador del login y alineación de los botones en el login y en los cuadros con campos.
- Formularios: título, orden de los campos con el cursor en el importe, y lo que quedaría en el mes al escribir un gasto, al editarlo y al cambiar la fecha.
- Navegación: la barra lateral abre una sola página, y Ajustes muestra el perfil y cierra la sesión.
- Mi mes: un solo botón principal, Editar y Eliminar solo con una fila elegida, frase cuando no hay datos, importes grandes sin cortar, barra de consumo solo si había dinero para gastar y siempre del mismo color, teclas Intro y Supr, y fila elegida y foco después de cada cambio.
- Ahorros: el total y lo aportado este mes, frase cuando no hay ahorros, apuntar desde ella un ingreso e importes grandes sin cortar.
- Lectura de importes escritos por el usuario, con miles y decimales.
- Lectura de fechas escritas, calendario con el teclado y el ratón, y listas sin partes claras en el modo oscuro.
- Contraseñas: comprobación, renovación de las antiguas y datos manipulados.
- Código de recuperación: formato, código incorrecto, guardado protegido y actualización de datos anteriores.
- Recuperar la cuenta: cambia la contraseña, conserva los datos y gasta el código. Crear otro sin la contraseña actual se rechaza.
- Espera tras varios fallos, también cambiando de cuenta.
- Validación al guardar y separación entre cuentas.
- Copias: hacer, recuperar, deshacer, y rechazo de archivos dañados, ajenos, manipulados o de una versión más nueva.
- Avisos y registro sin datos personales.
- Un ejemplo completo de saldos.

**Lo que no cubren:** los clics en las pantallas. Se revisan a mano al terminar cada fase.

Cada fase nueva añade pruebas de sus cálculos y de su migración. Los datos de prueba son siempre inventados.

## Compilar y publicar

1. Abrir `GestorFinanciero.sln` con Visual Studio 2022 y pulsar F5.
2. Para publicar, compilar en modo *Release*.
3. El zip lleva `GestorFinancieroApp.exe`, su `.config`, `System.Data.SQLite.dll` y las carpetas `x64` y `x86`. **Nunca lleva la carpeta `datos`.**

## Si algún día hay versión móvil 💡

Windows Forms solo funciona en Windows, así que habría que rehacer las pantallas.

- **.NET MAUI (C#):** permitiría aprovechar las reglas y parte de la capa de datos. La librería de SQLite tendría que cambiarse por una compatible con móviles.
- **Kotlin:** obligaría a reescribirlo todo y solo serviría para Android.

Tener los mismos datos a la vez en el ordenador y en el móvil necesitaría un servidor, que sería otro proyecto. Lo sencillo es exportar e importar un archivo.
