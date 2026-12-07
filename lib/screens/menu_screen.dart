import 'package:flutter/material.dart';

import 'vr_screen.dart';

/// Menú principal (capa Flutter 2D), con el arte del juego original.
class MenuScreen extends StatelessWidget {
  const MenuScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: Stack(
        fit: StackFit.expand,
        children: [
          Image.asset('assets/images/menu_bg.jpg', fit: BoxFit.cover),
          Container(color: const Color(0x8807051A)),
          SafeArea(
            child: Padding(
              padding: const EdgeInsets.all(24),
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Image.asset('assets/images/shard_maze_logo.png', width: 340),
                  const SizedBox(height: 4),
                  const Text(
                    'VR  ·  NIVEL 1',
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.w900,
                      letterSpacing: 4,
                      color: Color(0xFFC8FF00),
                    ),
                  ),
                  const SizedBox(height: 8),
                  Flexible(child: Image.asset('assets/images/menu_vance.png', height: 260)),
                  const SizedBox(height: 16),
                  FilledButton.icon(
                    icon: const Icon(Icons.play_arrow),
                    label: const Text('Entrar al laberinto'),
                    style: FilledButton.styleFrom(
                      backgroundColor: const Color(0xFF8B5CFF),
                      padding: const EdgeInsets.symmetric(horizontal: 28, vertical: 16),
                      textStyle: const TextStyle(fontSize: 17, fontWeight: FontWeight.w800),
                    ),
                    onPressed: () => Navigator.of(context)
                        .push(MaterialPageRoute(builder: (_) => const VrScreen())),
                  ),
                  const SizedBox(height: 18),
                  const Text(
                    'Mitad izquierda: caminar  ·  Mitad derecha: mirar\n'
                    'Recoge las rimoras y usa las mydras para que los guardianes huyan.',
                    textAlign: TextAlign.center,
                    style: TextStyle(color: Colors.white70),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
