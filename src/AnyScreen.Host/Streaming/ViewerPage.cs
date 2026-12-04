namespace AnyScreen.Host.Streaming;

internal static class ViewerPage
{
    public const string Html = """
<!doctype html>
<html lang="tr">
<head>
  <meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
  <title>AnyScreen - Yansıt</title>
  <style>
    html,body{margin:0;width:100%;height:100%;background:#10131a;color:white;font:16px system-ui}
    main{height:100%;display:flex;align-items:center;justify-content:center}
    img{max-width:100vw;max-height:100vh;object-fit:contain}
    #status{position:fixed;top:12px;left:12px;padding:7px 10px;background:#151a23cc;border-radius:8px}
  </style>
</head>
<body><div id="status">Bağlanıyor...</div><main><img id="screen" alt="Windows ekranı"></main>
<script>
  const screen = document.getElementById('screen');
  const status = document.getElementById('status');
  const source = '/stream' + location.search;
  let connected = false;
  let retryTimer = null;
  let deadline = null;

  function retry(message) {
    if (retryTimer !== null) return;
    connected = false;
    clearTimeout(deadline);
    status.hidden = false;
    status.textContent = message;
    retryTimer = setTimeout(() => { retryTimer = null; connect(); }, 1500);
    screen.removeAttribute('src');
  }

  function connect() {
    connected = false;
    status.hidden = false;
    status.textContent = 'Bağlanıyor...';
    screen.src = source + '&attempt=' + Date.now();
    deadline = setTimeout(() => { if (!connected) retry('Bağlantı kurulamadı. Yeniden deneniyor...'); }, 8000);
  }

  screen.onload = () => {
    connected = true;
    clearTimeout(deadline);
    status.textContent = 'Yansıtılıyor';
    setTimeout(() => { if (connected) status.hidden = true; }, 2000);
  };
  screen.onerror = () => retry('Akış kesildi. Yeniden bağlanıyor...');

  setInterval(async () => {
    if (!connected || retryTimer !== null) return;
    try {
      const response = await fetch('/status' + location.search, {cache: 'no-store'});
      if (!response.ok) throw new Error('Durum alınamadı');
      const state = await response.json();
      if (!state.active || Date.now() - state.lastFrameUnixMs > 10000)
        retry('Akış durdu. Yeniden bağlanıyor...');
    } catch { retry('Bağlantı koptu. Yeniden bağlanıyor...'); }
  }, 5000);

  connect();
</script></body></html>
""";
}
