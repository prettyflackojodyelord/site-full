(function () {
  "use strict";

  const root = document.getElementById("customer-orders");
  const form = document.getElementById("orders-token-form");
  const key = "znanie-order-keys-v1";
  const money = value => new Intl.NumberFormat("ru-RU").format(value) + " ₽";
  const escape = value => String(value).replaceAll("&", "&amp;").replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");

  async function load() {
    let tokens;
    try {
      tokens = JSON.parse(localStorage.getItem(key) || "[]");
      if (!Array.isArray(tokens)) throw new Error("invalid list");
    } catch {
      root.innerHTML = '<div class="empty-state"><h2>Не удалось открыть список заказов</h2><p>Проверьте доступ браузера к сохранённым данным.</p></div>';
      return;
    }

    tokens = [...new Set(tokens.filter(token => typeof token === "string" &&
      /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(token)))];
    if (!tokens.length) {
      root.innerHTML = '<div class="empty-state"><h2>Заказов пока нет</h2><p>Оформите заказ, и он появится здесь.</p><a class="button" href="/catalog">Перейти в каталог</a></div>';
      return;
    }

    try {
      const orders = [];
      for (let offset = 0; offset < tokens.length; offset += 100) {
        const data = new FormData(form);
        data.set("tokens", JSON.stringify(tokens.slice(offset, offset + 100)));
        const response = await fetch("/orders", { method: "POST", body: data, cache: "no-store" });
        if (!response.ok) throw new Error("request failed");
        orders.push(...await response.json());
      }
      orders.sort((a, b) => b.number - a.number);
      if (!orders.length) {
        root.innerHTML = '<div class="empty-state"><h2>Заказов пока нет</h2><p>Оформленные заказы появятся здесь.</p><a class="button" href="/catalog">Перейти в каталог</a></div>';
        return;
      }
      root.innerHTML = orders.map(order => {
        const date = new Date(order.createdAt).toLocaleDateString("ru-RU", {
          day: "numeric", month: "long", year: "numeric"
        });
        return `<article class="content-card customer-order">
          <div class="customer-order__head"><div><p class="eyebrow">${escape(date)}</p>
            <h2>Заказ № ${escape(order.number)}</h2></div>
            <span class="customer-order__status">${escape(order.status)}</span></div>
          <div class="customer-order__items">${order.items.map(item =>
            `<div class="summary-row"><span>${escape(item.title)} × ${escape(item.quantity)}</span>
              <strong>${money(item.unitPrice * item.quantity)}</strong></div>`).join("")}</div>
          <div class="summary-row"><span>Доставка</span><strong>${order.delivery ? money(order.delivery) : "Бесплатно"}</strong></div>
          <div class="summary-row summary-row--total"><span>Итого</span><strong>${money(order.total)}</strong></div>
        </article>`;
      }).join("");
    } catch {
      root.innerHTML = '<div class="empty-state"><h2>Не удалось загрузить заказы</h2><p>Проверьте подключение и обновите страницу.</p><button class="button" type="button" id="orders-retry">Повторить</button></div>';
      document.getElementById("orders-retry").addEventListener("click", load);
    }
  }

  load();
})();
