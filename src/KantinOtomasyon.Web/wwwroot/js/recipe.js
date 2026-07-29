(function () {
  let products = [];

  function ingredientRow(selectedId = "", qty = 1) {
    const options = products
      .filter(p => !p.isRecipeProduct)
      .map(p => {
        const label = p.barcode ? `${p.name} (${p.barcode})` : p.name;
        return `<option value="${p.id}" ${String(p.id) === String(selectedId) ? "selected" : ""}>${label}</option>`;
      })
      .join("");
    const wrap = document.createElement("div");
    wrap.className = "row g-2 align-items-end mb-2 ingredient-row";
    wrap.innerHTML = `
      <div class="col-7">
        <label class="form-label small">Hammadde</label>
        <select class="form-select ingredient-id">${options || '<option value="">Önce hammadde stoğu gir</option>'}</select>
      </div>
      <div class="col-3">
        <label class="form-label small">Kaç birim?</label>
        <input type="number" class="form-control ingredient-qty" min="0.01" step="0.01" value="${qty}" placeholder="2" />
      </div>
      <div class="col-2">
        <button type="button" class="btn btn-outline-danger w-100 btn-remove">×</button>
      </div>`;
    wrap.querySelector(".btn-remove").addEventListener("click", () => wrap.remove());
    return wrap;
  }

  function addRow() {
    document.getElementById("ingredientRows").appendChild(ingredientRow());
  }

  async function load() {
    products = await KantinApi.get("/Products");
    const recipes = await KantinApi.get("/ProductRecipes");
    const list = document.getElementById("recipeList");
    list.innerHTML = "";

    const byParent = {};
    recipes.forEach(r => {
      const pid = r.parentProductId;
      if (!byParent[pid]) byParent[pid] = { product: r.parentProduct, lines: [] };
      byParent[pid].lines.push(r);
    });

    const keys = Object.keys(byParent);
    if (!keys.length) {
      list.innerHTML = `<li class="list-group-item text-muted">Henüz reçete yok.</li>`;
    } else {
      keys.forEach(pid => {
        const g = byParent[pid];
        const name = g.product?.name || `#${pid}`;
        const barcode = g.product?.barcode ? ` · ${g.product.barcode}` : "";
        const price = g.product?.price != null ? ` · ${Number(g.product.price).toFixed(2)} TL` : "";
        const lines = g.lines.map(l => {
          const iname = l.ingredientProduct?.name || l.ingredientName || l.ingredientProductId;
          return `${iname}: ${l.quantityNeeded}`;
        }).join(" · ");
        const li = document.createElement("li");
        li.className = "list-group-item d-flex justify-content-between align-items-start gap-2";
        li.innerHTML = `
          <div>
            <div class="fw-semibold">${name}${barcode}${price}</div>
            <small class="text-muted">Stok: ${lines}</small>
          </div>
          <button type="button" class="btn btn-sm btn-outline-danger flex-shrink-0" data-del-recipe="${pid}" data-name="${name}">Sil</button>`;
        list.appendChild(li);
      });
    }

    document.getElementById("ingredientRows").innerHTML = "";
    addRow();
  }

  document.getElementById("btnAddIngredient").addEventListener("click", addRow);

  document.getElementById("recipeList").addEventListener("click", async (e) => {
    const btn = e.target.closest("[data-del-recipe]");
    if (!btn) return;
    const id = btn.getAttribute("data-del-recipe");
    const name = btn.getAttribute("data-name");
    if (!confirm(`"${name}" reçetesini silmek istiyor musun?`)) return;
    try {
      const res = await KantinApi.del(`/ProductRecipes/${id}`);
      alert(res.message || res.Message || "Silindi");
      await load();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnSaveRecipe").addEventListener("click", async () => {
    const name = (document.getElementById("recipeName")?.value || "").trim();
    const barcode = (document.getElementById("recipeBarcode")?.value || "").trim();
    const price = parseFloat(document.getElementById("recipePrice")?.value);
    const rows = [...document.querySelectorAll(".ingredient-row")];
    const ingredients = rows.map(r => ({
      ingredientProductId: parseInt(r.querySelector(".ingredient-id").value, 10),
      quantityNeeded: parseFloat(r.querySelector(".ingredient-qty").value) || 0
    })).filter(x => x.ingredientProductId && x.quantityNeeded > 0);

    if (!name) { alert("Ürün adı gerekli."); return; }
    if (!barcode) { alert("Barkodu sen yazmalısın."); return; }
    if (!Number.isFinite(price) || price <= 0) { alert("Satış fiyatını sen yazmalısın (etiket)."); return; }
    if (!ingredients.length) {
      alert("En az bir hammadde ve miktar gir (sadece stok düşümü için).");
      return;
    }

    try {
      const res = await KantinApi.post("/ProductRecipes", {
        name,
        barcode,
        price,
        isQuickSale: false,
        buttonColor: "#fd7e14",
        ingredients
      });
      alert(`Kaydedildi.\nBarkod: ${res.product?.barcode || barcode}\nFiyat: ${(res.product?.price ?? price).toFixed?.(2) || price} TL`);
      document.getElementById("recipeName").value = "";
      document.getElementById("recipeBarcode").value = "";
      document.getElementById("recipePrice").value = "";
      await load();
    } catch (err) {
      alert("Hata: " + err.message);
    }
  });

  load().catch(err => alert("Yükleme hatası: " + err.message));
})();
