# JOVA-LAND VR: El Laberinto de Cristal

Videojuego de laberinto en realidad virtual para Android (visor tipo Cardboard).

- **Capa Flutter (2D):** menús, navegación y estado de la app (`lib/`).
- **Capa Unity (3D/VR):** laberinto, cámara estereoscópica y giroscopio (`unity/JovaLandVR`).
- **Comunicación:** mensajes JSON con `flutter_unity_widget` (`lib/vr/vr_bridge.dart` ↔ `FlutterBridge.cs`).

## Estado actual: "Hello VR" (Semana 1)

Vista en primera persona dentro del laberinto del nivel 1, en estéreo. La cámara sigue el giroscopio del teléfono. Todavía no hay movimiento ni reglas de juego.

## Cómo compilar

Las instrucciones completas están en [GUIA_HELLO_VR.md](GUIA_HELLO_VR.md). En resumen:

1. Unity **2022.3 LTS** con Android Build Support.
2. Abrir `unity/JovaLandVR`, importar `fuw-2022.3.2.unitypackage` y copiar `unity_scripts/JovaVR` a `Assets/`.
3. **JOVA → 1. Crear escena VR y configurar Android**.
4. **Flutter → Export Android (Debug)**.
5. `flutter run` con un teléfono Android físico conectado.

## Mensajes Flutter ↔ Unity

| Dirección | `type` | Uso |
|---|---|---|
| Unity → Flutter | `engine_ready` | Unity terminó de cargar (incluye si hay giroscopio). |
| Flutter → Unity | `recenter` | La dirección actual pasa a ser "al frente". |
| Flutter → Unity | `set_stereo` | `{"stereo": true/false}`: con visor o sin visor. |
| Flutter → Unity | `pause` / `resume` | Pausa o reanuda la escena. |
