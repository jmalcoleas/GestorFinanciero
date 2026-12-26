# 2. TRD: cómo está hecha por dentro

> **En una frase:** un programa de Windows en C#, dividido en tres capas (pantallas, reglas y datos), que guarda todo en un único archivo.

Última actualización: 2026-12-26 · Documentos: [PRD](1-PRD.md) · **TRD** · [UI/UX](3-UI-UX.md) · [AppFlow](4-AppFlow.md) · [Backend Schema](5-Backend-Schema.md) · [Plan](6-Plan-Implementacion.md)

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
| Pruebas | MSTest 3.6.3 | Se integra con Visual Studio |
| Gráficos 🕓 | `System.Windows.Forms.DataVisualization` | Incluido en .NET Framework |

## Dónde está cada cosa

| Archivo | Qué hace |
|---|---|
| `Program.cs` | Arranca, prepara los datos y repite: login → ventana → cerrar sesión |
| **Data** | |
| `Db.cs` | Localiza, abre o crea la base de datos |
| `Migrations.cs` | Actualiza la base de datos por versiones, con copia previa |
| `Models.cs` | Usuario, categoría, movimiento y presupuesto |
| `Repository.cs` | Todas las consultas |
| **Logic** | |
| `Indicator.cs` | Semáforo (`Indicator`) y formato del dinero (`Money`) |
| **Security** | |
| `PasswordHasher.cs` | Protección de contraseñas |
| **UI** | |
| `LoginForm.cs` | Entrar y crear cuenta |
| `MainForm.cs` | Marco: barra lateral, selector de mes y avisos al abrir |
| `IncomeExpensesPage.cs` | Tarjetas, movimientos, presupuestos y semáforo |
| `SavingsPage.cs` | Tarjetas de ahorro y dos pestañas provisionales |
| `TransactionDialog.cs` | Añadir y editar movimientos, e ingreso principal |
| `BudgetDialog.cs` | Añadir y editar presupuestos |
| `BalancesDialog.cs` | Saldos de partida |
| `CelebrationForm.cs` | Felicitación por mes cumplido |
| `Ui.cs` | Colores, botones, tarjetas, tablas y avisos comunes |
| **database** | |
| `schema.sql` | Tablas de la versión 1. No se modifica |
| `GestionFinanciera2.sql` | Prototipo antiguo de SQL Server, solo histórico |

## Normas técnicas

**Dinero**
- En el código se usa siempre `decimal`. En la base de datos se guarda como `REAL`.
- Lo que escribe el usuario y lo que se lee de la base de datos se redondea a 2 decimales, con el 5 hacia arriba (`MidpointRounding.AwayFromZero`).
- El importe máximo es 99.999.999,99 €.

**Fechas:** se guardan como texto `aaaa-mm-dd`.

**Consultas**
- Los valores van siempre como parámetros, nunca pegados al texto del SQL.
- Las consultas de datos personales filtran por usuario.

**Base de datos**
- `schema.sql` no se toca. Cada cambio es una migración nueva en `Migrations.cs`, con su prueba.
- Cada migración se aplica entera o no se aplica.
- Antes de actualizar una base existente se guarda una copia en `datos/copias`.
- La app no abre datos creados con una versión más nueva.

**Colores y temas** 🕓
- Un archivo nuevo, `UI\Theme.cs`, guarda los colores de los dos temas con los nombres de la [guía de estilo](3-UI-UX.md#colores). Las pantallas los piden por su nombre.
- El cambio de tema se aplica sin reiniciar.
- Windows dibuja en claro algunas piezas: barra de título, barras de desplazamiento, listas desplegables, calendario y avisos. Hay que adaptarlas o sustituirlas por piezas propias. Es la parte más delicada del modo oscuro.

**Foto de perfil** 🕓
- Se guarda una copia reducida dentro de la base de datos, no la ruta del archivo. Así no se pierde al mover la app o borrar la original.
- Solo se aceptan imágenes JPG y PNG, con un límite de tamaño. Si el archivo no es una imagen válida, se avisa y no se guarda.
- Al guardar la copia se quitan los datos ocultos de la foto, como la ubicación.

**Código**
- El proyecto es de estilo antiguo: cada `.cs` nuevo se añade a mano en `GestorFinancieroApp.csproj`.
- `Db.Initialize(carpeta)` permite probar con datos aparte de los reales.

## Seguridad

| Tema | Hoy | Fase Seguridad 🕓 |
|---|---|---|
| Contraseñas | ✅ PBKDF2-SHA256, 100.000 iteraciones y una sal distinta por usuario | Subir a 600.000, actualizando las existentes al entrar |
| Inyección SQL | ✅ Consultas con parámetros | |
| Mensaje al fallar el login | ✅ No revela si el correo existe | |
| Intentos de login | Sin límite | Espera tras 5 fallos |
| Validación de datos | En las pantallas y, en parte, en la base de datos | También en `Repository` |
| Categoría de cada movimiento | No se comprueba que sea del usuario | Comprobarlo al guardar |
| Errores | Muestran el texto técnico, y uno inesperado puede cerrar la app | Mensaje claro y captura general |
| Registro de errores | No hay | Archivo local, sin importes ni datos personales |
| Copias | Solo antes de actualizar la base de datos | Botones para copiar y restaurar |
| Cambiar el correo o la contraseña | No se puede | Se hará en Nuevo diseño, pidiendo antes la contraseña actual |
| Dependencias | Se revisan a mano | Avisos automáticos con Dependabot |

**Un límite que conviene conocer:** la contraseña protege la entrada a la app, no el archivo. Quien pueda copiar `gestor.db` puede leer su contenido con otro programa. La protección recomendada es la del sistema: cuenta de Windows con contraseña y cifrado de disco. Cifrar el archivo dentro de la app queda descartado por ahora, porque complicaría llevarla a otro ordenador o supondría perder los datos al olvidar la contraseña.

La app no se conecta a internet, así que no necesita cifrado de comunicaciones.

## Pruebas

Hay 20 pruebas automáticas. Cubren:

- Migraciones: base nueva, base existente, fallo a mitad, versión más nueva y segundo arranque.
- Semáforo y mes cumplido.
- Lectura de importes escritos por el usuario.
- Contraseñas.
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
