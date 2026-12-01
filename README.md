# CrossApp

Навчальний проєкт з курсу «Крос-платформне програмування». Предметна область — **склад**: товари, партії, залишки та переміщення.

## Лабораторна робота №2

Збір інформації про середовище винесено в бібліотеку `Core`. Метод `EnvironmentInfo.Collect()` повертає запис `EnvironmentReport` з даними про студента, ОС, архітектуру процесу, .NET, RID, каталоги та предметну область. `Cli` підключає бібліотеку через `ProjectReference` і відповідає за обробку аргументів та виведення таблиці або JSON.

`DetectedRid` формується за ОС та архітектурою процесу, а `ReportedRid` повертається середовищем .NET. Для окремих платформ, наприклад Linux musl, вони можуть відрізнятися.

## Структура рішення

```text
CrossApp/
├── CrossApp.sln
├── README.md
├── .gitignore
└── src/
    ├── Core/
    │   ├── Core.csproj
    │   └── EnvironmentInfo.cs
    └── Cli/
        ├── Cli.csproj
        └── Program.cs
```

## Збірка та запуск

Потрібен .NET SDK 9.0. Для збірки Core під .NET 8 також потрібен відповідний targeting pack; на машині перевірки встановлено SDK 8 і 9. Команди виконуйте з каталогу, де розташований `CrossApp.sln`.

Збірка всього рішення:

```bash
dotnet build
```

Запуск із таблицею:

```bash
dotnet run --project src/Cli
```

Запуск із JSON одним рядком:

```bash
dotnet run --project src/Cli -- --json
```

## Multi-targeting

У `Core.csproj` задано `<TargetFrameworks>net8.0;net9.0</TargetFrameworks>`. Бібліотека збирається для обох версій, а консольний застосунок використовує `net9.0`.

Окрема перевірка кожної цільової платформи:

```bash
dotnet build src/Core -f net8.0
dotnet build src/Core -f net9.0
```

## Публікація для macOS ARM64

Self-contained — із середовищем виконання .NET:

```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true -o publish/lab02/osx-arm64/self-contained
```

Framework-dependent — використовує встановлене середовище .NET 9:

```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained false -o publish/lab02/osx-arm64/framework-dependent
```

Результати вимірювання через `du -sk` на macOS після публікації:

| RID | Режим | Розмір на диску | Потрібен встановлений runtime |
| --- | --- | --- | --- |
| osx-arm64 | self-contained | 83 124 КіБ (≈81,2 МіБ) | Ні |
| osx-arm64 | framework-dependent | 180 КіБ | Так, .NET 9 |

Розміри можуть змінюватися залежно від версії .NET та файлової системи. Каталог `publish` виключено з Git.

Запуск із каталогу self-contained публікації (з кореня проєкту):

```bash
cd publish/lab02/osx-arm64/self-contained
./Cli
./Cli --json
```

Запуск framework-dependent публікації (з кореня проєкту):

```bash
cd publish/lab02/osx-arm64/framework-dependent
./Cli
./Cli --json
```

Перевірено: збірку Core для обох цільових платформ, збірку Cli та запуск обох публікацій у табличному й JSON-форматах.

## Лабораторна робота №3

Дані складу описано record-типами `ProductDto` (товар) і `BatchDto` (партія) у `src/Core/Dto`.
Імпорт винесено в `src/Core/Import`: рядок розбирається через switch expression з патернами,
пошкоджені рядки не зупиняють імпорт, а потрапляють у список помилок з номером рядка.

Формат CSV товарів: `sku;name;category;unit;price[;minStock]`, роздільник `;`, UTF-8,
ціна з крапкою (`42.90`), заголовок необов'язковий, рядки `#` — коментарі.
Допустимі категорії: молочне, заморожене, бакалія, напої, овочі.

```bash
dotnet run --project src/Cli                          # data/products.csv (з дефектами)
dotnet run --project src/Cli -- data/clean.csv        # коректний файл без заголовка
dotnet run --project src/Cli -- data/products.json    # JSON-імпорт
dotnet run --project src/Cli -- --invoice             # накладна: рядки product і batch
dotnet run --project src/Cli -- --env                 # відомості про середовище (лаб. 2)
```

## Лабораторна робота №4

Доменна модель у `src/Core/Domain` і `src/Core/Services`:

```text
Warehouse 1 ──── * Product * ──── партії StockBatch   (StockService: категорії складу)
Order     1 ──── * OrderLine * ──── 1 Product
Order.Status: Draft ──Reserve()──► Reserved ──Ship()──► Shipped
              Draft / Reserved ──Cancel()──► Cancelled
```

- `Product` — товар із залишком у партіях; інваріант 0 ≤ резерв ≤ залишок, відвантаження за FEFO;
- `Warehouse` — склад, що приймає лише свої категорії товарів;
- `StockService` — правило двох сутностей: товар розміщується лише на складі своєї категорії;
- `Order` — замовлення клієнта з явним станом і резервуванням «все або нічого».

```bash
dotnet run --project src/Cli -- --domain          # інваріанти Product
dotnet run --project src/Cli -- --domain-import   # data/domain.json → сутності + помилки
dotnet run --project src/Cli -- --warehouse       # категорії складу
dotnet run --project src/Cli -- --order           # стани замовлення
```

## Лабораторна робота №5

Сервісний шар відокремлено від способу зберігання даних:

```text
Cli (Program.cs → StoreFactory) ──► InventoryService ──► IProductStore
                                                          ├── InMemoryProductStore   (словник у пам'яті)
                                                          ├── JsonFileProductStore   (data/store/inventory.json)
                                                          └── CachingProductStore    (декоратор-кеш над будь-яким)
```

- `IProductStore` (`src/Core/Abstractions`) — контракт: `GetAll`, `GetBySku`, `Add`, `Update`, `Remove`;
- `InventoryService` (`src/Core/Services`) отримує сховище через конструктор і не знає жодної реалізації;
- у файл пишеться `ProductStateDto` (картка, резерв, партії), відновлення йде через `Product.FromState` з перевіркою інваріантів;
- конкретні класи сховищ створюються лише в Cli (`StoreFactory`), DI-контейнер не використовується.

```bash
dotnet run --project src/Cli -- --service                 # сховище в пам'яті (дані з data/clean.csv)
dotnet run --project src/Cli -- --service --file          # JSON-файл, дані накопичуються між запусками
dotnet run --project src/Cli -- --service --file --cache  # той самий файл через декоратор-кеш
```

## Лабораторна робота №6

Сервіс повідомляє зовнішній код про кожну успішну зміну стану товару, не знаючи, хто і як ці повідомлення обробляє:

- `InventoryService.StockChanged` — подія `EventHandler<StockChangedEventArgs>` (`src/Core/Events`): вид зміни, артикул, дельта, залишок і резерв після, час;
- подія піднімається одним приватним методом `OnChanged` останнім рядком операції — невдала операція подій не дає;
- `InventoryService.BelowMinimum` — подія типу `Action<Product>`, коли після відвантаження залишок упав нижче мінімуму;
- підписники живуть лише в Cli: локальна функція (консоль + `logs/app.log`) і лямбда-лічильник із замиканням;
- `Search(Func<Product, bool>)` — там, де потрібна відповідь, а не повідомлення.

Додатково: `INotificationSink` з `ConsoleSink`/`FileSink`/`CompositeSink` через конструктор сервісу та `Action<string>? onSkipped` в імпортерах CSV/JSON.

```bash
dotnet run --project src/Cli -- --events           # подія, два підписники, відписка, сценарій відмови
dotnet run --project src/Cli -- --events --file    # те саме над JSON-сховищем
dotnet run --project src/Cli -- --sinks            # INotificationSink через конструктор (logs/changes.log)
dotnet run --project src/Cli                       # імпорт data/products.csv з onSkipped
```

## Лабораторна робота №7

Аналітичні звіти засобами LINQ to Objects. Усі запити — у `src/Core/Reports/ReportService.cs`; вони приймають `IEnumerable<Product>` і повертають `IReadOnlyList` з DTO (`StockLine`, `GroupSummary`, `ValueLine`, `MovementLine`), а не сутності `Product`. У `Program.cs` і `ReportsCli.cs` немає жодного `Where` чи `GroupBy` — лише виклик звіту і вивід. `SampleData` розширено до 18 товарів (`data/catalog.csv`): 4 одиниці виміру, 5 категорій, три позиції з залишком менше 10.

| Метод | Питання | Оператори |
| --- | --- | --- |
| `LowStock(source, threshold)` | яких товарів менше за поріг? | `Where`, `OrderBy`, `ThenBy`, `Select`, `ToList` |
| `TopByQuantity(source, n)` | яких товарів найбільше? | `TopBy` (`OrderByDescending` + `ThenBy` + `Take`), `Select` |
| `ByUnit(source)` | як залишок розподілено за одиницями? | `GroupBy`, `Count`, `Sum`, `OrderByDescending` |
| `ByCategory(source)` | те саме за категоріями | синтаксис запитів `from … group … into … orderby … select` |
| `Totals(source)` | скільки позицій, сума, середнє, максимум? | `ToList`, `Sum`, `Average`, `Max` (іменований кортеж) |
| `TopByValue(source, n)` | на які товари припадає найбільша вартість залишку? | `TopBy`, `Select` |
| `Movements` / `MovementSummary` | які рухи були по товарах? | `Join`, `GroupJoin` з журналом подій `StockChanged` |

```bash
dotnet run --project src/Cli -- report-top        # топ-5 за залишком (стабільний порядок)
dotnet run --project src/Cli -- report-low        # дефіцит: залишок < 10
dotnet run --project src/Cli -- report-groups     # GroupBy за одиницею і за категорією
dotnet run --project src/Cli -- report-sum        # агрегати
dotnet run --project src/Cli -- report-value      # топ-5 за вартістю (додатково)
dotnet run --project src/Cli -- report-demo       # демонстрація відкладеного виконання
dotnet run --project src/Cli -- report-join       # Join і GroupJoin з журналом руху (додатково)
dotnet run --project src/Cli -c Release -- report-bench   # час звітів на 100 000 записів (додатково)
dotnet run --project src/Cli -- report-sum --empty        # порожнє джерело не падає
```

**Коли виконується запит.** `Where`, `OrderBy`, `GroupBy` і `Select` лише описують запит; джерело перебирається, коли викликають `ToList`, `Count()`, `Sum` чи `foreach`. Кожен метод `ReportService` закінчується `ToList`, тому звіт виконується рівно один раз — у момент виклику методу, — і Cli перебирає вже готовий список. У `report-demo` змінна `query = source.Where(p => p.Stock < 10)` ще нічого не містить: перший `query.Count()` дає 3, потім до списку додається скоба із залишком 3, і другий `query.Count()` виконує той самий запит заново, тому дає 4. Після `ToList()` результат зафіксовано: `source.Clear()` робить `query.Count()` рівним 0, а `snapshot.Count` лишається 4.

**Топ-N.** `ThenBy(p => p.Sku, StringComparer.Ordinal)` — другий ключ: SKU-301 і SKU-304 мають однаковий залишок 90, і завдяки йому порядок між ними однаковий за кожного запуску.

**Синтаксис запитів проти методів.** `ByCategory` записано через `from … group … into g … let … orderby … select`: коли в центрі стоїть групування, так читається природніше, а `let` дозволяє порахувати суму один раз. Для `LowStock` і `TopByQuantity` ланцюжок методів зрозуміліший: `Where → OrderBy → ThenBy → Take` читається зліва направо, а `Take` у синтаксисі запитів окремого слова не має.

**Час на 100 000 записів** (`report-bench`, Release, найкращий з 5 запусків): `LowStock` ≈ 7 мс, той самий ланцюжок із `ToList` у середині ≈ 7 мс — проміжний список майже нічого не коштує, бо після `Where` у ньому лише 1 800 елементів. Відчутна різниця з'являється при повторному перебиранні: три виклики `query.Count()` ≈ 21 мс (запит виконується тричі), один `ToList` і три `Count` ≈ 7 мс.

## Лабораторна робота №8

Асинхронний імпорт, кооперативне скасування, доменні винятки і модульні тести Core.

- **Асинхронним став імпорт каталогу** — `IProductImporter.LoadAsync` (`src/Core/Abstractions`) і `JsonProductImporter` (`src/Core/Import`). Це очікування вводу-виводу: файл читається через `FileStream(..., useAsync: true)` і `JsonSerializer.DeserializeAsync`, без `Task.Run`. Сховище (`IProductStore`) і операції сервісу лишились синхронними: вони працюють з даними в пам'яті, чекати там нічого.
- **Токен** проходить увесь ланцюжок: `Cli` (`CancellationTokenSource`) → `InventoryService.ImportAsync(importer, path, ct)` → `LoadAsync(path, ct)` → `DeserializeAsync(..., ct)`; у циклах — `ct.ThrowIfCancellationRequested()`.
- **`DomainException`** (`src/Core/DomainException.cs`) замінила `InvalidOperationException` у бізнес-правилах. Поділ помилок:
  - `ArgumentException` / `ArgumentOutOfRangeException` — некоректний аргумент методу: `Receive(..., -5)`, `Product.Create(..., price: 0)`;
  - `DomainException` — порушення правила складу: резерв понад вільний залишок, прострочена партія, повторний артикул, видалення товару із залишком; у імпорті — поганий запис файлу «Запис 3 (SKU-703): Ціна має бути більшою за нуль» (вихідний `ArgumentException` зберігається в `InnerException`);
  - `JsonException` / `FileNotFoundException` — технічні помилки; `JsonException` загортається в `DomainException` з `InnerException`, а `FileNotFoundException` проходить вище без змін.
- Cli: top-level `await`, `Ctrl+C` через `Console.CancelKeyPress`, таймаут `--timeout=мс`. Порядок `catch`: `OperationCanceledException` → `DomainException` → `FileNotFoundException`.

```bash
dotnet run --project src/Cli -- --import                       # data/import.json → «Імпортовано записів: 17»
dotnet run --project src/Cli -- --import data/broken.json      # «Дані відхилено: Запис 3 (SKU-703): …»
dotnet run --project src/Cli -- --import-big 300000 --timeout=150   # «Імпорт скасовано (таймаут).»
dotnet run --project src/Cli -- --import-big 2000000           # натиснути Ctrl+C під час імпорту
dotnet run --project src/Cli -- --import --progress            # IProgress<int> (додатково)
dotnet run --project src/Cli -- --import --stream              # IAsyncEnumerable (додатково)
```

### Тести

```bash
dotnet test                                                    # Passed: 21
dotnet test --collect:"XPlat Code Coverage"                    # покриття (додатково)
```

`tests/Core.Tests` посилається лише на `Core`. Сховище в тестах — `InMemoryProductStore`, дані — власний `TestData.Items()`; диск використовують лише тести імпорту, і їхні тимчасові файли видаляються у `finally`.

| Тест | Що перевіряє | Очікування |
| --- | --- | --- |
| `Receive_WithNegativeQuantity_Throws_AndKeepsState` | некоректний аргумент | `ArgumentOutOfRangeException`, залишок 10 |
| `Reserve_MoreThanAvailable_ThrowsDomainException_AndKeepsState` | бізнес-правило | `DomainException`, резерв 0 |
| `Register_RaisesStockChangedExactlyOnce` | подія тижня 6 | рівно одна подія `Registered` |
| `FailedOperation_RaisesNoEvent` | невдала операція | жодної події |
| `Remove_WithStock_ThrowsDomainException` | правило сервісу | `DomainException`, товар на місці |
| `Ship_BelowMinimum_RaisesBelowMinimum` | подія `Action<Product>` | сповіщення для SKU-1 |
| `Register_DuplicateSku_ThrowsDomainException` | унікальність артикула | `DomainException` |
| `LowStock_CountsOnlyBelowThreshold` (`[Theory]` ×3) | звіт на кількох порогах | 2 / 0 / 4 |
| `LowStock_IsSortedByQuantity` | сортування дефіциту | TINY, LOW |
| `TopByQuantity_IsDeterministic_OnEqualQuantities` | стабільний топ-N | однаковий порядок для прямого і зворотного джерела |
| `ByUnit_GroupsIgnoringCase` | `GroupBy` з `OrdinalIgnoreCase` | «кг» і «КГ» — одна група |
| `Totals_OnEmptySource_ReturnsZeros_WithoutException` | порожнє джерело | (0, 0, 0, 0) |
| `Totals_CountsAverageAsDouble` | середнє в `double` | 41,4 |
| `ImportAsync_WhenAlreadyCancelled_Throws` | скасований токен | `OperationCanceledException` |
| `LoadAsync_WithBadRecord_…` | поганий запис | `DomainException` «Запис 1», причина в `InnerException` |
| `LoadAsync_WithBrokenJson_…` | зіпсований JSON | `JsonException` усередині |
| `ImportAsync_AddsRecords_AndSecondRunAddsNothing` | імпорт та ідемпотентність | 2, потім 0 |
| `ImportStreamAsync_ReadsSameRecords` | потоковий імпорт | 2 |
| `LinkedTokens_TimeoutCancelsSlowImport` | зв'язані токени | скасування саме таймаутом |

**Покриття** (`XPlat Code Coverage`): 35 % рядків Core. Найкраще покриті сервіси, події, звіти й асинхронний імпорт (64–100 %). Не покриті `EnvironmentInfo` (лабораторна 2), `Order`/`Warehouse`/`StockService` (лабораторна 4), CSV-імпортери (лабораторна 3) і файлове та кешувальне сховища: вони вже перевірені сценаріями Cli в попередніх роботах і не змінювались, а файлове сховище перепишеться на тижнях 9 і 11. Це прийнятно для цієї роботи; тести на сховище варто додати разом із EF Core.

## Лабораторна робота №9

Налаштування читаються з конфігурації, а шляхи будуються лише через `Path.Combine` (пошук `C:\`, `/home/`, `\\` у `src` нічого не знаходить). Пакети `Microsoft.Extensions.Configuration.*` підключено лише до `Cli`; `Core` має звичайний клас `AppOptions` (`src/Core/Configuration`), який `Cli` заповнює через `config.Get<AppOptions>()`.

**Порядок джерел** (пізніше перекриває раніше): `appsettings.json` → `appsettings.{CROSSAPP_ENVIRONMENT}.json` → user-secrets → змінні `CROSSAPP_*` → аргументи `--Ключ:Підключ=значення`. Окремо проста змінна `CROSSAPP_DATA_PATH` перекриває `Storage:DataPath`.

| Ключ | За замовчуванням | Змінна середовища | Призначення |
| --- | --- | --- | --- |
| `EnvironmentName` | Development | `CROSSAPP_EnvironmentName` | назва профілю у виводі |
| `Logging:MinimumLevel` | Information (Development — Debug, Production — Warning) | `CROSSAPP_Logging__MinimumLevel` | які службові рядки друкувати |
| `Storage:DataPath` | `data` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | каталог файлу даних |
| `Storage:FileName` | `items.json` | `CROSSAPP_Storage__FileName` | назва файлу даних |
| `Storage:UseLocalAppData` | false (Production — true) | `CROSSAPP_Storage__UseLocalAppData` | рахувати відносний шлях від LocalApplicationData |
| `Warehouse:DefaultUnit` | `шт` | `CROSSAPP_Warehouse__DefaultUnit` | одиниця для записів імпорту без `unit` |
| `Warehouse:LowStockThreshold` | 10 | `CROSSAPP_Warehouse__LowStockThreshold` | поріг `report-low` |
| `Integration:ApiKey` | — (лише user-secrets або env) | `CROSSAPP_Integration__ApiKey` | секрет; друкується лише «присутній, довжина N» |

**Профілі.** Профіль обирає змінна `CROSSAPP_ENVIRONMENT` (за замовчуванням `Development`):

- **Development** — докладний лог (`Debug`: поточний і базовий каталоги), дані в `src/Cli/bin/Debug/net9.0/data/items.json`, тобто поруч із програмою (`AppContext.BaseDirectory`), а не в поточному каталозі.
- **Production** — лише попередження, дані в каталозі локальних даних користувача (`Environment.SpecialFolder.LocalApplicationData`): macOS — `~/Library/Application Support/CrossApp/data`, Windows — `%LOCALAPPDATA%\CrossApp\data`, Linux — `~/.local/share/CrossApp/data`.

```bash
dotnet run --project src/Cli -- config        # активні ключі, файл даних, наявність ApiKey
dotnet run --project src/Cli -- export        # 18 товарів → файл даних (атомарно: .tmp + File.Move)
dotnet run --project src/Cli -- import-json   # читання файлу назад; зіпсований JSON → «Помилка сховища: …»
cd src/Cli && dotnet run -- import-json       # з іншого каталогу — той самий файл
```

Перевизначення шляху:

```bash
CROSSAPP_DATA_PATH=/tmp/crossapp dotnet run --project src/Cli -- export                 # bash
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -- config
dotnet run --project src/Cli -- export --Storage:FileName=backup.json                   # аргумент
```

```powershell
$env:CROSSAPP_DATA_PATH = "$env:TEMP\crossapp"; dotnet run --project src/Cli -- export   # PowerShell
$env:CROSSAPP_Warehouse__LowStockThreshold = "7"; dotnet run --project src/Cli -- report-low
```

**Секрет.** У `Cli.csproj` закомічено лише `UserSecretsId`, значення — поза репозиторієм:

```bash
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
dotnet user-secrets list --project src/Cli
```

Файл: macOS/Linux — `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`, Windows — `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`. Після `set` `git status` чистий. На сервері замість user-secrets — змінна `CROSSAPP_Integration__ApiKey`.

**Вхідні зразки.** Файли `data/*.csv` і `data/*.json` з репозиторію (зразки імпорту з лабораторних 3–8) під час збирання копіюються в `samples/` поруч із програмою, тому `report-*`, `--import` і `--service` працюють з будь-якого робочого каталогу. Файл даних застосунку створюється під час роботи і в git не потрапляє.

## Лабораторна робота №10

Друга точка входу — `src/Api` (Minimal API). Обидва проєкти, `Cli` і `Api`, використовують той самий `Core`; `Core` не знає ні про HTTP, ні про ASP.NET Core.

```bash
dotnet run --project src/Api                    # http://localhost:5080 (профіль http у launchSettings.json)
dotnet run --project src/Api --urls http://localhost:5080
```

Документація лише в Development: `http://localhost:5080/openapi/v1.json`, UI — `http://localhost:5080/scalar/v1`. Готові запити для всього циклу — у `src/Api/Api.http`.

| Метод | Шлях | Тіло | Коди відповіді |
| --- | --- | --- | --- |
| GET | `/api/products` | — | 200 |
| GET | `/api/products/{sku}` | — | 200, 404 |
| POST | `/api/products` | `SaveProductRequest` | 201 + `Location`, 400, 409 (артикул уже є) |
| PUT | `/api/products/{sku}` | `SaveProductRequest` | 200, 400, 404 |
| DELETE | `/api/products/{sku}` | — | 204, 404, 409 (на складі ще є товар) |
| POST | `/api/products/{sku}/receipts` | `ReceiveRequest` | 200, 400, 404, 409 (партія вже є / прострочена) |
| GET | `/api/products/low-stock?threshold=5` | — | 200 (варіант «Склад») |
| GET | `/api/products/search?search=&page=1&pageSize=20` | — | 200 `{ items, total, page, pageSize }`, 400 (додатково) |
| GET | `/health` | — | 200 `{ "status": "ok" }` |

```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"SKU-100","name":"Цемент М400","category":"будматеріали","unit":"мішок","price":215.5,"minStock":10}'
curl -i http://localhost:5080/api/products/SKU-100
curl -i -X POST http://localhost:5080/api/products/SKU-100/receipts -H "Content-Type: application/json" -d '{"batchNo":"П-1","quantity":40}'
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"","name":"X","category":"a","unit":"","price":-1}'
curl -i -X DELETE http://localhost:5080/api/products/SKU-100
```

**DTO окремо від сутності.** Клієнт отримує `ProductResponse` і надсилає `SaveProductRequest` (`src/Api/Contracts`). `Product` має партії, резерв і методи зміни стану. Якби він серіалізувався напряму, кожне перейменування всередині домену змінювало б JSON і ламало клієнтів. До того ж `Product` не можна десеріалізувати: у нього приватний конструктор і get-only поля.

**Помилки.** Усі помилки повертаються у форматі `ProblemDetails` (RFC 9457):

- валідація — 400 `ValidationProblem` зі словником `errors` за полями;
- порожнє тіло або `"price":"abc"` — теж 400;
- відсутній товар — 404;
- `DomainException` — 409 через `DomainExceptionHandler`;
- інші винятки — 500 без stack trace.

**Час життя сервісів.** `IProductStore` — **Singleton**: один словник на весь процес, інакше дані зникали б після кожного запиту. Тому `InMemoryProductStore` тепер потокобезпечний (`lock`). `InventoryService` — **Scoped**: свій екземпляр на HTTP-запит, тож підписки на його події не накопичуються. **Transient** не знадобився: дешевих сервісів без стану, які треба створювати на кожне звернення, тут немає. На тижні 11 сховище стане Scoped `EfCatalogStore`, бо DbContext не потокобезпечний; маршрути при цьому не зміняться.

```bash
dotnet test     # Core.Tests: 23, Api.Tests: 6 (WebApplicationFactory, без мережі)
```

## Лабораторна робота №11

Api зберігає дані в SQLite через EF Core. Окремий сервер БД не потрібен: уся база — один файл `src/Api/data/app.db`.

```text
Core            — домен і IProductStore; жодного пакета EF
Infrastructure  → Core: AppDbContext, ProductRow / BatchRow, EfProductStore, Migrations/
Api             → Core, Infrastructure: AddDbContext + AddScoped<IProductStore, EfProductStore>
```

Маршрути й DTO тижня 10 не змінились — змінилась лише реєстрація сховища в `Program.cs`.

**Схема.**

- `Products`: `Sku` (TEXT, PK, ≤ 32), `Name` (≤ 200), `Category` (≤ 50, індекс), `Unit` (≤ 20), `Price` (decimal 12,2), `MinStock`, `Reserved`.
- `Batches`: `Id` (PK, autoincrement), `ProductSku` (FK → `Products.Sku`, `ON DELETE CASCADE`), `BatchNo`, `Quantity` (скільки надійшло), `Remaining` (скільки лишилось), `ExpiryDate`, `ReceivedAt`; унікальний індекс (`ProductSku`, `BatchNo`).

Повністю відвантажена партія лишається рядком з `Remaining = 0` як журнал надходжень. До домену `Product` потрапляють лише партії із залишком, і саме через `Product.FromState`, тобто з перевіркою інваріантів.

**Міграції.** Інструмент `dotnet-ef` 9 закріплено локально (`.config/dotnet-tools.json`), глобально ставити нічого не треба:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
sqlite3 src/Api/data/app.db ".tables"     # Batches  Products  __EFMigrationsHistory  __EFMigrationsLock
```

У Development `Program.cs` сам застосовує міграції під час старту (`Database.Migrate()`).

**Рядок підключення** — ключ `ConnectionStrings:AppDb` (`src/Api/appsettings.json`, за замовчуванням `Data Source=data/app.db`). Відносний шлях рахується від `ContentRootPath`, тому `dotnet run` з будь-якого каталогу відкриває той самий файл. Перевизначення: `ConnectionStrings__AppDb="Data Source=/tmp/test.db"`.

**Скинути БД.** Видалити `src/Api/data/app.db` (або `dotnet ef database drop`) і виконати `database update` чи просто запустити Api — схема відтвориться з міграцій без змін у коді. Файли `*.db`, `*.db-shm`, `*.db-wal` у `.gitignore`, `Migrations/` — у git.

**Чому міграції, а не `EnsureCreated`.** `EnsureCreated` створює схему один раз і не вміє її змінювати. Коли додасться поле, довелося б видаляти БД разом із даними. Міграція — це версія схеми з методами `Up`/`Down`. `__EFMigrationsHistory` пам'ятає, які версії вже застосовано, тому `database update` доганяє будь-яку копію БД до поточного стану коду.
