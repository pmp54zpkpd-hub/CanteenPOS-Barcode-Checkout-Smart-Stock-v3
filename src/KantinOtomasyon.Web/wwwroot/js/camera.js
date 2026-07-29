/**
 * Kantin barkod kamera - basit ve stabil
 */
window.KantinCamera = (function () {
  function resolveHtml5() {
    if (typeof Html5Qrcode !== "undefined") return Html5Qrcode;
    if (window.Html5Qrcode) return window.Html5Qrcode;
    if (window.__Html5QrcodeLibrary__ && window.__Html5QrcodeLibrary__.Html5Qrcode) {
      window.Html5Qrcode = window.__Html5QrcodeLibrary__.Html5Qrcode;
      return window.Html5Qrcode;
    }
    return null;
  }

  function isSecureOk() {
    var h = location.hostname;
    return window.isSecureContext === true || h === "localhost" || h === "127.0.0.1";
  }

  function create(opts) {
    var Html5 = null;
    var scanner = null;
    var running = false;
    var starting = false;
    var lastScan = "";
    var lastScanAt = 0;
    var debounceMs = opts.debounceMs || 1600;

    function setStatus(t) {
      if (opts.statusEl) opts.statusEl.textContent = t || "";
    }

    function setButtons(isOn) {
      if (opts.startBtn) opts.startBtn.classList.toggle("d-none", isOn);
      if (opts.stopBtn) opts.stopBtn.classList.toggle("d-none", !isOn);
      if (opts.boxEl) {
        opts.boxEl.style.minHeight = isOn ? "260px" : "0";
        opts.boxEl.style.width = "100%";
      }
    }

    async function cleanup() {
      if (!scanner) {
        running = false;
        return;
      }
      try { await scanner.stop(); } catch (e) {}
      try { await scanner.clear(); } catch (e) {}
      scanner = null;
      running = false;
    }

    async function start() {
      if (running || starting) return;
      starting = true;
      setStatus("Kamera aciliyor...");

      try {
        if (!isSecureOk()) {
          setStatus("Kamera icin http://localhost:5011 kullan (veya telefonda https://IP:7159).");
          return;
        }

        Html5 = resolveHtml5();
        if (!Html5) {
          setStatus("Kamera kutuphanesi yok. Ctrl+F5 ile yenile.");
          return;
        }

        await cleanup();
        setButtons(false);
        if (opts.boxEl) {
          opts.boxEl.style.minHeight = "260px";
          opts.boxEl.style.width = "100%";
        }

        // DOM hazir olsun
        await new Promise(function (r) { setTimeout(r, 50); });

        scanner = new Html5(opts.elementId);
        var config = {
          fps: 10,
          qrbox: function (viewW, viewH) {
            var w = Math.min(250, Math.floor(viewW * 0.8));
            var h = Math.min(150, Math.floor(viewH * 0.5));
            return { width: Math.max(120, w), height: Math.max(80, h) };
          }
        };

        var onOk = function (text) {
          var now = Date.now();
          if (text === lastScan && now - lastScanAt < debounceMs) return;
          lastScan = text;
          lastScanAt = now;
          if (opts.onScan) opts.onScan(text);
        };

        // 1) Once cihaz listesi
        var started = false;
        var lastErr = null;
        try {
          var cams = await Html5.getCameras();
          if (cams && cams.length) {
            // Oncelik: son kamera (coklukla harici/arka), yoksa ilk
            var order = cams.slice().reverse();
            for (var i = 0; i < order.length; i++) {
              try {
                await scanner.start(order[i].id, config, onOk, function () {});
                started = true;
                break;
              } catch (e1) {
                lastErr = e1;
                try { await scanner.stop(); } catch (e) {}
                try { await scanner.clear(); } catch (e) {}
                scanner = new Html5(opts.elementId);
              }
            }
          }
        } catch (eCam) {
          lastErr = eCam;
        }

        // 2) facingMode yedekleri (laptop on kamera = user)
        if (!started) {
          var modes = ["user", "environment"];
          for (var m = 0; m < modes.length; m++) {
            try {
              if (!scanner) scanner = new Html5(opts.elementId);
              await scanner.start({ facingMode: modes[m] }, config, onOk, function () {});
              started = true;
              break;
            } catch (e2) {
              lastErr = e2;
              try { await scanner.stop(); } catch (e) {}
              try { await scanner.clear(); } catch (e) {}
              scanner = null;
            }
          }
        }

        if (!started) {
          var msg = (lastErr && (lastErr.message || lastErr.name)) || "bilinmeyen hata";
          throw new Error(msg);
        }

        running = true;
        setButtons(true);
        setStatus("Kamera acik — barkodu tut");
      } catch (err) {
        console.error("Kamera:", err);
        await cleanup();
        setButtons(false);
        var msg = (err && err.message) ? err.message : String(err);
        if (/NotAllowed|Permission|Denied/i.test(msg)) {
          setStatus("Kamera izni yok. Adres cubugundaki kilit/kamera ikonundan izin ver.");
        } else if (/NotFound|DevicesNotFound|Requested device not found/i.test(msg)) {
          setStatus("Kamera bulunamadi. Baska bir kamera takili mi?");
        } else if (/NotReadable|TrackStart|in use/i.test(msg)) {
          setStatus("Kamera baska uygulamada acik. Zoom/Teams kapatip tekrar dene.");
        } else {
          setStatus("Kamera acilamadi: " + msg);
        }
      } finally {
        starting = false;
      }
    }

    async function stop() {
      starting = false;
      await cleanup();
      setButtons(false);
      setStatus("");
    }

    if (opts.startBtn) {
      opts.startBtn.addEventListener("click", function (e) {
        e.preventDefault();
        start();
      });
    }
    if (opts.stopBtn) {
      opts.stopBtn.addEventListener("click", function (e) {
        e.preventDefault();
        stop();
      });
    }
    window.addEventListener("pagehide", function () { stop(); });

    return { start: start, stop: stop };
  }

  return { create: create, resolveHtml5: resolveHtml5 };
})();
