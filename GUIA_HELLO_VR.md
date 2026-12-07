# Guía paso a paso: "Hello VR" de JOVA-LAND VR

**Lo que vas a lograr:** abrir la app en tu teléfono y entrar al laberinto viéndolo como Vance, en primera persona y en VR (dos imágenes, una para cada ojo). Todavía no puedes moverte ni jugar: solo **giras el teléfono y la vista gira contigo**. Verás:

- las paredes moradas del laberinto,
- las rimoras (esferas cian),
- un cubo verde lima girando enfrente de ti, que es la prueba "Hello VR" que pide la guía.

Sigue los pasos **en orden** y no te saltes ninguno. Al final de cada paso hay un **✅ Comprobación** para que sepas que salió bien antes de seguir.

---

## Paso 0. Mover el proyecto fuera de OneDrive (muy recomendado)

Tu escritorio está dentro de **OneDrive**. Unity y Gradle crean y borran miles de archivos mientras trabajan, y OneDrive intenta subirlos todos a la nube. Eso vuelve todo lento y a veces bloquea archivos a mitad de la compilación, causando errores raros.

1. Cierra VS Code, Android Studio o cualquier programa que tenga abierta la carpeta.
2. Abre **PowerShell** y ejecuta estas dos líneas, una por una:

```powershell
New-Item -ItemType Directory -Force C:\Proyectos
```

```powershell
Move-Item "C:\Users\dell\OneDrive\Desktop\VR-SHARD\jova-land-vr" C:\Proyectos\jova-land-vr
```

A partir de aquí, la guía usa la ruta **`C:\Proyectos\jova-land-vr`**.

✅ **Comprobación:** en el Explorador de archivos, `C:\Proyectos\jova-land-vr` contiene las carpetas `android`, `lib` y `unity_scripts`.

---

## Paso 1. Instalar Unity 2022.3 LTS (no la 6.6)

El paquete que conecta Flutter con Unity (`flutter_unity_widget`) está probado con **Unity 2022.3 LTS**. Unity Hub te ofrece la 6.6, pero **no la instales**.

1. Abre **Unity Hub** y ve a **Instalaciones** (menú de la izquierda).
2. Haz clic en **Instalar editor** (botón azul, arriba a la derecha).
3. Busca la versión **2022.3.xx LTS** más reciente:
   - Si aparece en la pestaña **Versiones oficiales**, elígela ahí.
   - Si no aparece, ve a la pestaña **Archivo** y haz clic en el enlace a la página de descargas. En esa página, entra a **Unity 2022.X**, busca la **2022.3** más reciente (debe ser **2022.3.56 o mayor**) y haz clic en **Install**. Se abrirá en Unity Hub.
4. En la lista de **módulos**, marca:
   - ☑ **Android Build Support**
     - ☑ **OpenJDK**
     - ☑ **Android SDK & NDK Tools**
   - (Opcional) ☑ **Microsoft Visual Studio Community**, para editar los scripts en C#.
5. Acepta las licencias y presiona **Instalar**. Pesa varios GB y tarda un buen rato.

✅ **Comprobación:** en **Instalaciones** aparece `2022.3.xx` con el ícono de Android.

---

## Paso 2. Arreglar Java para Flutter

Tu computadora tiene configurado Java 22, que no funciona con Android. Hay que decirle a Flutter que use Java 21, que ya tienes instalado. En PowerShell:

```powershell
flutter config --jdk-dir "C:\Program Files\Eclipse Adoptium\jdk-21.0.8.9-hotspot"
```

Luego revisa:

```powershell
flutter doctor
```

✅ **Comprobación:** la línea **Android toolchain** aparece con ✓. Si te pide aceptar licencias, ejecuta `flutter doctor --android-licenses` y responde `y` a todo.

---

## Paso 3. Preparar el teléfono

1. En el teléfono: **Ajustes → Acerca del teléfono → Información de software** y toca **7 veces** "Número de compilación" hasta que diga "Ahora eres desarrollador". En algunas marcas está en **Ajustes → Sistema**.
2. Ve a **Ajustes → Opciones de desarrollador** y activa **Depuración USB**.
3. Conecta el teléfono a la computadora con el cable USB.
4. En el teléfono aparece "¿Permitir depuración USB?". Marca "Permitir siempre" y toca **Permitir**.
5. En PowerShell:

```powershell
flutter devices
```

✅ **Comprobación:** aparece tu teléfono en la lista (por ejemplo, `SM A145M (mobile) • ... • android-arm64`).

> El emulador de Android **no sirve** para este proyecto: Unity solo compila para procesadores ARM y el emulador no tiene giroscopio real.

---

## Paso 4. Crear el proyecto de Unity en el lugar correcto

**Importante:** el proyecto de Unity tiene que quedar exactamente en `C:\Proyectos\jova-land-vr\unity\JovaLandVR`. La exportación a Flutter busca la carpeta `android` dos niveles arriba, así que si lo creas en otro lugar, fallará.

1. Crea la carpeta `unity`:

```powershell
New-Item -ItemType Directory -Force C:\Proyectos\jova-land-vr\unity
```

2. En Unity Hub, ve a **Proyectos → Nuevo proyecto**.
3. Arriba, en **Versión del editor**, elige **2022.3.xx**.
4. Elige la plantilla **3D (Built-In Render Pipeline)**. En algunas versiones del Hub se llama solo **3D** con la etiqueta "Core". **No** elijas URP ni HDRP.
5. En **Nombre del proyecto** escribe: `JovaLandVR`
6. En **Ubicación** elige: `C:\Proyectos\jova-land-vr\unity`
7. Presiona **Crear proyecto**. La primera vez tarda varios minutos.

✅ **Comprobación:** Unity se abre con una escena vacía (una cámara y una luz) y existe la carpeta `C:\Proyectos\jova-land-vr\unity\JovaLandVR\Assets`.

---

## Paso 5. Importar el paquete de integración Flutter ↔ Unity

1. Descarga este archivo (es el paquete oficial de `flutter_unity_widget`):
   https://github.com/juicycleff/flutter-unity-view-widget/raw/master/unitypackages/fuw-2022.3.2.unitypackage
2. En Unity: menú **Assets → Import Package → Custom Package...**
3. Selecciona el archivo `fuw-2022.3.2.unitypackage` que descargaste.
4. En la ventana que aparece, deja todo marcado y presiona **Import**.
5. Espera a que termine de compilar (la ruedita de abajo a la derecha deja de girar).

✅ **Comprobación:**
- En la ventana **Project** aparece la carpeta `Assets/FlutterUnityIntegration`.
- Arriba, en la barra de menús, aparece un menú nuevo llamado **Flutter**.

> **Si aparece un error rojo sobre "Newtonsoft"** en la ventana Console (abajo), sigue la sección *Problemas comunes* al final.

---

## Paso 6. Copiar los scripts del juego

Los scripts que escribí están en `C:\Proyectos\jova-land-vr\unity_scripts\JovaVR`. Hay que copiarlos dentro de `Assets` del proyecto de Unity. En PowerShell:

```powershell
Copy-Item -Recurse C:\Proyectos\jova-land-vr\unity_scripts\JovaVR C:\Proyectos\jova-land-vr\unity\JovaLandVR\Assets\
```

Regresa a Unity: detectará los archivos nuevos y compilará solo. Espera a que termine.

**Qué hace cada script** (no necesitas abrirlos, pero así sabes qué hay):

| Archivo | Qué hace |
|---|---|
| `Scripts/MazeBuilder.cs` | Construye el laberinto del nivel 1 a partir de una cuadrícula de texto (`#` = muro, `.` = rimora, `P` = Vance). También pone el cubo "Hello VR" que gira. |
| `Scripts/VRHeadRig.cs` | La cabeza de Vance: lee el giroscopio y dibuja la escena dos veces (ojo izquierdo y derecho) para el visor. En el editor usas el mouse. |
| `Scripts/FlutterBridge.cs` | Recibe mensajes de Flutter (recentrar, cambiar a modo sin visor) y le avisa a Flutter cuando Unity está listo. |
| `Editor/JovaSetup.cs` | Agrega el menú **JOVA** que arma la escena y configura Android con un solo clic. |

✅ **Comprobación:**
- La ventana **Console** (pestaña abajo) **no tiene errores rojos**. Los avisos amarillos no importan.
- Arriba aparece un menú nuevo llamado **JOVA**.

---

## Paso 7. Crear la escena con un clic

1. Menú **JOVA → 1. Crear escena VR y configurar Android**.
2. Aparece un mensaje que dice "Listo". Presiona **OK**.

Ese clic hace lo siguiente:
- Crea la escena `Assets/Scenes/JovaVR.unity` con la luz, a Vance, su cabeza, el laberinto y el objeto `FlutterBridge`.
- La pone como la única escena del juego (en **File → Build Settings**).
- Configura Android: IL2CPP, procesador ARM64, pantalla horizontal y API mínima 24.

✅ **Comprobación:** en la ventana **Hierarchy** (izquierda) ves `Luz`, `Vance` (con `Cabeza` dentro), `Laberinto` y `FlutterBridge`.

---

## Paso 8. Probar en la computadora (botón Play)

1. Presiona **▶ Play** (arriba, al centro).
2. En la ventana **Game** verás la pantalla **partida en dos** (ojo izquierdo y ojo derecho), dentro del pasillo del laberinto.
3. **Mantén presionado el botón derecho del mouse** sobre la ventana Game y muévelo para mirar alrededor.
4. Presiona **▶ Play** otra vez para detener.

✅ **Comprobación:** ves paredes moradas, esferas cian a lo largo del pasillo y el cubo verde girando enfrente. En la **Console** aparece el mensaje `[Unity -> Flutter] {"type":"engine_ready"...}`.

> En la computadora no hay giroscopio, por eso se usa el mouse. En el teléfono se usará el movimiento real.

---

## Paso 9. Exportar Unity hacia Flutter

1. En Unity: menú **JOVA → 2. Exportar a Flutter (Android)**.
   - **No uses "Flutter → Export Android"** directamente. El menú JOVA hace esa misma exportación y además corrige el `build.gradle` generado para que compile con Gradle 9, la versión que usa Flutter. Sin esa corrección, `flutter run` falla con errores como `Could not find method BuildIl2Cpp()`, `NDK is not installed` o `-ignorewarnings`.
2. La primera vez Unity cambia la plataforma a Android y compila todo, así que **puede tardar de 5 a 15 minutos**. No cierres Unity.
3. Al terminar, la Console dice algo como `-- Android Build: SUCCESSFUL --`.

Esto crea la carpeta `C:\Proyectos\jova-land-vr\android\unityLibrary` y modifica los archivos de Gradle de Flutter para que la incluyan.

✅ **Comprobación:** existe la carpeta `C:\Proyectos\jova-land-vr\android\unityLibrary`.

> Cada vez que cambies algo en Unity, debes repetir este paso para que el cambio llegue a la app.

---

## Paso 10. Correr la app en el teléfono

Con el teléfono conectado y desbloqueado, en PowerShell:

```powershell
cd C:\Proyectos\jova-land-vr
```

```powershell
flutter run
```

La primera compilación es lenta (**10 minutos o más**), porque Gradle descarga herramientas y compila la parte de Unity. Las siguientes serán más rápidas.

**En el teléfono:**
1. Aparece el menú **JOVA-LAND VR**. Toca **Entrar al laberinto**.
2. La pantalla gira a horizontal y aparecen las dos imágenes.
3. Gira el teléfono: la vista gira contigo.
4. Si al empezar no estás viendo hacia el pasillo, **toca dos veces la pantalla** o usa el botón ⌖ de la esquina para recentrar.
5. Mete el teléfono en el visor Cardboard. El borde de la pantalla con los botones queda a la izquierda.

✅ **Comprobación final ("Hello VR"):** dentro del visor ves el laberinto en 3D y el cubo verde girando, y la vista sigue tus movimientos de cabeza. **Graba un video** con otro teléfono o con la grabación de pantalla: es la evidencia de la Semana 1.

---

## Paso 11. Subir todo a GitHub

Hazlo cuando el Paso 10 ya funcione. Tu repositorio de GitHub ya existe y está vacío.

1. En PowerShell, dentro de `C:\Proyectos\jova-land-vr`, ejecuta estos comandos uno por uno:

```powershell
git init -b main
```

```powershell
git lfs install
```

2. Haz varios commits pequeños (la guía del profe audita el historial, así que **no subas todo en un solo commit**):

```powershell
git add .gitignore .gitattributes pubspec.yaml pubspec.lock analysis_options.yaml android lib README.md
```

```powershell
git commit -m "chore: init flutter app with unity widget container"
```

```powershell
git add unity_scripts unity
```

```powershell
git commit -m "feat(unity): add maze builder and stereo head rig for hello vr"
```

```powershell
git add GUIA_HELLO_VR.md
```

```powershell
git commit -m "docs: add hello vr setup guide"
```

3. Conecta con tu repositorio (cambia la URL por la tuya) y súbelo:

```powershell
git remote add origin https://github.com/TU_USUARIO/TU_REPOSITORIO.git
```

```powershell
git push -u origin main
```

4. Crea la rama `dev`, que se usa para integrar el trabajo:

```powershell
git checkout -b dev
```

```powershell
git push -u origin dev
```

Desde ahora, cada funcionalidad nueva va en su propia rama (por ejemplo, `git checkout -b feature/player-movement`) y se integra a `dev` con un **Pull Request** en GitHub.

✅ **Comprobación:** en GitHub ves las carpetas `android`, `lib`, `unity` y `unity_scripts`, y **no** ves `android/unityLibrary` ni `unity/JovaLandVR/Library`, porque el `.gitignore` las excluye a propósito.

Al final, pega el link del repositorio en la portada y en la sección 7.1 del PDF.

---

## Problemas comunes

| Problema | Solución |
|---|---|
| Error rojo en Unity: `The type or namespace name 'FlutterUnityIntegration' could not be found` | No se importó el paquete del Paso 5, o se copiaron los scripts antes. Importa el paquete y espera a que compile. |
| Error rojo sobre **Newtonsoft** ("could not be found" o "Multiple precompiled assemblies") | Si dice *could not be found*: en `Assets/FlutterUnityIntegration/JsonDotNet/Assemblies/AOT/`, renombra `Newtonsoft.Json.dll.txt` a `Newtonsoft.Json.dll`. Si dice *Multiple precompiled assemblies*: borra ese `.dll`, porque Unity ya trae el suyo. |
| No aparece el menú **JOVA** | Hay errores rojos en la Console que impiden compilar. Resuélvelos primero. |
| Al exportar: "project location is invalid" o algo parecido | El proyecto de Unity no está en `jova-land-vr\unity\JovaLandVR`. Revisa el Paso 4. |
| `flutter run` falla con un error de **NDK** | Abre `android\local.properties` y agrega esta línea (cambia `2022.3.xx` por tu versión): `ndk.dir=C\:\\Program Files\\Unity\\Hub\\Editor\\2022.3.xx\\Editor\\Data\\PlaybackEngines\\AndroidPlayer\\NDK` |
| `flutter run` falla con un error de **Java** o "Unsupported class file major version" | Repite el Paso 2. |
| La app se cierra al tocar "Entrar al laberinto" | Ejecuta `flutter logs` mientras lo intentas y copia el error. Revisa que hiciste el Paso 7 antes del Paso 9, porque la escena tiene que estar en Build Settings. |
| Pantalla negra en VR | Repite el Paso 9 (exportar) y vuelve a ejecutar `flutter run`. |
| La vista está **girada 90°** o se mueve al revés | En `unity_scripts\JovaVR\Scripts\VRHeadRig.cs`, en la función `GyroRotation`, cambia `roll = -90f` por `roll = 90f`. Luego cópialo de nuevo (Paso 6) y repite los Pasos 9 y 10. |
| La vista se ve bien pero "se desvía" poco a poco | Es normal en algunos giroscopios baratos. Toca dos veces para recentrar. |

---

## ¿Y el plugin de Google Cardboard?

Esta primera versión dibuja los dos ojos con su propio código (`VRHeadRig`), sin plugins, para que el "Hello VR" funcione con la menor cantidad de piezas posible. Es el **plan B** que menciona el PRD.

El siguiente paso es agregar el **Google Cardboard XR Plugin**, que corrige la distorsión del lente y mejora el seguimiento de cabeza. Se hará en su propia rama (`feature/cardboard-plugin`) una vez que esta base funcione en tu teléfono.
