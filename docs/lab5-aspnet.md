# Лабораторная работа №5 на ASP.NET Core

Лаба про инфоблоки и компонент `bitrix:news.list`. У нас — свои «инфоблоки» в SQLite и серверный компонент со сменными шаблонами.

## Что требовалось и как сделано

| Битрикс | У нас |
|---|---|
| Тип инфоблока (`lab_content`) | Поле `ContentBlock.Type` |
| Инфоблок (`social_links`, `home_banners`) | Строка в таблице `ContentBlocks` (`Code`, `Name`) |
| Элемент инфоблока | Строка в `ContentItems` (`Title`, `ImagePath`, `SortOrder`, `IsActive`) |
| Свойства элемента (`LINK`, `ICON_CLASS`) | Таблица `ContentItemProperties` (`Code`, `Value`) |
| `PREVIEW_PICTURE` | Поле `ContentItems.ImagePath` |
| `bitrix:news.list` с параметрами | `ContentListViewComponent` с теми же по смыслу параметрами |
| `IBLOCK_TYPE` / `IBLOCK_ID` | `type` / `code` |
| `NEWS_COUNT` | `count` |
| `SORT_BY1`, `SORT_ORDER1` | `sortBy` (`sort`, `name`, `created`), `order` (`asc`/`desc`) |
| `PROPERTY_CODE` | свойства читаются все, шаблон берёт `LINK` и `ICON_CLASS` |
| Шаблон компонента `news.list/social/template.php` | `Pages/Shared/Components/ContentList/Social.cshtml` |
| Шаблон компонента `news.list/banners/template.php` | `Pages/Shared/Components/ContentList/Banners.cshtml` |
| Второй аргумент `IncludeComponent` = имя папки шаблона | Параметр `template` = имя `.cshtml` |
| `CACHE_TYPE` / `CACHE_TIME` | Параметры принимаются, кеш не используется: данные читаются из БД на каждый запрос |
| Сброс кеша | Не нужен |
| Админка инфоблоков | `/admin/content` |

## Что добавлено

**Данные**

- `Data/ContentBlock.cs` — инфоблок: тип, код, название, описание, порядок, активность.
- `Data/ContentItem.cs` — элемент: заголовок, подпись, картинка, порядок, активность.
- `Data/ContentItemProperty.cs` — свойство элемента (ключ-значение).
- `Data/StoreDbContext.cs` — три новых `DbSet` и настройки связей.
- `Data/SchemaUpgrader.cs` — создаёт таблицы контента в уже существующей базе (пока нет миграций).
- `Data/DatabaseSeeder.cs` — начальные инфоблоки и элементы.

**Компонент**

- `ViewComponents/ContentListViewComponent.cs` — аналог `news.list`.
- `ViewComponents/ContentListViewModel.cs` — данные для шаблонов.
- `Pages/Shared/Components/ContentList/Default.cshtml` — базовый шаблон.
- `Pages/Shared/Components/ContentList/Social.cshtml` — соцсети.
- `Pages/Shared/Components/ContentList/Banners.cshtml` — баннеры.

**Вывод на сайте**

- `Templates/znanie/_Header.cshtml` — верхняя полоса шапки с соцсетями (компонент, шаблон `social`).
- `Pages/Index.cshtml` — секция баннеров на главной (компонент, шаблон `banners`).
- `wwwroot/templates/znanie/template_styles.css` — стили соцсетей и баннеров.

**Админка**

- `Pages/Admin/Content/Index` — список инфоблоков и создание нового.
- `Pages/Admin/Content/Block` (`/admin/content/{code}`) — элементы: добавление, скрытие, удаление.
- `Pages/Admin/Content/Edit` (`/admin/content/{code}/edit/{id}`) — правка элемента и свойств.
- `Pages/Admin/_AdminLayout.cshtml` — пункт меню «Контент».
- `Pages/Admin/Index.cshtml` — плитка «Контент».

## Начальные данные

Инфоблок `social_links` (тип `lab_content`): ВКонтакте, Telegram, YouTube, Дзен — со свойствами `LINK` и `ICON_CLASS`.

Инфоблок `home_banners`: три карточки книг с картинкой и ссылкой на страницу товара.

## Как проверить

1. Открыть `http://localhost:5005/` — в верхней полосе шапки соцсети, под блоком преимуществ три баннера.
2. `/admin` → вход → **Контент**.
3. Открыть «Социальные сети» → добавить элемент «Тест» со ссылкой → обновить главную: пункт появился.
4. Изменить название или ссылку → на главной меняется. Скрыть → исчезает. Удалить → удаляется.
5. Открыть «Баннеры» → изменить картинку или ссылку у элемента → на главной обновилось.
6. Проверить, что в админке видны свойства: ссылка и CSS-класс.

## Связь баннера с книгой

В элементе инфоблока есть поле **«Книга из каталога»**. Если выбрать книгу:

- название подставляется в поле «Название» сразу при выборе;
- сохраняется свойство `BOOK_ID`;
- ссылка и картинка при выводе берутся из каталога, а не из ручных полей;
- если позже поменять обложку или цену книги, баннер обновится сам.

Если книга не выбрана, ссылка и картинка задаются вручную — это нужно для соцсетей и произвольных баннеров. У старых баннеров `BOOK_ID` проставляется автоматически при старте по ссылке вида `/site/product.html?id=…`.

## Оговорки

- Загрузка файлов пока не сделана: картинка задаётся путём (`assets/covers/1984.jpg` или `/site/...`). Появится вместе с разделом книг.
- Кеш компонента не реализован: при текущем объёме данных он не нужен, а свежесть важнее скорости.
- Таблицы контента добавляются в существующую базу через `SchemaUpgrader`: `EnsureCreated()` этого не умеет. Когда перейдём на миграции EF Core, класс можно удалить.
