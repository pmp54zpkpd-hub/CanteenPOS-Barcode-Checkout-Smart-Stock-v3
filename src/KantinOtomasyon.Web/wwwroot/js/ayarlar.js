(function () {
  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + " TL";
  }

  async function loadSettings() {
    var s = await KantinApi.get("/Settings");
    document.getElementById("defaultMarkup").value = Number(s.defaultMarkup || 1.5);
    document.getElementById("markupHint").textContent = "Kayıtlı: ×" + Number(s.defaultMarkup || 1.5);
    document.getElementById("openingCash").value = Number(s.openingCash || 0).toFixed(2);
    document.getElementById("openingHint").textContent =
      "Kayıtlı: " + money(s.openingCash || 0);
  }

  async function loadPools() {
    var rows = await KantinApi.get("/PricePools");
    var body = document.getElementById("poolBody");
    body.innerHTML = "";
    if (!rows.length) {
      body.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-3">Henüz havuz yok</td></tr>';
      return;
    }
    rows.forEach(function (p) {
      var tr = document.createElement("tr");
      tr.innerHTML =
        "<td>" + (p.name || "—") + "</td>" +
        "<td>" + money(p.basePrice) + "</td>" +
        "<td>" + (p.basketCount || 0) + "</td>" +
        "<td>" + (p.isActive ? "Aktif" : "Pasif") + "</td>" +
        '<td class="text-end">' +
          (p.isActive
            ? '<button type="button" class="btn btn-sm btn-outline-danger" data-del="' + p.id + '">Pasifleştir</button>'
            : "") +
        "</td>";
      body.appendChild(tr);
    });
  }

  document.getElementById("btnSaveMarkup").addEventListener("click", async function () {
    var m = parseFloat(document.getElementById("defaultMarkup").value);
    if (!Number.isFinite(m) || m <= 0) {
      alert("Çarpan 0'dan büyük olmalı.");
      return;
    }
    try {
      await KantinApi.put("/Settings", { defaultMarkup: m });
      await loadSettings();
      alert("Çarpan kaydedildi.");
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnSaveOpening").addEventListener("click", async function () {
    var o = parseFloat(document.getElementById("openingCash").value);
    if (!Number.isFinite(o) || o < 0) {
      alert("Başlangıç kasa 0 veya daha büyük olmalı.");
      return;
    }
    try {
      await KantinApi.put("/Settings", { openingCash: o });
      await loadSettings();
      alert("Başlangıç kasa kaydedildi.");
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnAddPool").addEventListener("click", async function () {
    var name = document.getElementById("poolName").value.trim();
    var base = parseFloat(document.getElementById("poolBase").value);
    var baskets = parseInt(document.getElementById("poolBaskets").value, 10);
    if (!name) { alert("Havuz adı gir."); return; }
    if (!Number.isFinite(base) || base <= 0) { alert("Taban fiyat gir."); return; }
    if (!Number.isFinite(baskets) || baskets <= 0) { alert("Sepet sayısı gir."); return; }
    try {
      await KantinApi.post("/PricePools", {
        name: name,
        basePrice: base,
        basketCount: baskets,
        isActive: true
      });
      document.getElementById("poolName").value = "";
      document.getElementById("poolBase").value = "";
      await loadPools();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("poolBody").addEventListener("click", async function (e) {
    var btn = e.target.closest("[data-del]");
    if (!btn) return;
    if (!confirm("Bu havuzu pasifleştir?")) return;
    try {
      await KantinApi.del("/PricePools/" + btn.getAttribute("data-del"));
      await loadPools();
    } catch (err) {
      alert(err.message);
    }
  });

  loadSettings().catch(function (e) { alert(e.message); });
  loadPools().catch(function (e) { alert(e.message); });
})();
