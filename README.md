# Berdates

[Задачі](https://github.com/EpileptikKid/Berdates/issues) · [Етапи](https://github.com/EpileptikKid/Berdates/milestones) · [Беклог](Documentation/05-Backlog/Product-Backlog.md) · [План розробки](Documentation/04-Production/Production-Roadmap.md) · [Перевірки GitHub Actions](https://github.com/EpileptikKid/Berdates/actions/workflows/sample.yml)

Україномовна гра про знайомства у Бердичеві. У сцені **«Перша зустріч»** Лада питає Ярину про вечір на березі. Відповіді залежать від того, де побувала Ярина та що вона бачила. У кожному випадку можна розпитати Ладу про її улюблену лавку.

Зараз доступна коротка розмова на тлі стилізованої 3D-набережної. Камера нерухома. Поки триває розробка прогулянки, її результат можна задати перед відповіддю. Лада дізнається про побачений Яриною захід, тільки якщо Ярина сама про нього розповість. Пам’ять діє в межах однієї зустрічі. Повтор починає нову розмову з тим самим варіантом прогулянки.

## Як зіграти

У репозиторії зберігається вихідний код. Щоб запустити сцену з GitHub, [відкрий каталог `Game` в Unity Hub](#як-зібрати-з-вихідного-коду). Готові збірки та кеші Unity виключено з Git.

У зібраній версії для Windows x64 відкрий `Builds\Windows\Berdates.exe`. Залиш поруч із ним файли та каталоги збірки. Якщо маєш ZIP, розпакуй його повністю. Для запуску гри Unity не потрібна.

| Дія | Керування |
| --- | --- |
| Ярина оминула берег. Можна запитати про місце | `F1` перед відповіддю |
| Ярина була на березі вдень. Можна згадати човник на лавці | `F2` перед відповіддю |
| Ярина бачила захід. Можна розповісти про нього або змінити тему | `F3` перед відповіддю, початковий варіант |
| Відповісти | Клацнути репліку або натиснути `1` чи `2` в основному ряду клавіатури |
| Відкрити повідомлення й повторити зустріч | Клацнути відповідну кнопку або натиснути `Enter` на виділеній кнопці |
| Вийти зі збірки | `Esc` |

## Як зібрати з вихідного коду

```powershell
git clone https://github.com/EpileptikKid/Berdates.git
Set-Location Berdates
```

На Windows потрібні Git у PATH, .NET SDK 11 та Unity **6000.7.1f1** із підтримкою Windows x64 Mono. Перший імпорт потребує мережі для отримання [Ink](https://github.com/inkle/ink-unity-integration/tree/73cc147969899710843f473fdb06cea0e4d50fed). Пакети зафіксовані у [manifest.json](Game/Packages/manifest.json) та [packages-lock.json](Game/Packages/packages-lock.json).

Через Unity Hub додай каталог `Game`. Відкрий [FirstEncounter.unity](Game/Assets/Berdates/Sample/FirstEncounter.unity) та натисни Play. Щоб зібрати гру через меню редактора, вибери **Berdates → Build Windows Sample**.

Для автоматичної перевірки закрий цей проєкт у редакторі. Запусти в PowerShell з кореня репозиторію одну з команд.

```powershell
.\Tools\Check.ps1 -Step Core
.\Tools\Check.ps1 -Step All
.\Tools\Check.ps1 -Step Frames
```

- `Core` компілює ядро без Unity та Ink і перевіряє діалог, особистий досвід і знання окремих персонажів. Ці тести також запускає [GitHub Actions](.github/workflows/sample.yml).
- `All` послідовно виконує `Core`, `EditMode`, `PlayMode`, `Build` і `Player`. Кожен етап можна запустити окремо. Збірка потрапляє до `Builds\Windows`. Тест `Player` автоматично проходить чотири [контрольні випадки](Documentation/05-Backlog/Product-Backlog.md#US-03) й закриває гру.
- `Frames` додатково зберігає кадри вибору (`Skipped.png`, `Daytime.png`, `Encounter.png`) та повідомлень (`sketch.png`, `visit.png`, `sunset.png`) в `Artifacts`. Читабельність тексту перевіряємо візуально.
- Якщо Unity встановлено в іншому місці, додай параметр `-UnityPath` із повним шляхом до `Unity.exe`.

## Де змінювати гру

| Частина | Відповідальність |
| --- | --- |
| [Сценарій](Game/Assets/Berdates/Sample/FirstEncounter.ink) | Текст і розгалуження. Зберігай теги `id`, `speaker` і `message` та налаштування головної історії у `.ink.meta` |
| [Core](Game/Assets/Berdates/Runtime/Core) | Знімок поточної репліки, перевірка версії вибору й [пам’ять про прогулянку](Game/Assets/Berdates/Runtime/Core/BankMemory.cs) |
| [Adapters](Game/Assets/Berdates/Runtime/Adapters) | Перехід від ідентифікаторів до індексів Ink, читання наступного кроку |
| [Unity](Game/Assets/Berdates/Runtime/Unity) | Показ діалогу через UI Toolkit, керування і побудова тимчасової набережної |
| [Тести](Game/Assets/Berdates/Tests) | Компіляція сценарію, зміст відповідей і проходження сцени |
| [План](Documentation/05-Backlog/Product-Backlog.md) | Задачі, залежності й критерії приймання |
| [Перша перевірка](Documentation/09-Development/Sprint-01.md) | Межі прототипу, результати та наступне рішення |

## Межі публічного прикладу

У Sample використані вигадані імена, авторські репліки й умовна геометрія. Внутрішні матеріали, сирі фото, листування, ключі та придбані ресурси зберігаємо поза робочим деревом. Перед комітом перевіряємо перелік файлів через `git diff --cached --name-only`. Збірки й кеші лишаються локальними. У Git входять код, вихідні дані Sample, відповідні `.meta`, конфігурація й документація.
