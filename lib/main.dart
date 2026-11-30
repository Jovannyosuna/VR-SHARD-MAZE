import 'package:flutter/material.dart';

import 'screens/menu_screen.dart';

/// JOVA-LAND VR
///
/// Capa Flutter (2D): interfaz, navegación y estado de la app.
/// Capa Unity (3D/VR): laberinto, cámara estereoscópica y giroscopio.
/// Ambas capas se comunican solo con mensajes JSON (ver lib/vr/vr_bridge.dart).
void main() {
  runApp(const JovaLandVrApp());
}

class JovaLandVrApp extends StatelessWidget {
  const JovaLandVrApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'JOVA-LAND VR',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        brightness: Brightness.dark,
        scaffoldBackgroundColor: const Color(0xFF07051A),
        colorScheme: ColorScheme.fromSeed(
          seedColor: const Color(0xFF5B2BD1),
          brightness: Brightness.dark,
        ),
      ),
      home: const MenuScreen(),
    );
  }
}
