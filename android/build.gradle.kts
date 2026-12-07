
allprojects {
    repositories {
        flatDir {
            dirs(file("${project(":unityLibrary").projectDir}/libs"))
        }

        google()
        mavenCentral()
    }
}

val newBuildDir: Directory =
    rootProject.layout.buildDirectory
        .dir("../../build")
        .get()
rootProject.layout.buildDirectory.value(newBuildDir)

subprojects {
    val newSubprojectBuildDir: Directory = newBuildDir.dir(project.name)
    project.layout.buildDirectory.value(newSubprojectBuildDir)
}
// flutter_unity_widget se compila con Android 34, pero unityLibrary exige 36.
// Se sube el compileSdk del plugin a 36 sin modificar su código.
subprojects {
    val fixUnityPlugin: Project.() -> Unit = {
        if (name == "flutter_unity_widget") {
            extensions.findByType(com.android.build.gradle.LibraryExtension::class.java)
                ?.compileSdk = 36
        }
    }
    if (state.executed) fixUnityPlugin() else afterEvaluate { fixUnityPlugin() }
}
subprojects {
    project.evaluationDependsOn(":app")
}

tasks.register<Delete>("clean") {
    delete(rootProject.layout.buildDirectory)
}
