# Android H.264 alıcısı

Bu klasörü Android Studio'da proje olarak aç. Android SDK 35, JDK 17 ve Gradle 8.13 gerekir. Bu ortamda Android SDK ve Gradle bulunmadığından Gradle Wrapper dosyaları üretilemedi; Android Studio'da yerel Gradle 8.13 seçebilir veya Gradle kurulu makinede `gradle wrapper --gradle-version 8.13` çalıştırabilirsin. `app` modülünü kurup açtıktan sonra Windows konsolunun verdiği tam bağlantı adresini uygulamadaki kutuya yapıştır.

Windows tarafı `--ffmpeg` ile başlatılmış olmalı ve FFmpeg sürümü `libx264` içermeli. Android alıcısı URL yolunu `/h264` olarak değiştirir. Bu yol henüz Android SDK ile derlenmedi ve gerçek cihazda test edilmedi; hata olursa önce Gradle derlemesini, sonra bağlantı ve MediaCodec günlüklerini inceleyeceğiz.

Bu deneme yalnızca güvenilen yerel ağ için tasarlandı: HTTP akışı şifrelenmez. Paket biçimi: [H264_PROTOCOL.md](../H264_PROTOCOL.md).
