import 'dart:convert';

import 'package:flutter_unity_widget/flutter_unity_widget.dart';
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

  /// true = vista aérea del laberinto, false = primera persona (ojos de Vance).
  void setAerialView(bool aerial) =>
      send({'type': 'set_view', 'view': aerial ? 'aerial' : 'first'});

  void restart() => send({'type': 'restart'});

  void setMuted(bool muted) => send({'type': 'set_muted', 'muted': muted});

  void requestScore() => send({'type': 'request_score'});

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
