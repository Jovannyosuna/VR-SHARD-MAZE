import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_unity_widget/flutter_unity_widget.dart';

import '../vr/vr_bridge.dart';

/// Pantalla contenedora de la escena VR.
/// Flutter solo muestra el UnityWidget y los botones; todo lo 3D lo hace Unity.
class VrScreen extends StatefulWidget {
  const VrScreen({super.key});

  @override
  State<VrScreen> createState() => _VrScreenState();
}

class _VrScreenState extends State<VrScreen> {
  VrBridge? _bridge;
  bool _unityReady = false;
  bool _stereo = true;

  @override
  void initState() {
    super.initState();
    // El visor necesita la pantalla horizontal y sin barras del sistema.
    SystemChrome.setPreferredOrientations([DeviceOrientation.landscapeLeft]);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.immersiveSticky);
  }

  @override
  void dispose() {
    SystemChrome.setPreferredOrientations([DeviceOrientation.portraitUp]);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
    super.dispose();
  }

  void _onUnityCreated(UnityWidgetController controller) {
    _bridge = VrBridge(controller);
    // Si se vuelve a entrar a esta pantalla, Unity sigue vivo pero en pausa.
    controller.resume();
  }

  void _onUnityMessage(dynamic raw) {
    final message = VrBridge.decode(raw);
    if (message == null) return;
    debugPrint('[Unity -> Flutter] $message');

    if (message['type'] == 'engine_ready') {
      setState(() => _unityReady = true);
      if (message['gyro'] == false && mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Este teléfono no tiene giroscopio: la vista no girará.'),
          ),
        );
      }
    }
  }

  void _toggleStereo() {
    setState(() => _stereo = !_stereo);
    _bridge?.setStereo(_stereo);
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
          if (!_unityReady)
            const Center(child: CircularProgressIndicator()),
          // Botones pequeños en la esquina (no estorban dentro del visor).
          Positioned(
            top: 8,
            left: 8,
            child: Row(
              children: [
                _CornerButton(
                  icon: Icons.close,
                  tooltip: 'Salir',
                  onPressed: () => Navigator.of(context).pop(),
                ),
                _CornerButton(
                  icon: Icons.center_focus_strong,
                  tooltip: 'Recentrar',
                  onPressed: () => _bridge?.recenter(),
                ),
                _CornerButton(
                  icon: _stereo ? Icons.vrpano : Icons.crop_landscape,
                  tooltip: _stereo ? 'Ver sin visor' : 'Ver con visor',
                  onPressed: _toggleStereo,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _CornerButton extends StatelessWidget {
  const _CornerButton({
    required this.icon,
    required this.tooltip,
    required this.onPressed,
  });

  final IconData icon;
  final String tooltip;
  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) {
    return IconButton(
      icon: Icon(icon, color: Colors.white54),
      tooltip: tooltip,
      onPressed: onPressed,
    );
  }
}
