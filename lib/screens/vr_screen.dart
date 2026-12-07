import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_unity_widget/flutter_unity_widget.dart';

import '../vr/vr_bridge.dart';

/// Pantalla del nivel 1. Flutter muestra la interfaz (marcador, mensajes y
/// botones); todo lo 3D (laberinto, guardianes, cámara) lo hace Unity.
class VrScreen extends StatefulWidget {
  const VrScreen({super.key});

  @override
  State<VrScreen> createState() => _VrScreenState();
}

class _VrScreenState extends State<VrScreen> {
  VrBridge? _bridge;
  bool _unityReady = false;
  bool _stereo = false;
  bool _aerial = false;
  bool _muted = false;

  int _rimoras = 0;
  int _total = 0;
  int _points = 0;
  String? _banner;
  Color _bannerColor = const Color(0xFFC8FF00);
  Timer? _bannerTimer;

  @override
  void initState() {
    super.initState();
    SystemChrome.setPreferredOrientations([DeviceOrientation.landscapeLeft]);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.immersiveSticky);
  }

  @override
  void dispose() {
    _bannerTimer?.cancel();
    SystemChrome.setPreferredOrientations([DeviceOrientation.portraitUp]);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
    super.dispose();
  }

  void _onUnityCreated(UnityWidgetController controller) {
    _bridge = VrBridge(controller);
    controller.resume();
    _bridge!.requestScore();
  }

  void _onUnityMessage(dynamic raw) {
    final m = VrBridge.decode(raw);
    if (m == null) return;

    switch (m['type']) {
      case 'engine_ready':
        setState(() => _unityReady = true);
        _showBanner('Izquierda: caminar  ·  Derecha: mirar', const Color(0xFFFFFFFF));
      case 'score':
        setState(() {
          _unityReady = true;
          _rimoras = (m['rimoras'] as num?)?.toInt() ?? 0;
          _total = (m['total'] as num?)?.toInt() ?? 0;
          _points = (m['points'] as num?)?.toInt() ?? 0;
        });
      case 'caught':
        _showBanner('¡Te atrapó ${m['by']}!', const Color(0xFFFF4081));
      case 'game_event':
        if (m['event'] == 'mydra') {
          _showBanner('¡Mydra! Los guardianes huyen', const Color(0xFF7FE9FF));
        } else if (m['event'] == 'guardian_eaten') {
          _showBanner('¡Atrapaste a ${m['by']}!', const Color(0xFFC8FF00));
        }
      case 'level_complete':
        _showBanner('¡Nivel completado! ${m['points']} puntos', const Color(0xFFC8FF00));
    }
  }

  void _showBanner(String text, Color color) {
    _bannerTimer?.cancel();
    setState(() {
      _banner = text;
      _bannerColor = color;
    });
    _bannerTimer = Timer(const Duration(seconds: 3), () {
      if (mounted) setState(() => _banner = null);
    });
  }

  void _toggleStereo() {
    setState(() => _stereo = !_stereo);
    _bridge?.setStereo(_stereo);
  }

  void _toggleView() {
    setState(() => _aerial = !_aerial);
    _bridge?.setAerialView(_aerial);
  }

  void _toggleMute() {
    setState(() => _muted = !_muted);
    _bridge?.setMuted(_muted);
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.black,
      body: Stack(
        children: [
          UnityWidget(
            onUnityCreated: _onUnityCreated,
            onUnityMessage: _onUnityMessage,
            fullscreen: true,
          ),
          if (!_unityReady) const Center(child: CircularProgressIndicator()),

          // Botones (esquina superior izquierda).
          Positioned(
            top: 8,
            left: 8,
            child: Row(
              children: [
                _CornerButton(Icons.close, 'Salir', () => Navigator.of(context).pop()),
                _CornerButton(Icons.refresh, 'Reiniciar nivel', () => _bridge?.restart()),
                _CornerButton(
                  _aerial ? Icons.person : Icons.map,
                  _aerial ? 'Ver como Vance' : 'Ver desde arriba',
                  _toggleView,
                ),
                _CornerButton(
                  _stereo ? Icons.crop_landscape : Icons.vrpano,
                  _stereo ? 'Ver sin visor' : 'Ver con visor',
                  _toggleStereo,
                ),
                _CornerButton(
                  _muted ? Icons.volume_off : Icons.volume_up,
                  _muted ? 'Activar sonido' : 'Silenciar',
                  _toggleMute,
                ),
              ],
            ),
          ),

          // Marcador (esquina superior derecha). No intercepta toques.
          Positioned(
            top: 14,
            right: 16,
            child: IgnorePointer(
              child: _Hud(rimoras: _rimoras, total: _total, points: _points),
            ),
          ),

          // Mensajes del juego.
          if (_banner != null)
            Positioned(
              top: 64,
              left: 0,
              right: 0,
              child: IgnorePointer(
                child: Center(
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 8),
                    decoration: BoxDecoration(
                      color: const Color(0xCC07051A),
                      borderRadius: BorderRadius.circular(20),
                      border: Border.all(color: _bannerColor.withValues(alpha: 0.7)),
                    ),
                    child: Text(
                      _banner!,
                      style: TextStyle(color: _bannerColor, fontSize: 16, fontWeight: FontWeight.w800),
                    ),
                  ),
                ),
              ),
            ),

          // Guía del joystick (solo dibujo; los toques los recibe Unity).
          if (!_stereo)
            const Positioned(
              left: 40,
              bottom: 30,
              child: IgnorePointer(child: _JoystickHint()),
            ),
        ],
      ),
    );
  }
}

class _Hud extends StatelessWidget {
  const _Hud({required this.rimoras, required this.total, required this.points});

  final int rimoras;
  final int total;
  final int points;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 6),
      decoration: BoxDecoration(
        color: const Color(0xAA07051A),
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: const Color(0x668B5CFF)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          const Icon(Icons.diamond, color: Color(0xFF7FE9FF), size: 18),
          const SizedBox(width: 6),
          Text(
            '$rimoras / $total',
            style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 15),
          ),
          const SizedBox(width: 14),
          Text(
            '$points pts',
            style: const TextStyle(color: Color(0xFFC8FF00), fontWeight: FontWeight.w800, fontSize: 15),
          ),
        ],
      ),
    );
  }
}

class _JoystickHint extends StatelessWidget {
  const _JoystickHint();

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 110,
      height: 110,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        border: Border.all(color: Colors.white24, width: 2),
        color: Colors.white.withValues(alpha: 0.04),
      ),
      child: const Icon(Icons.open_with, color: Colors.white30, size: 36),
    );
  }
}

class _CornerButton extends StatelessWidget {
  const _CornerButton(this.icon, this.tooltip, this.onPressed);

  final IconData icon;
  final String tooltip;
  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) {
    return IconButton(
      icon: Icon(icon, color: Colors.white70),
      tooltip: tooltip,
      onPressed: onPressed,
    );
  }
}
