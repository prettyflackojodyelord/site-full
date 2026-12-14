/* Поведение шаблона «Знание»: мобильное меню, прокрутка подборок,
   кнопка «наверх», счётчики корзины и избранного, добавление книги в корзину. */
(function () {
  "use strict";

  const CART_KEY = "znanie-cart-v1";
  const FAVORITES_KEY = "znanie-favorites-v1";

  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

  function readJSON(key, fallback) {
    try {
      const value = JSON.parse(localStorage.getItem(key));
      return value ?? fallback;
    } catch (error) {
      return fallback;
    }
  }

  function writeJSON(key, value) {
    localStorage.setItem(key, JSON.stringify(value));
  }

  function getCart() {
    const cart = readJSON(CART_KEY, {});
    return cart && typeof cart === "object" && !Array.isArray(cart) ? cart : {};
  }

  function getFavorites() {
    const favorites = readJSON(FAVORITES_KEY, []);
    return Array.isArray(favorites) ? favorites : [];
  }

  function updateCounters() {
    const cartCount = Object.values(getCart()).reduce((total, quantity) => total + Number(quantity || 0), 0);
    $$("[data-cart-count]").forEach((node) => { node.textContent = String(cartCount); });
    $$("[data-favorites-count]").forEach((node) => { node.textContent = String(getFavorites().length); });
  }

  function syncFavorites() {
    const favorites = getFavorites();
    $$("[data-favorite]").forEach((button) => {
      const active = favorites.includes(button.dataset.favorite);
      button.setAttribute("aria-pressed", String(active));
      if (button.closest(".product-actions")) button.textContent = active ? "В избранном" : "В избранное";
      button.setAttribute("aria-label", active ? "Удалить из избранного" : "Добавить в избранное");
    });
  }

  function showToast(message) {
    let region = $(".toast-region");
    if (!region) {
      region = document.createElement("div");
      region.className = "toast-region";
      document.body.appendChild(region);
    }
    const toast = document.createElement("div");
    toast.className = "toast";
    toast.textContent = message;
    region.appendChild(toast);
    requestAnimationFrame(() => toast.classList.add("is-visible"));
    setTimeout(() => {
      toast.classList.remove("is-visible");
      setTimeout(() => toast.remove(), 250);
    }, 2600);
  }

  function initMenuToggle() {
    const button = $("[data-menu-toggle]");
    const nav = $("#site-nav");
    if (!button || !nav) return;
    button.addEventListener("click", () => {
      const isOpen = nav.classList.toggle("is-open");
      button.setAttribute("aria-expanded", String(isOpen));
      button.setAttribute("aria-label", isOpen ? "Закрыть меню" : "Открыть меню");
    });
  }

  function initRails() {
    $$("[data-rail-direction]").forEach((button) => {
      button.addEventListener("click", () => {
        const rail = document.getElementById(button.dataset.railTarget);
        const direction = button.dataset.railDirection === "next" ? 1 : -1;
        rail?.scrollBy({ left: direction * Math.min(720, rail.clientWidth * 0.8), behavior: "smooth" });
      });
    });
  }

  function initBackToTop() {
    const link = $(".back-to-top");
    if (!link) return;
    const update = () => { link.hidden = window.scrollY < 400; };
    window.addEventListener("scroll", update, { passive: true });
    update();
  }

  function initActions() {
    document.addEventListener("click", (event) => {
      const addButton = event.target.closest("[data-add-cart]");
      if (addButton) {
        const cart = getCart();
        const id = addButton.dataset.addCart;
        cart[id] = Number(cart[id] || 0) + 1;
        writeJSON(CART_KEY, cart);
        updateCounters();
        showToast("Книга добавлена в корзину");
        return;
      }

      const favoriteButton = event.target.closest("[data-favorite]");
      if (favoriteButton) {
        const favorites = getFavorites();
        const id = favoriteButton.dataset.favorite;
        const index = favorites.indexOf(id);
        if (index >= 0) {
          favorites.splice(index, 1);
        } else {
          favorites.push(id);
        }
        writeJSON(FAVORITES_KEY, favorites);
        syncFavorites();
        updateCounters();
        showToast(index >= 0 ? "Удалено из избранного" : "Добавлено в избранное");
      }
    });
  }

  document.addEventListener("DOMContentLoaded", () => {
    document.addEventListener("catalog:updated", syncFavorites);
    window.addEventListener("pageshow", () => { syncFavorites(); updateCounters(); });
    initMenuToggle();
    initRails();
    initBackToTop();
    initActions();
    syncFavorites();
    updateCounters();
  });
})();
