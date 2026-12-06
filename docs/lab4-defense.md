# ЛБ4: шпаргалка для защиты

## 1. Что говорить в начале (30 секунд)

«Сайт книжного магазина “Знание”. По требованиям можно любой стек, мы взяли ASP.NET Core 8: Razor Pages для страниц, Entity Framework Core для работы с базой, SQLite как базу. Лаба №4 — это шаблон сайта: общая шапка, подвал, подключение стилей и меню. В Битриксе это `header.php`/`footer.php` и `bitrix:menu`, у нас — Razor-шаблон и компонент меню, пункты которого лежат в базе и редактируются в админке».

## 2. Демонстрация по шагам (5–7 минут)

| Шаг | Что открыть | Что сказать |
|---|---|---|
| 1 | `http://localhost:5005/` | Главная собрана шаблоном: шапка, меню, подвал. Карточки книг пришли из SQLite. |
| 2 | ПКМ → «Просмотр кода» | В `<head>` ссылки на `/templates/znanie/template_styles.css` и `/templates/znanie/scripts.js` — это аналог `ShowHead()`. |
| 3 | `Znanie/Templates/znanie/` | `description.json` (аналог `description.php`), `_Layout.cshtml`, `_Header.cshtml`, `_Footer.cshtml`. |
| 4 | `_Layout.cshtml` | `ViewData["Title"]` — аналог `ShowTitle()`; циклы по `Assets.Css`/`Assets.Js` — аналог `ShowHead()`. |
| 5 | `_Header.cshtml` | `Component.InvokeAsync("Menu", new { type = "header_nav" })` — аналог `bitrix:menu` с `ROOT_MENU_TYPE`. |
| 6 | `MenuViewComponent.cs` | Компонент берёт пункты из таблицы `MenuItems` по типу меню. |
| 7 | `http://localhost:5005/admin` | Без входа — редирект на `/account/login`. Вход: `admin` / `znanie-admin-2026`. |
| 8 | `/admin/menu` | Добавить пункт «Тест» с типом `header_nav`, ссылкой `/test`. |
| 9 | `http://localhost:5005/` | Пункт уже в шапке. Скрыть/удалить — исчезает. Кеш чистить не надо. |
| 10 | `/admin/templates` | Шаблон «Знание — основной шаблон» активен. Аналог «Шаблон сайта» в настройках сайта Битрикса. |

## 3. Карта соответствий (если спросят «а где у вас…»)

| Битрикс | ASP.NET Core | Файл |
|---|---|---|
| `local/templates/<id>/` | `Templates/<id>/` + `wwwroot/templates/<id>/` | — |
| `description.php` | `description.json` | `Templates/znanie/description.json` |
| `header.php` | `_Header.cshtml` + каркас | `Templates/znanie/_Header.cshtml`, `_Layout.cshtml` |
| `footer.php` | `_Footer.cshtml` | `Templates/znanie/_Footer.cshtml` |
| `B_PROLOG_INCLUDED` | не нужен | Razor-файлы не открываются по URL |
| `ShowTitle()` | `ViewData["Title"]` | `_Layout.cshtml` |
| `ShowHead()` | вывод `AssetManager.Css/Js` | `_Layout.cshtml` |
| `Asset::addCss/addJs` | `AssetManager.AddCss/AddJs` | `Services/AssetManager.cs` |
| `SITE_TEMPLATE_PATH` | `TemplateInfo.AssetsPath` | `Services/TemplateRegistry.cs` |
| `bitrix:menu` | `MenuViewComponent` | `ViewComponents/MenuViewComponent.cs` |
| шаблон компонента меню | Razor-представление | `Pages/Shared/Components/Menu/Default.cshtml` |
| назначение шаблона сайту | `SiteSettings["site.template"]` | `/admin/templates`, `Pages/_ViewStart.cshtml` |
| меню в админке | таблица `MenuItems` | `/admin/menu` |
| сброс кеша | не нужен | данные читаются из БД на каждый запрос |

## 4. Вероятные вопросы и короткие ответы

**Почему не Битрикс?**
В требованиях к собственному стеку разрешён любой стек (Laravel, Django, Node и др.). Мы выбрали ASP.NET Core, потому что серверная часть на C# и уже был прототип магазина.

**Что такое Razor Pages?**
Страницы ASP.NET Core: HTML-разметка плюс C# прямо в `.cshtml`. Сервер собирает готовый HTML и отдаёт браузеру.

**Где хранятся данные?**
В SQLite, один файл `Znanie/znanie.db`. Таблицы: `Books`, `MenuItems`, `SiteSettings`, `StaffUsers`. Смотреть можно в DB Browser for SQLite.

**Откуда взялись книги?**
При первом запуске база создаётся и заполняется из `Data/books.json` — 31 книга. Потом читается уже из базы.

**Как подключены стили и скрипты?**
Через `AssetManager`: шаблон регистрирует пути, `_Layout` выводит их в `<head>` и перед `</body>`. Это и есть аналог `Asset::addCss`/`ShowHead`.

**Почему меню не пропадает после перезапуска?**
Оно в базе (`MenuItems`), а не в файле.

**Как назначается шаблон?**
`_ViewStart.cshtml` спрашивает у `TemplateService` активный шаблон из `SiteSettings` и подставляет его `_Layout.cshtml`. Сменить можно на `/admin/templates`.

**Как защищена админка?**
Cookie-аутентификация: при входе ставится cookie `znanie.staff`. В `Program.cs` стоит `AuthorizeFolder("/Admin")` — анонимного доступа нет. Пароли хранятся хешем PBKDF2-SHA256.

**Что будет, если открыть `/Templates/znanie/_Header.cshtml` напрямую?**
404: это серверный файл, он компилируется, а не отдаётся как статика.

**Почему у части страниц старая шапка?**
Пока на шаблон перенесена главная. Остальные разделы `/site/*.html` — статическая копия, их переносим на следующих лабах. Это осознанный промежуточный шаг.

**А требования по PDF выполняются?**
Частично: авторизация админа есть, меню и шаблон управляются из админки, каталог из 31 книги есть, карточка товара есть, данные в БД. Добавление/редактирование книг, новости, форма обратной связи и загрузка изображений — следующие этапы.

## 5. Команды

```powershell
# запуск
cd "C:\Users\rpash\OneDrive\Рабочий стол\проект маджидович\site-full-main\Znanie"
dotnet run --urls "http://localhost:5005"

# если порт занят
Get-NetTCPConnection -LocalPort 5005 -State Listen | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }

# пересоздать базу с нуля (осторожно: данные пропадут)
Remove-Item znanie.db*
```

Логин: `admin`, пароль: `znanie-admin-2026` (`appsettings.json` → `Staff:SeedAdminPassword`).

## 6. Если что-то пошло не так

| Симптом | Причина | Что делать |
|---|---|---|
| 500 при старте, «нет ни одного шаблона» | нет `Templates/znanie/description.json` | проверить файл и каталог |
| Меню пустое | у пунктов тип не совпадает с компонентом или они скрыты | `/admin/menu`, сверить тип `header_nav` |
| Стили не применились | неверный путь в `AssetManager` | проверить `/templates/znanie/template_styles.css` |
| После правки `.cshtml` ничего не изменилось | Razor компилируется при сборке | перезапустить `dotnet run` |
| `/admin` открывается без входа | не подключён `AuthorizeFolder` | проверить `Program.cs` |
