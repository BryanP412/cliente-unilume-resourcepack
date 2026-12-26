# Unilume Resourcepack

Instalador para Minecraft Java en Windows con .NET Framework 4.8. Ejecuta unilume-resourcepack.exe y selecciona la instancia que usas. Tras instalar, activa Unilume en Opciones → Paquetes de recursos.

Al abrir el instalador o pulsar «Comprobar versión», se consulta la última release estable de BryanP412/unilume_resourcepack en GitHub. Se usa el ZIP adjunto o se adapta el archivo de fuentes de la etiqueta para dejar pack.mcmeta en la raíz. La búsqueda empieza en las carpetas con punto de %APPDATA% (Roaming), con .minecraft primero. Se recorren sus subcarpetas sin seguir enlaces y se muestran solo directorios existentes llamados resourcepacks o resourcepack. También puedes elegir directamente la carpeta del juego o resourcepacks.

El único archivo que se instala en resourcepacks es Unilume.zip. La versión asociada al SHA-256 del archivo se guarda en %LOCALAPPDATA%\Unilume\packs. Si el ZIP no se reconoce, se pide confirmación para reemplazarlo. Los ZIP con otros nombres se conservan.

## Desarrollo

Desde esta carpeta, en Windows PowerShell, ejecuta `./compilar.ps1`. Los recursos se incrustan en el EXE. Ejecuta `./prueba.ps1` para probar la descarga real en una carpeta temporal y verificar la sustitución del ZIP, el registro de versión y la conservación de otros packs.

## Actualizar el launcher

Al iniciar, el launcher consulta la última release estable de [cliente-unilume-resourcepack](https://github.com/BryanP412/cliente-unilume-resourcepack/releases). El botón Comprobar repite esa consulta. El usuario confirma la descarga y el reinicio. La copia anterior queda junto al EXE con la extensión .previous. Si Windows rechaza el inicio se restaura la copia.

Para publicar una nueva versión, cambia AssemblyVersion en Launcher.cs (por ejemplo, 0.2.0.0), ejecuta compilar.ps1 y crea una release estable con la etiqueta correspondiente (v0.2.0). Adjunta unilume-resourcepack.exe o unilume-resourcepack.zip con el EXE dentro. Se verifica el SHA-256 informado por GitHub, el nombre del ensamblado y la versión. El ZIP también sirve para distribución manual. El actualizador requiere permisos de escritura en la carpeta del programa.

Ejecuta prueba-launcher.ps1 para simular la actualización y el reinicio en una carpeta temporal. La prueba no publica ni descarga archivos.
