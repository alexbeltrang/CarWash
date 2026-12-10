# Instalador CarWash x64

Proyecto `CarWash.Installer` integrado en `CarWash.slnx`. Genera el instalador
combinado `Installer/output/CarWash-Setup-x64.exe` por defecto o un ejecutable
separado con solo la API. No ejecuta la instalacion al compilar.

## Generar

Desde la raiz del repositorio, el comando recomendado genera el paquete en
`Installer/output/CarWash-Setup-x64.exe`:

```powershell
dotnet build .\Installer\CarWash.Installer.csproj -c Release
```

Para validar sin reemplazar el paquete existente, indique otra carpeta:

```powershell
$output = Join-Path $env:TEMP 'CarWash-Installer-Validation'
dotnet build .\Installer\CarWash.Installer.csproj -c Release "-p:InstallerOutputDir=$output"
```

Para generar exclusivamente la API y desplegarla en el servidor (el escritorio
se instala por separado en otro equipo):

```powershell
dotnet build .\Installer\CarWash.Installer.csproj -c Release -p:InstallerKind=ApiOnly
```

El resultado es `Installer\output\CarWash-API-Setup-x64.exe`. Para validarlo
sin reemplazar instaladores existentes, combine `-p:InstallerKind=ApiOnly` con
`-p:InstallerOutputDir=<carpeta>`. El modo predeterminado `Combined` conserva
`CarWash-Setup-x64.exe`.

En Visual Studio para Windows, seleccionar Release/x64 y compilar
`CarWash.Installer`. Debug compila el proyecto pero no genera el paquete.
Tambien se puede ejecutar directamente el script:

```powershell
.\Installer\build.ps1
```

El equipo generador requiere Visual Studio/MSBuild con desarrollo de escritorio
.NET y developer pack .NET Framework4.8.1, SDK .NET9 o posterior e Inno Setup6.
Los repositorios CarWash, CarWashApi y CarWash.Mobile deben ser hermanos.
La primera generacion combinada descarga los redistribuibles oficiales Microsoft
en cache y verifica Authenticode. Generaciones posteriores reutilizan esas
descargas. La variante API-only no compila ni incluye el escritorio y no descarga
ni empaqueta .NET Framework4.8.1 o Visual C++ x64; genera el esquema y publica
la API y el sembrador autocontenidos.
No versionar staging, cache ni output. El paquete no esta firmado con certificado
de la empresa; Windows puede mostrar editor desconocido hasta firmar la entrega.

## Equipo Destino

Windows10 22H2 o Windows11 x64 actualizado. No requiere Visual Studio, SDK,
SQL Server, IIS ni Internet durante la instalacion. Requiere administrador
para registrar las tareas y la regla de firewall. El paquete combinado instala
los prerrequisitos del escritorio; la API-only usa la API autocontenida y no
instala los runtimes exclusivos del escritorio. El cliente se ejecuta como
usuario normal.

Desde la version 1.1.2, al seleccionar el componente de escritorio, el instalador crea accesos en el
escritorio y el menu Inicio. La pantalla final permite iniciar CarWash y muestra
como anclarlo manualmente a la barra de tareas. Windows requiere que el usuario
confirme ese anclaje; el instalador no cambia la politica ni el diseno de la
barra de tareas.

El ejecutable `CarWash-API-Setup-x64.exe` es para este destino y no instala el
cliente de escritorio ni crea accesos directos. La API sigue usando Kestrel,
tareas programadas y el firewall privado existente; IIS no es necesario.

El asistente permite:

- Solo escritorio: indicar URL de una API existente.
- Solo API local: elegir puerto TCP (1-65535; 5197 sugerido), base existente
  compatible o marcar crear base nueva.
- Escritorio y API local: cliente conectado a `localhost` en el puerto elegido.
- Escritorio en otro equipo: indicar en el instalador de escritorio
  `http://<IP-del-servidor>:<puerto-elegido>`.
- Base nueva: subcomponente de API, desmarcado por defecto. Archivo inexistente
  y usuario/contrasena definidos durante instalacion, sin clave predeterminada.
  El usuario inicial se sugiere como `master` y puede editarse; la contrasena
  debe establecerla el administrador.

Desde1.0.3, al seleccionar API siempre se pide usuario/contrasena inicial, igual
que el instalador API original, pero sin su clave fija. Reutiliza el mismo
CarWashSeeder: crea el usuario en base nueva o existente compatible sin usuarios
activos; si ya hay usuarios activos conserva todos y no restablece contrasenas.

Incluye .NET Framework4.8.1 offline para el escritorio, Visual C++ x64,
DLL administradas, SQLite nativo x64, API .NET9 autocontenida y esquema SQLite
vacio generado desde SQL versionado. No distribuye bases de trabajo, usuarios,
SMTP, certificados privados ni configuracion de produccion.

## Datos Y Actualizaciones

La base nueva rechaza sobrescritura, incluso si el archivo aparece despues de
la validacion. Solo crea el administrador solicitado; no inventa empresa,
servicios, tarifas ni configuracion fiscal. Deben configurarse con datos reales.
El archivo local heredado del escritorio nuevo usa
`%LOCALAPPDATA%/CarWash/CarWash.db`, separado de la base del servidor.

API usa una tarea programada CarWashApi como SYSTEM al iniciar Windows y puerto
seleccionado. Ejecuta Kestrel mediante run-api.ps1, no crea sitio ni application
pool en IIS y no se registra como servicio Windows. Se administra en el
Programador de tareas, Biblioteca, CarWashApi.

Al instalar la API, el asistente comprueba que exista un perfil conectado para
la interfaz `Wi-Fi` y ejecuta como administrador:

```powershell
$apiPort = 5197 # Reemplace por el puerto elegido en el asistente.
Set-NetConnectionProfile -InterfaceAlias "Wi-Fi" -NetworkCategory Private
New-NetFirewallRule -DisplayName "CarWash API LAN" -Direction Inbound -Action Allow -Protocol TCP -LocalPort $apiPort -Profile Private -RemoteAddress LocalSubnet
```

La regla permite solo el puerto elegido desde la subred local y en el perfil
Privado; no abre redes publicas. El perfil Wi-Fi permanece como Privado despues
de desinstalar, mientras la regla de firewall CarWash se elimina. Use esta
opcion solo en una red Wi-Fi de confianza. Si la interfaz no se llama `Wi-Fi`
o no tiene un perfil conectado, el asistente informa el error antes de instalar.
Rechaza interferir con una tarea CarWashApi de otra ubicacion o un puerto ocupado.
No habilita redes publicas. Si un prerrequisito pide reinicio, la API iniciara
con Windows despues de reiniciar.

Actualizaciones conservan appsettings y otros ajustes existentes; el usuario
selecciona explicitamente URL y ruta de base. Binding redirects del cliente se
actualizan desde la distribucion compilada. No seleccionar base nueva para
actualizar una instalacion existente. Hacer respaldo de datos antes de actualizar.
Desde1.0.2, desinstalacion elimina permanentemente tarea/regla propias, base API
seleccionada y auxiliares SQLite, configuraciones, logs y datos locales CarWash
de todos los perfiles de usuario. Pide confirmacion con No predeterminado.
Hacer respaldo FUERA de carpetas CarWash, incluidos los respaldos existentes
dentro de AppData/Local/CarWash, porque tambien se borraran. La carpeta de una
base personalizada se conserva si contiene otros archivos; solo se elimina la
base elegida y sus auxiliares. Se rechazan enlaces/uniones y otra tarea/API
activa de otra instalacion para no borrar datos ajenos. El cliente solo no
elimina el servidor externo. .NET/Visual C++ compartidos no se desinstalan.
Los accesos directos, registro de desinstalacion y carpeta final los retira
Inno Setup. Esto no borra el historial/auditoria propios de Windows.
Las tareas propias solo se detienen si estan ejecutandose; una tarea inactiva
se retira sin abortar la limpieza. Si falla la desinstalacion, revise
`uninstall.log` dentro de la carpeta de instalacion antes de reintentar.
Si `installation.json` no contiene la ruta de base, el limpiador la obtiene de
`backup-settings.json` solo cuando pertenece a la misma instalacion; una ruta
ausente o no valida aborta sin borrar datos.
Cambiar componentes no sustituye una desinstalacion previa.

Correo, WhatsApp y servidor de impresion salen deshabilitados/sin credenciales;
requieren configuracion real posterior. Los controladores especificos de la
impresora los proporciona su fabricante; no se incluyen controladores arbitrarios.

## Verificacion

```powershell
.\Installer\test.ps1 -VerifyPayload
```

Para validar el payload generado con `InstallerKind=ApiOnly`:

```powershell
.\Installer\test.ps1 -VerifyPayload -ApiOnly
```

Comprueba selecciones, configuracion conservada, hashes, esquema vacio y
autenticacion de una API temporal con administrador sintetico; no registra tareas,
no envia mensajes ni toca bases reales. La prueba compilada existente de escritorio
verifica SQLite x64 y expansion de la ruta local en un directorio temporal.
Tambien analiza `uninstall.ps1` con el parser de Windows PowerShell antes de probar
la limpieza de instalaciones desechables. La version 1.1.3 corrige el error de
sintaxis que hacia abortar la desinstalacion antes de iniciar la limpieza.
La instalacion, reinicio, actualizacion y desinstalacion completas deben probarse
en una VM Windows limpia. No ejecutar el instalador sobre el servidor operativo
solo para probarlo.

### Correccion 1.0.1

Se separan las variables XML del cliente y JSON de la API para permitir la
configuracion conjunta. La prueba tambien recorre ambos componentes con base
existente/nueva, conserva ajustes y simula tareas/firewall. Ejecutada ademas en
Windows PowerShell5.1, igual que el asistente.
La entrega corregida se genero como CarWash-Setup-x64-1.0.1.exe para no
sobrescribir el instalador anterior abierto; futuras compilaciones conservan
el nombre habitual CarWash-Setup-x64.exe. Cerrar asistentes anteriores antes
de instalar y no seleccionar base nueva si el archivo ya existe.

### Limpieza Completa 1.0.2

Entrega CarWash-Setup-x64-1.0.2.exe. El desinstalador antiguo no cambia
automaticamente: actualizar en la misma ruta con esta version antes de
desinstalar desde Windows. Actualizar conserva datos; desinstalar los borra.
installation.json registra componentes, base validada y directorios creados,
sin credenciales, para limpiar tambien rutas personalizadas y carpetas vacias.
La limpieza falla visiblemente si no puede terminar; no declara exito silencioso.
test.ps1 cubre borrado temporal completo/escritorio solo, archivos SQLite
auxiliares, datos de usuario, carpetas vacias, procesos ya terminados, tarea
externa y junctions; tareas/procesos/firewall completamente simulados.
Validado con Windows PowerShell5.1. No se ha ejecutado borrado real en produccion;
confirmacion UAC y ciclo completo Inno siguen pendientes en una VM limpia.

### Usuario Inicial 1.0.3

Entrega CarWash-Setup-x64-1.0.3.exe. Mismo sembrador y arranque con tarea que el
instalador API anterior; no se cambia a IIS. Probar en Windows PowerShell5.1
base nueva, existente sin usuarios y existente poblada: las dos primeras crean
usuario, la ultima conserva su hash. La API temporal autentica el usuario
creado por configuracion sobre la base existente vacia. No distribuye usuarios
de trabajo ni credenciales predeterminadas. No reiniciar servidores reales
como parte de las pruebas.

## Respaldos Automaticos 1.1.1

Entrega CarWash-Setup-x64-1.1.1.exe. Al seleccionar API, el asistente permite
elegir una carpeta local dedicada; predeterminada `%ProgramData%/CarWashBackups`.
No puede estar dentro de la instalacion, SplashCar o AppData/CarWash, contener
la base/instalacion ni usar enlaces. Una carpeta no vacia requiere el marcador
backup-owner.json de la misma instalacion. Se valida antes de modificar datos.
La carpeta queda protegida para SYSTEM y Administradores y no se elimina al
desinstalar. Elegir otro disco y mantener una copia externa: el destino
predeterminado no protege contra falla del disco del sistema.

CarWashBackup ejecuta cada hora CarWashSeeder --backup como SYSTEM, tambien
al terminar la instalacion si no hay reinicio pendiente. No permite ejecuciones
solapadas y tiene limite de una hora. Usa SQLite BackupDatabase con la API
activa, incluso con WAL; no copia directamente el archivo abierto. Comprueba
integridad, calcula SHA256 y publica cada carpeta solo al terminar. Incluye
CarWash.db y copias de appsettings.json, email.json y printing.json si existen.
No respalda binarios ni otros archivos personalizados. Desde1.1.1 conserva
todas las copias del dia actual y solo la ultima de cada uno de los 30 dias
calendario anteriores, segun la hora local del equipo. No conserva copias
semanales adicionales. Solo despues de publicar un respaldo valido elimina
duplicadas de dias anteriores y copias mas antiguas; no borra archivos ajenos.
Los dias sin respaldos no se rellenan con copias de mas de 30 dias. La regla
se aplica tambien a las copias propias existentes en la siguiente ejecucion
exitosa, una vez actualizado el motor; no basta con conservar la version1.1.0.

En el Programador de tareas revisar CarWashBackup y su ultimo resultado:
0 indica exito, 1 fallo del motor. backup-status.json guarda Success,
AttemptUtc y LastSuccessUtc; comprobar que este ultimo siga siendo reciente.
La ausencia de un estado reciente tambien requiere revision. No hay alertas
por correo, cifrado adicional ni sincronizacion a nube automaticos. Los
archivos de configuracion pueden contener secretos: proteger tambien sus
copias externas. La desinstalacion retira ambas tareas propias pero conserva
la carpeta externa de respaldo y sus copias.

Para ensayar restauracion, usar un directorio aislado, comprobar los hashes
de backup.json y ejecutar `CarWashSeeder.exe --verify-schema <copia.db>`;
abrir esa copia sin conectarla a la API operativa. Para una restauracion real,
programar mantenimiento, detener API/respaldos y clientes, preservar el estado
actual, restaurar CarWash.db y revisar configuraciones antes de reabrir.
No mezclar una base restaurada con WAL/SHM antiguos. No ejecutar este proceso
en produccion como prueba automatizada.

Verificado con pruebas temporales de WAL activo, escritura no confirmada,
integridad, hashes, retencion, bloqueo concurrente, fallos y estado truncado.
La suite PowerShell5.1 simula tareas/firewall y prueba rutas y conservacion
de respaldos externos. Registro real de la tarea SYSTEM, permisos efectivos,
reinicio y ciclo Inno completo siguen pendientes en una VM limpia.