import java.security.MessageDigest

plugins {
    alias(libs.plugins.android.application)
    alias(libs.plugins.kotlin.android)
    alias(libs.plugins.kotlin.compose)
    alias(libs.plugins.kotlin.serialization)
    alias(libs.plugins.ksp)
    alias(libs.plugins.hilt)
}

android {
    namespace = "com.kadirinux.notdefteri"
    compileSdk = 36

    defaultConfig {
        applicationId = "com.kadirinux.notdefteri"
        minSdk = 26
        targetSdk = 36
        versionCode = 1
        versionName = "1.0.0"
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
        // Vosk'un 64 bit kütüphaneleri 16 KB bellek sayfasını destekler; x86_64 yalnızca emülatör için.
        ndk { abiFilters += listOf("arm64-v8a", "armeabi-v7a", "x86_64") }
    }

    buildTypes {
        release {
            isMinifyEnabled = true
            isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "proguard-rules.pro")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    buildFeatures {
        compose = true
        buildConfig = true
    }

    testOptions { unitTests.isIncludeAndroidResources = true }
    packaging { resources.excludes += setOf("META-INF/{AL2.0,LGPL2.1}", "META-INF/DEPENDENCIES") }
    lint { disable += setOf("GradleDependency", "AndroidGradlePluginVersion", "OldTargetApi") }
}

kotlin {
    compilerOptions {
        jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17)
        optIn.addAll(
            "androidx.compose.material3.ExperimentalMaterial3Api",
            "androidx.compose.foundation.layout.ExperimentalLayoutApi",
            "androidx.compose.foundation.ExperimentalFoundationApi",
        )
    }
}

ksp { arg("room.schemaLocation", "$projectDir/schemas") }

/**
 * Konuşma tanıma modellerini DERLEME sırasında indirip APK'ya gömer.
 * Uygulamanın kendisi internet izni istemediği için model çalışma anında indirilemez.
 */
abstract class DownloadSpeechModels : DefaultTask() {
    @get:Input abstract val models: MapProperty<String, String>
    @get:Input abstract val baseUrl: Property<String>
    @get:OutputDirectory abstract val outputDir: DirectoryProperty
    @get:Inject abstract val archives: ArchiveOperations
    @get:Inject abstract val files: FileSystemOperations

    @TaskAction
    fun download() {
        val mismatches = mutableListOf<String>()
        models.get().forEach { (name, expectedHash) ->
            val zip = temporaryDir.resolve("$name.zip")
            uri("${baseUrl.get()}/$name.zip").toURL().openStream().use { input ->
                zip.outputStream().use { input.copyTo(it) }
            }
            val actualHash = MessageDigest.getInstance("SHA-256").digest(zip.readBytes())
                .joinToString("") { "%02x".format(it) }
            // Beklenmeyen bir dosya APK'ya girmesin diye özet sabitlenir.
            if (actualHash != expectedHash) {
                mismatches += "$name: $actualHash"
                return@forEach
            }
            files.copy {
                from(archives.zipTree(zip))
                into(outputDir.dir("speech"))
            }
            // Uygulama, modeli cihaza kopyalarken bu listeyi kullanır (AssetManager.list yavaştır).
            val root = outputDir.dir("speech/$name").get().asFile
            root.resolve("files.txt").writeText(
                root.walkTopDown().filter { it.isFile && it.name != "files.txt" }
                    .map { it.relativeTo(root).invariantSeparatorsPath }.sorted().joinToString("\n"),
            )
            zip.delete()
        }
        check(mismatches.isEmpty()) { "Model SHA-256 değeri uyuşmuyor: $mismatches" }
    }

    private fun uri(value: String) = java.net.URI(value)
}

val downloadSpeechModels by tasks.registering(DownloadSpeechModels::class) {
    baseUrl.set("https://alphacephei.com/vosk/models")
    models.put("vosk-model-small-tr-0.3", "PENDING_TR")
    models.put("vosk-model-small-en-us-0.15", "PENDING_EN")
}

androidComponents {
    onVariants { variant ->
        variant.sources.assets?.addGeneratedSourceDirectory(downloadSpeechModels) { it.outputDir }
    }
}

dependencies {
    implementation(project(":core"))
    implementation(libs.androidx.core.ktx)
    implementation(libs.androidx.appcompat)
    implementation(libs.androidx.activity.compose)
    implementation(libs.androidx.biometric)
    implementation(libs.androidx.exifinterface)
    implementation(libs.androidx.lifecycle.runtime.compose)
    implementation(libs.androidx.lifecycle.viewmodel.compose)
    implementation(libs.androidx.lifecycle.process)
    implementation(libs.androidx.navigation.compose)
    implementation(libs.androidx.datastore)
    implementation(libs.androidx.room.runtime)
    implementation(libs.androidx.room.ktx)
    implementation(libs.androidx.sqlite)
    ksp(libs.androidx.room.compiler)
    implementation(platform(libs.compose.bom))
    implementation(libs.compose.ui)
    implementation(libs.compose.material3)
    implementation(libs.compose.icons)
    implementation(libs.hilt.android)
    implementation(libs.hilt.navigation.compose)
    ksp(libs.hilt.compiler)
    implementation(libs.kotlinx.coroutines.android)
    implementation(libs.sqlcipher)
    implementation(variantOf(libs.vosk) { artifactType("aar") }) { isTransitive = false }
    implementation(variantOf(libs.jna) { artifactType("aar") })
    implementation(libs.pdfbox)

    testImplementation(libs.junit)
    testImplementation(libs.robolectric)
    testImplementation(libs.androidx.test.ext)
    testImplementation(libs.kotlinx.coroutines.test)

    androidTestImplementation(platform(libs.compose.bom))
    androidTestImplementation(libs.compose.ui.test.junit4)
    androidTestImplementation(libs.androidx.test.ext)
    androidTestImplementation(libs.androidx.test.runner)
    debugImplementation(libs.compose.ui.test.manifest)
}
