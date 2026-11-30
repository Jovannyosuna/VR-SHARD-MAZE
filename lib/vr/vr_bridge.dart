import 'dart:convert';

import 'package:flutter_unity_widget/flutter_unity_widget.dart';

/// Puente Flutter <-> Unity.
///
/// Flutter -> Unity: postMessage('FlutterBridge', 'OnFlutterMessage', json)
/// Unity -> Flutter: llega por el callback onUnityMessage del UnityWidget.
/// Todos los mensajes son JSON con un campo "type".
class VrBridge {
  VrBridge(this._controller);

  final UnityWidgetController _controller;

  static const _gameObject = 'FlutterBridge';
  static const _method = 'OnFlutterMessage';

  void send(Map<String, Object?> message) {
    _controller.postMessage(_gameObject, _method, jsonEncode(message));
  }

  void recenter() => send({'type': 'recenter'});

  void setStereo(bool stereo) => send({'type': 'set_stereo', 'stereo': stereo});

  /// Convierte el mensaje que llega de Unity en un mapa.
  /// Devuelve null si no es JSON válido.
  static Map<String, dynamic>? decode(dynamic raw) {
    try {
      final decoded = jsonDecode(raw.toString());
      return decoded is Map<String, dynamic> ? decoded : null;
    } catch (_) {
      return null;
    }
  }
}
