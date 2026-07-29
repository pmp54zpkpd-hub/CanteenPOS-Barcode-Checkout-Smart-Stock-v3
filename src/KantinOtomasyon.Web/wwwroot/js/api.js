window.KantinApi = (function () {
  const base = () => window.API_URL || "http://localhost:5027/api";

  async function request(path, options = {}) {
    const res = await fetch(`${base()}${path}`, {
      headers: { "Content-Type": "application/json", ...(options.headers || {}) },
      ...options
    });
    const text = await res.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = { Message: text }; }
    if (!res.ok) {
      const msg = data?.Message || data?.message || res.statusText || "İstek başarısız";
      const err = new Error(msg);
      err.status = res.status;
      err.data = data;
      throw err;
    }
    return data;
  }

  return {
    get: (path) => request(path),
    post: (path, body) => request(path, { method: "POST", body: JSON.stringify(body) }),
    put: (path, body) => request(path, { method: "PUT", body: JSON.stringify(body) }),
    del: (path) => request(path, { method: "DELETE" })
  };
})();
