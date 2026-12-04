package dev.anyscreen.client

import android.app.Activity
import android.os.Bundle
import android.view.SurfaceHolder
import android.view.SurfaceView
import android.widget.Button
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.TextView
import java.net.URI

class MainActivity : Activity(), SurfaceHolder.Callback {
    private lateinit var address: EditText
    private lateinit var status: TextView
    private lateinit var preview: SurfaceView
    private var receiver: VideoReceiver? = null
    private var sessionGeneration = 0

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val root = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        address = EditText(this).apply {
            hint = "Windows konsolundaki http://.../?token=... adresi"
            isSingleLine = true
        }
        status = TextView(this).apply { text = "Adres girip Bağlan'a bas." }
        val controls = LinearLayout(this)
        val connect = Button(this).apply {
            text = "Bağlan"
            setOnClickListener { connect() }
        }
        val stop = Button(this).apply {
            text = "Durdur"
            setOnClickListener { stopReceiver() }
        }
        controls.addView(connect)
        controls.addView(stop)
        preview = SurfaceView(this)
        preview.holder.addCallback(this)
        root.addView(address)
        root.addView(controls)
        root.addView(status)
        root.addView(preview, LinearLayout.LayoutParams(-1, 0, 1f))
        setContentView(root)
    }

    private fun connect() {
        if (!preview.holder.surface.isValid) { status.text = "Ekran hazır değil."; return }
        val url = try {
            val supplied = URI(address.text.toString().trim())
            require(supplied.scheme == "http" && supplied.host != null && supplied.rawQuery?.contains("token=") == true)
            URI("http", supplied.rawAuthority, "/h264", supplied.rawQuery, null).toURL()
        } catch (_: Exception) {
            status.text = "Konsoldaki tam bağlantı adresini gir."
            return
        }
        stopReceiver()
        val generation = ++sessionGeneration
        val next = VideoReceiver(url, preview.holder.surface) { message ->
            runOnUiThread { if (sessionGeneration == generation) status.text = message }
        }
        receiver = next
        status.text = "Bağlanıyor..."
        next.start()
    }

    private fun stopReceiver() {
        sessionGeneration++
        receiver?.stop()
        receiver = null
        if (::status.isInitialized) status.text = "Durduruldu."
    }

    override fun surfaceCreated(holder: SurfaceHolder) = Unit
    override fun surfaceChanged(holder: SurfaceHolder, format: Int, width: Int, height: Int) = Unit
    override fun surfaceDestroyed(holder: SurfaceHolder) { stopReceiver() }
    override fun onDestroy() { stopReceiver(); super.onDestroy() }
}
