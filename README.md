# Unilume Resourcepack

Instalador para Minecraft Java en Windows con .NET Framework 4.8. Ejecuta unilume-resourcepack.exe y selecciona la instancia que usas. Tras instalar, activa Unilume en Opciones → Paquetes de recursos.

Al abrir el instalador o pulsar «Comprobar versión», se consulta la última release estable de BryanP412/unilume_resourcepack en GitHub. Se usa el ZIP adjunto o se adapta el archivo de fuentes de la etiqueta para dejar pack.mcmeta en la raíz. La búsqueda empieza en las carpetas con punto de %APPDATA% (Roaming), con .minecraft primero. Se recorren sus subcarpetas sin seguir enlaces y se muestran solo directorios existentes llamados resourcepacks o resourcepack. También puedes elegir directamente la carpeta del juego o resourcepacks.

El único archivo que se instala en resourcepacks es Unilume.zip. La versión asociada al SHA-256 del archivo se guarda en %LOCALAPPDATA%\Unilume\packs. Si el ZIP no se reconoce, se pide confirmación para reemplazarlo. Los ZIP con otros nombres se conservan.

## Desarrollo

Desde esta carpeta, en Windows PowerShell, ejecuta `./compilar.ps1`. Los recursos se incrustan en el EXE. Ejecuta `./prueba.ps1` para probar la descarga real en una carpeta temporal y verificar la sustitución del ZIP, el registro de versión y la conservación de otros packs.
