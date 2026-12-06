# Лабораторная работа №4 на ASP.NET Core

В лабе №4 шаблон сайта делается на «1С-Битрикс». У нас другой стек — ASP.NET Core + Razor Pages + EF Core + SQLite, — поэтому ниже та же задача, решённая нашими средствами.

## Что требовалось и как это сделано

| Битрикс | У нас |
|---|---|
| `local/templates/<id>/` | `Templates/<id>/` — описание и разметка шаблона, `wwwroot/templates/<id>/` — CSS и JS |
| `description.php` | `Templates/<id>/description.json` (`name`, `description`, `version`, `author`) |
| `header.php` | `Templates/znanie/_Header.cshtml` + общий каркас `_Layout.cshtml` |
| `footer.php` | `Templates/znanie/_Footer.cshtml` |
| Проверка `B_PROLOG_INCLUDED` | Не нужна: `.cshtml` — серверные файлы, напрямую по URL не открываются |
| `$APPLICATION->ShowTitle()` | `ViewData["Title"]` в `_Layout.cshtml` |
| `$APPLICATION->ShowHead()` | Вывод очереди `AssetManager.Css` / `AssetManager.Js` в `_Layout.cshtml` |
| `\Bitrix\Main\Page\Asset::addCss/addJs` | `Services/AssetManager.cs` — `AddCss(path, order)` / `AddJs(path, order)` |
| `SITE_TEMPLATE_PATH` | `TemplateInfo.AssetsPath` (`/templates/<id>`) |
| `bitrix:menu` + `ROOT_MENU_TYPE` | `MenuViewComponent` + параметр `type`; пункты хранятся в таблице `MenuItems` |
| Свой шаблон компонента меню (`components/bitrix/menu/custom/template.php`) | `Pages/Shared/Components/Menu/Default.cshtml` |
| Назначение шаблона сайту в админке | `SiteSettings["site.template"]` + страница `/admin/templates` |
| Меню в админке (Контент → Структура → Меню) | Страница `/admin/menu`: типы меню, пункты, порядок, скрытие |
| Сброс кеша после правок | Не нужен: меню и шаблон читаются из базы на каждый запрос, `/api/catalog.js` отдаётся с `no-store` |

## Что добавлено в проект

**Данные и сервисы**

- `Data/MenuItem.cs` — пункт меню: тип, заголовок, ссылка, порядок, активность, CSS-класс.
- `Data/SiteSetting.cs` — настройки сайта в формате «ключ — значение».
- `Data/StaffUser.cs` — учётная запись сотрудника.
- `Data/DatabaseSeeder.cs` — начальное заполнение: книги, меню `header_nav` и `mobile_pages`, активный шаблон, администратор.
- `Services/AssetManager.cs` — очередь CSS/JS (аналог `Asset`).
- `Services/TemplateRegistry.cs` — сканирует `Templates/*/description.json`.
- `Services/TemplateService.cs` — активный шаблон из базы, смена шаблона.
- `Services/StaffPasswordHasher.cs` — PBKDF2-SHA256 для паролей.

**Шаблон**

- `Templates/znanie/description.json`, `_Layout.cshtml`, `_Header.cshtml`, `_Footer.cshtml`.
- `wwwroot/templates/znanie/template_styles.css`, `scripts.js`.
- `Templates/_ViewImports.cshtml` — подключает Tag Helpers для файлов шаблона (нужно, потому что каталог лежит вне `Pages/`).

**Компонент меню**

- `ViewComponents/MenuViewComponent.cs`, `ViewComponents/MenuViewModel.cs`.
- `Pages/Shared/Components/Menu/Default.cshtml` — разметка меню; текущая страница получает `aria-current="page"`.

**Витрина**

- `Pages/Index.cshtml` — главная теперь Razor-страница: шапка, подвал и меню из шаблона, подборки книг из SQLite (22 карточки), жанры из `Data/genres.json`.
- `Pages/Shared/_BookCard.cshtml` — карточка книги для серверного вывода.
- `Pages/_ViewStart.cshtml` — подставляет активный шаблон всем страницам.

**Админка**

- `Pages/Account/Login.cshtml`, `Logout.cshtml` — вход и выход.
- `Pages/Admin/` — обзор, `/admin/menu` (список, добавление, правка, скрытие, удаление), `/admin/templates` (список и активация шаблона).
- `Pages/Admin/_AdminLayout.cshtml`, `wwwroot/css/admin.css` — оформление админки.

**Защита**

- `Program.cs`: cookie-аутентификация `znanie.staff`, `AuthorizeFolder("/Admin")` — весь раздел `/admin` закрыт, анонимного доступа нет.

## Как проверить (по шагам лабы)

1. Запустить приложение:
   ```powershell
   cd Znanie
   dotnet run --urls "http://localhost:5005"
   ```
2. Открыть `http://localhost:5005/` — витрина с шапкой, меню, подвалом. В исходном коде страницы есть ссылки на `/templates/znanie/template_styles.css` и `/templates/znanie/scripts.js`.
3. Открыть `http://localhost:5005/admin` — без входа перекинет на `/account/login`.
4. Войти: логин `admin`, пароль `znanie-admin-2026` (задаётся в `appsettings.json` → `Staff:SeedAdminPassword` до первого запуска базы).
5. `/admin/menu` — добавить пункт с типом `header_nav`, обновить главную: пункт появился в шапке. Скрыть или удалить — исчез.
6. `/admin/templates` — виден шаблон «Знание — основной шаблон», отмечен активным.
7. Проверить, что статическая копия не сломалась: `http://localhost:5005/site/main.html`, `/api/catalog.js`.

## Проверено

Автотестом пройдено: главная отдаёт 200 и 22 карточки, анонимный `/admin` редиректит на вход, неверный пароль даёт ошибку, вход работает, добавление/правка/скрытие/удаление пункта меню сразу отражается на витрине, `/admin/templates` показывает активный шаблон, статические страницы и API живы.

## Важные оговорки

- База создаётся через `EnsureCreated()`. После добавления новых таблиц (`MenuItems`, `SiteSettings`, `StaffUsers`) старый `znanie.db` не обновится сам — его пришлось пересоздать, резервная копия лежит рядом: `znanie.db.backup-*`. Дальше нужны миграции EF Core.
- Пароль администратора по умолчанию — учебный. Перед публикацией его нужно сменить (или завести пользователей в базе с хешем из `StaffPasswordHasher`).
- Статическая версия в `wwwroot/site/` осталась как есть; главная теперь Razor-страница, остальные разделы витрины пока статические. Переносить их будем по мере следующих лабораторных.
- Вложенность меню (`MAX_LEVEL`) пока не реализована: параметр принимается компонентом, но дерево не строится.
