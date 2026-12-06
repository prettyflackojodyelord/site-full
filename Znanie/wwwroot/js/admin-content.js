// Подставляет название книги в поле «Название», когда в форме выбирают книгу из каталога.
(function () {
  "use strict";

  const select = document.getElementById("Input_BookId");
  const title = document.getElementById("Input_Title");
  if (!select || !title) {
    return;
  }

  select.addEventListener("change", function () {
    const option = select.selectedOptions[0];
    if (!option || !option.value) {
      return;
    }

    title.value = option.dataset.title || "";
    title.dispatchEvent(new Event("input", { bubbles: true }));
  });
})();
