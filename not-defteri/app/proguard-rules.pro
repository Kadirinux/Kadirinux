# JNA ve Vosk yerel koddan yansıma ile çağrılır.
-keep class com.sun.jna.** { *; }
-keep class org.vosk.** { *; }
-keep class net.zetetic.database.** { *; }
-dontwarn java.awt.**
# PDFBox'ın isteğe bağlı JPEG2000 çözücüsü pakete dahil değildir.
-dontwarn com.gemalto.jp2.**
