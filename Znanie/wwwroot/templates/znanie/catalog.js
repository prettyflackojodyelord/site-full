// Ссылки и GET-форма работают сами по себе. Для быстрых изменений заменяем только выдачу.
(() => {
  const form = document.getElementById("catalog-filters");
  const sort = document.getElementById("catalog-sort");
  const grid = document.getElementById("catalog-grid");
  const ranges = form.querySelector("details");
  const small = matchMedia("(max-width: 860px)");
  small.addEventListener("change", () => { if (!small.matches) ranges.open = true; });
  if (small.matches && !ranges.querySelector("input[value]:not([value=''])")) {
    ranges.open = false;
  }
  let timer, pending;
  function refreshLinks() {
    const query = new URLSearchParams(new FormData(form));
    for (const [key, value] of [...query]) {
      if (!value || (key === "Sort" && value === "rating-desc")) query.delete(key);
    }
    const suffix = query.size ? "?" + query : "";
    for (const a of form.querySelectorAll("[data-section]")) a.href = a.dataset.section + suffix;
    return form.action + suffix;
  }
  function update(delay) {
    clearTimeout(timer);
    pending?.abort();
    grid.removeAttribute("aria-busy");
    if (!form.checkValidity()) return;
    const url = refreshLinks();
    timer = setTimeout(async () => {
      const controller = new AbortController();
      pending = controller;
      grid.setAttribute("aria-busy", "true");
      try {
        const response = await fetch(url, {
          signal: controller.signal, headers: { "X-Catalog-Results": "1" }
        });
        if (!response.ok) throw new Error("Ошибка загрузки каталога");
        const fragment = new DOMParser().parseFromString(await response.text(), "text/html");
        if (controller.signal.aborted) return;
        grid.replaceChildren(...fragment.getElementById("catalog-grid").children);
        document.getElementById("catalog-count").textContent = fragment.getElementById("catalog-count").textContent;
        history.replaceState(null, "", url);
        document.dispatchEvent(new Event("catalog:updated"));
      } catch (error) {
        if (!controller.signal.aborted) location.assign(url);
      } finally {
        if (!controller.signal.aborted) grid.removeAttribute("aria-busy");
      }
    }, delay);
  }
  form.addEventListener("input", () => update(180));
  sort.addEventListener("change", () => update(0));
  form.addEventListener("submit", event => { event.preventDefault(); update(0); });
})();
