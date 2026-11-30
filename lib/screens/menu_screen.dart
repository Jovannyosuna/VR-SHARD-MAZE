import 'package:flutter/material.dart';

import 'vr_screen.dart';

/// Menú principal (capa Flutter 2D).
class MenuScreen extends StatelessWidget {
  const MenuScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const Text(
                  'JOVA-LAND',
                  style: TextStyle(
                    fontSize: 44,
                    fontWeight: FontWeight.w900,
                    letterSpacing: 2,
                  ),
                ),
                const Text(
                  'VR',
                  style: TextStyle(
                    fontSize: 32,
                    fontWeight: FontWeight.w900,
                    color: Color(0xFFFF6A00),
                  ),
                ),
                const SizedBox(height: 8),
                const Text(
                  'El Laberinto de Cristal',
                  style: TextStyle(fontSize: 16, color: Color(0xFFC8FF00)),
                ),
                const SizedBox(height: 40),
                FilledButton.icon(
                  icon: const Icon(Icons.vrpano),
                  label: const Text('Entrar al laberinto'),
                  style: FilledButton.styleFrom(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 28,
                      vertical: 16,
                    ),
                  ),
                  onPressed: () => Navigator.of(
                    context,
                  ).push(MaterialPageRoute(builder: (_) => const VrScreen())),
                ),
                const SizedBox(height: 24),
                const Text(
                  'Coloca el teléfono en el visor con la pantalla horizontal.\n'
                  'Doble toque en la pantalla para recentrar la vista.',
                  textAlign: TextAlign.center,
                  style: TextStyle(color: Colors.white70),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
