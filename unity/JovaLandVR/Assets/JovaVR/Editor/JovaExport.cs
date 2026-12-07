#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Exporta Unity hacia Flutter (android/unityLibrary) y corrige el build.gradle
/// generado para que compile con Gradle 9, la versión que usa Flutter.
///
/// Por qué hace falta: Unity 2022 genera el build.gradle para Gradle 7, y
/// Gradle 9 eliminó funciones que ese archivo usa (Project.exec, entre otras).
/// Sin esta corrección, flutter run falla con
/// "Could not find method BuildIl2Cpp()".
///
/// Usa SIEMPRE este menú (JOVA > 2. Exportar a Flutter) en lugar de
/// "Flutter > Export Android", porque android/unityLibrary se regenera en cada exportación.
/// </summary>
public static class JovaExport
{
    [MenuItem("JOVA/2. Exportar a Flutter (Android)")]
    public static void ExportAndroid()
    {
        FlutterUnityIntegration.Editor.Build.DoBuildAndroidLibraryDebug();
        PatchGradle();
    }

    [MenuItem("JOVA/3. Solo corregir build.gradle (Gradle 9)")]
    public static void PatchGradle()
    {
        string projectPath = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string gradlePath = Path.GetFullPath(Path.Combine(projectPath, "../../android/unityLibrary/build.gradle"));

        if (!File.Exists(gradlePath))
        {
            Debug.LogError("JOVA: no existe " + gradlePath + ". Primero exporta a Flutter.");
            return;
        }

        string s = File.ReadAllText(gradlePath);
        string original = s;

        // 1) Usar el NDK de Unity (IL2CPP 2022.3 necesita el NDK r23b que trae Unity)
        //    y declarar su versión exacta, o Gradle intenta usar otro NDK.
        s = s.Replace("    // ndkPath \"", "    ndkPath \"");
        Match ndk = Regex.Match(s, @"\n    ndkPath ""([^""]+)""\r?\n");
        if (ndk.Success && !s.Contains("    ndkVersion \""))
        {
            string props = Path.Combine(ndk.Groups[1].Value, "source.properties");
            if (File.Exists(props))
            {
                Match rev = Regex.Match(File.ReadAllText(props), @"Pkg\.Revision\s*=\s*([0-9.]+)");
                if (rev.Success)
                    s = s.Insert(ndk.Index + ndk.Length, "    ndkVersion \"" + rev.Groups[1].Value + "\"\n");
            }
        }

        // 2) Llamar a la función del script explícitamente (Gradle 9 ya no la encuentra desde la tarea).
        s = s.Replace(" BuildIl2Cpp(projectDir", " this.BuildIl2Cpp(projectDir");

        // 3) Project.exec {} ya no existe en Gradle 9: se reemplaza por ProcessBuilder (Java puro).
        s = Regex.Replace(s,
            @"    exec \{\r?\n        executable (.+?)\r?\n        args commandLineArgs\r?\n        environment ""ANDROID_SDK_ROOT"", getSdkDir\(\)\r?\n    \}\r?\n",
            m => "    def il2cppCmd = [" + m.Groups[1].Value + "] + commandLineArgs\n" +
                 "    def il2cppPb = new ProcessBuilder(il2cppCmd.collect { it.toString() })\n" +
                 "    il2cppPb.environment().put(\"ANDROID_SDK_ROOT\", getSdkDir())\n" +
                 "    il2cppPb.redirectErrorStream(true)\n" +
                 "    def il2cppProc = il2cppPb.start()\n" +
                 "    il2cppProc.inputStream.eachLine { println it }\n" +
                 "    if (il2cppProc.waitFor() != 0) throw new GradleException(\"IL2CPP failed\")\n");

        // 4) delete y ant.move: se reemplazan por operaciones de archivo de Java.
        s = Regex.Replace(s,
            @"    delete (workingDir \+ ""/src/main/jniLibs/"" \+ abi \+ ""/libil2cpp\.sym\.so"")\r?\n",
            m => "    new File(" + m.Groups[1].Value + ").delete()\n");
        s = Regex.Replace(s,
            @"    ant\.move\(file: (.+?), tofile: (.+?)\)\r?\n",
            m => "    def il2cppDbg = new File(" + m.Groups[1].Value + ")\n" +
                 "    if (il2cppDbg.exists()) { def il2cppSym = new File(" + m.Groups[2].Value + "); " +
                 "il2cppSym.parentFile.mkdirs(); java.nio.file.Files.move(il2cppDbg.toPath(), il2cppSym.toPath(), " +
                 "java.nio.file.StandardCopyOption.REPLACE_EXISTING) }\n");

        // 5) El Android Gradle Plugin 9 no permite "-ignorewarnings" en reglas de ProGuard de una librería.
        string proguardPath = Path.Combine(Path.GetDirectoryName(gradlePath), "proguard-unity.txt");
        if (File.Exists(proguardPath))
        {
            string pg = File.ReadAllText(proguardPath);
            string pgFixed = Regex.Replace(pg, @"^-ignorewarnings\s*\r?\n?", "", RegexOptions.Multiline);
            if (pgFixed != pg)
            {
                File.WriteAllText(proguardPath, pgFixed);
                Debug.Log("JOVA: se quitó -ignorewarnings de proguard-unity.txt");
            }
        }

        if (s == original)
        {
            Debug.Log("JOVA: build.gradle ya estaba corregido (o cambió su formato).");
            return;
        }

        File.WriteAllText(gradlePath, s);
        Debug.Log("JOVA: build.gradle corregido para Gradle 9 en " + gradlePath);
    }
}
#endif
