package dev.anyscreen.client

import android.media.MediaCodec
import android.media.MediaFormat
import android.os.Build
import android.view.Surface
import java.io.ByteArrayOutputStream
import java.io.DataInputStream
import java.net.HttpURLConnection
import java.net.URL
import java.nio.ByteBuffer

/** Receives ASV1 length-prefixed Annex B access units and renders AVC on a Surface. */
class VideoReceiver(
    private val url: URL,
    private val surface: Surface,
    private val report: (String) -> Unit
) {
    @Volatile private var running = true
    @Volatile private var connection: HttpURLConnection? = null
    private val worker = Thread({ receive() }, "AnyScreen-H264")

    fun start() = worker.start()
    fun stop() {
        running = false
        connection?.disconnect()
        worker.interrupt()
    }

    private fun receive() {
        var codec: MediaCodec? = null
        try {
            val socket = (url.openConnection() as HttpURLConnection).apply {
                connectTimeout = 5000
                readTimeout = 15000
                useCaches = false
            }
            connection = socket
            require(socket.responseCode == 200) { "Sunucu H.264 akışını açamadı (HTTP ${socket.responseCode})." }
            DataInputStream(socket.inputStream.buffered()).use { input ->
                val magic = ByteArray(4)
                input.readFully(magic)
                require(magic.contentEquals("ASV1".toByteArray(Charsets.US_ASCII))) { "Bilinmeyen akış biçimi." }
                val width = input.readUnsignedShort()
                val height = input.readUnsignedShort()
                val fps = input.readUnsignedByte()
                require(width > 0 && height > 0 && fps in 1..60) { "Geçersiz görüntü boyutu veya kare hızı." }

                val first = readUnit(input)
                val firstNals = AnnexB.split(first)
                val sps = firstNals.firstOrNull { it.type == 7 }?.bytes
                val pps = firstNals.firstOrNull { it.type == 8 }?.bytes
                require(sps != null && pps != null) { "Kodlayıcı ilk karede SPS/PPS göndermedi." }

                val format = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, width, height).apply {
                    setByteBuffer("csd-0", ByteBuffer.wrap(sps))
                    setByteBuffer("csd-1", ByteBuffer.wrap(pps))
                    if (Build.VERSION.SDK_INT >= 30) setInteger(MediaFormat.KEY_LOW_LATENCY, 1)
                }
                codec = MediaCodec.createDecoderByType(MediaFormat.MIMETYPE_VIDEO_AVC)
                codec!!.configure(format, surface, null, 0)
                codec!!.start()
                report("H.264 görüntü alınıyor: ${width}x${height} @ $fps fps")

                var frameNumber = 0L
                var unit = first
                while (running) {
                    val payload = AnnexB.withoutConfig(unit)
                    if (payload.isNotEmpty()) {
                        queueFrame(codec!!, payload, frameNumber * 1_000_000L / fps)
                        frameNumber++
                    }
                    unit = readUnit(input)
                }
            }
        } catch (error: Exception) {
            if (running) report("Bağlantı kesildi: ${error.message ?: "bilinmeyen hata"}")
        } finally {
            try { codec?.stop() } catch (_: Exception) { }
            codec?.release()
            connection?.disconnect()
            connection = null
        }
    }

    private fun readUnit(input: DataInputStream): ByteArray {
        val length = input.readInt()
        require(length in 1..8_388_608) { "Geçersiz H.264 kare uzunluğu: $length" }
        return ByteArray(length).also { input.readFully(it) }
    }

    private fun queueFrame(codec: MediaCodec, bytes: ByteArray, ptsUs: Long) {
        while (running) {
            val index = codec.dequeueInputBuffer(10_000)
            if (index >= 0) {
                val buffer = codec.getInputBuffer(index) ?: error("Çözücü giriş tamponu yok.")
                require(bytes.size <= buffer.capacity()) { "Kare çözücü tamponuna sığmıyor." }
                buffer.clear()
                buffer.put(bytes)
                codec.queueInputBuffer(index, 0, bytes.size, ptsUs, 0)
                drain(codec)
                return
            }
            drain(codec)
        }
    }

    private fun drain(codec: MediaCodec) {
        val info = MediaCodec.BufferInfo()
        while (true) {
            val index = codec.dequeueOutputBuffer(info, 0)
            if (index < 0) return
            codec.releaseOutputBuffer(index, info.size > 0)
        }
    }
}

private object AnnexB {
    data class Nal(val type: Int, val bytes: ByteArray)

    fun withoutConfig(accessUnit: ByteArray): ByteArray {
        val output = ByteArrayOutputStream()
        for (nal in split(accessUnit))
            if (nal.type != 7 && nal.type != 8 && nal.type != 9) output.write(nal.bytes)
        return output.toByteArray()
    }

    fun split(data: ByteArray): List<Nal> {
        val result = ArrayList<Nal>()
        var start = findStart(data, 0)
        while (start >= 0) {
            val prefix = if (data[start + 2] == 1.toByte()) 3 else 4
            val next = findStart(data, start + prefix)
            val end = if (next < 0) data.size else next
            if (start + prefix < end)
                result.add(Nal(data[start + prefix].toInt() and 0x1f, data.copyOfRange(start, end)))
            start = next
        }
        return result
    }

    private fun findStart(data: ByteArray, from: Int): Int {
        for (i in from until data.size - 3) {
            if (data[i] == 0.toByte() && data[i + 1] == 0.toByte() &&
                (data[i + 2] == 1.toByte() ||
                 (data[i + 2] == 0.toByte() && data[i + 3] == 1.toByte()))) return i
        }
        return -1
    }
}
