# Сессия

- Текущее состояние: v2 находится в релизном hardening на worktree `C:\Projects\autorecord\.worktrees\mvp`.
- Что уже есть:
  - WPF-приложение записи встреч, автозапуска/календаря и локальной транскрибации.
  - Запись сохраняется по умолчанию в `Documents\Autorecord`.
  - Публичная транскрибация использует ASR `gigaam-v3-ru-quality` и диаризацию `pyannote-community-1`.
  - `pyannote-community-1` не входит в installer и скачивается пользователем с Hugging Face через token.
  - После остановки записи пользователь выбирает количество спикеров (`Auto`, `1..6`); через 2 минуты без выбора используется `Auto`.
  - Можно вручную выбрать аудиофайл и запустить транскрибацию/диаризацию.
  - История транскрибаций скрыта/не нужна; UI показывает текущий прогресс.
- Последнее изменение:
  - Installer переделан в GUI wizard без чёрного console window:
    - лицензионное соглашение в виде документа;
    - выбор папки установки;
    - экран установки с progress bar;
    - финальный экран с чекбоксом `Открыть Autorecord`.
  - Вкладка `Транскрибация` упрощена:
    - скрыт выбор ASR, вместо него показывается `Модель транскрибации: GigaAM v3`;
    - скрыты строки диаризации/status моделей;
    - скрыты служебные кнопки удаления/проверки/папки моделей;
    - прогресс/статус скачивания показываются только во время активного скачивания;
    - по умолчанию включён только формат `TXT`.
  - Вкладка `О программе` получила кликабельные ссылки.
  - Диалог Hugging Face token обновлён по реальным PNG `hf1.png`–`hf8.png` и кликабельным ссылкам.
  - Publish и public installer пересобраны.
- Предыдущее изменение:
  - Собран самораспаковывающийся installer с релизными моделями: `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`.
  - Размер installer: `857.4 MiB`.
  - В installer входят приложение из текущего publish и модель `gigaam-v3-ru-quality`; `pyannote-community-1` скачивается отдельно пользователем.
  - Public shortcut: `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Добавлена повторяемая сборка installer через `scripts\package-installer.ps1` и `tools\installer\AutorecordInstaller.cs`.
- Более раннее изменение:
  - Из карточки текущей транскрибации удалены progress bar и строка `Прогресс: N%`.
  - Остался только список этапов: чтение файла, диаризация, транскрибация, сохранение транскрипта.
  - Этапы показывают состояния `ожидает`, `выполняется`, `готово`, `ошибка`, `отменено`.
  - Publish-версия пересобрана: `C:\Projects\autorecord\.worktrees\mvp\artifacts\publish\Autorecord\Autorecord.App.exe`.
  - Корневой ярлык `C:\Projects\autorecord\Autorecord.lnk` ведёт на свежий publish exe.
- Проверка:
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 391 tests passed.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln -c Release --no-restore` — без предупреждений и ошибок.
  - `scripts\publish.ps1` успешно пересобрал self-contained win-x64 build.
  - `scripts\package-installer.ps1 -SkipPublish` успешно пересобрал installer.
  - Installer stub проверен как `Windows GUI` subsystem.
  - Installer payload проверен: внутри есть `Autorecord.App.exe` и bundled модель `gigaam-v3-ru-quality`; Parakeet и `pyannote-community-1` отсутствуют.
  - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` указывает на актуальный installer.
- С чего продолжать:
  - Проверить новый GUI installer на чистой/тестовой установке.
  - Проверить скачивание `pyannote-community-1` через Hugging Face token.
  - Запустить через `C:\Projects\autorecord\Autorecord.lnk` и проверить, что карточка показывает только этапы без линии прогресса.
  - Также проверить retry аварийного `.recording.wav`, если эта задача ещё не обработана.

## Sync 2026-05-14

- Последнее изменение:
  - Recorder теперь сохраняет отдельные технические WAV-дорожки рядом с итоговым MP3:
    - `*.mic.wav` — микрофонные input sources;
    - `*.system.wav` — системные render loopback sources;
    - итоговый `*.mp3` остается combined mix.
  - Во время записи используются временные файлы `*.recording.wav`, `*.mic.recording.wav`, `*.system.recording.wav`, затем они финализируются рядом с MP3.
  - `AudioFileSavedEventArgs` передает optional пути `MicrophoneTrackPath` и `SystemTrackPath`.
  - Транскрипционный pipeline пока не переключался на эти дорожки; автотранскрибация продолжает брать saved combined MP3 и `GigaAM v3`.
- Проверка:
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 381 tests passed.
  - Targeted `NaudioWavRecorderTests` — 21 tests passed.
- Ограничение:
  - `scripts\publish.ps1` не завершился, потому что запущенный `Autorecord.App` из publish-папки блокирует DLL:
    - PID `21728`;
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\publish\Autorecord\Autorecord.App.exe`.
  - Принудительно процесс не закрывался, чтобы не оборвать возможную запись.
- С чего продолжать:
  - Закрыть запущенный Autorecord через tray/окно.
  - Повторить `powershell -ExecutionPolicy Bypass -File scripts\publish.ps1`.
  - Сделать короткую тестовую запись и проверить наличие `*.mp3`, `*.mic.wav`, `*.system.wav`.

## Sync 2026-05-14

- Текущее состояние после закрытия приложения:
  - `scripts\publish.ps1` успешно пересобрал publish:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\publish\Autorecord\Autorecord.App.exe`;
    - GigaAM worker и Pyannote Community worker скопированы в publish.
  - `C:\Projects\autorecord\Autorecord.lnk` указывает на актуальный publish exe.
  - Publish exe smoke-запущен с `--minimized`; процесс стартовал, затем был завершен после проверки.
  - Installer пересобран на свежем publish, затем заменен public release сборкой без `pyannote-community-1`:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`;
    - актуальный размер `857.4 MiB`;
    - payload marker `AUTORECORD_PAYLOAD_V1` корректный;
    - payload содержит app, workers и bundled модель `gigaam-v3-ru-quality`.
  - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` указывает на актуальный setup exe.
- Проверка:
  - Targeted `NaudioWavRecorderTests` — 21/21 passed.
  - Реальная запись из GUI не запускалась автоматически, чтобы не создавать пользовательскую аудиозапись без контроля.
- С чего продолжать:
  - Запустить `C:\Projects\autorecord\Autorecord.lnk`.
  - Сделать короткую запись и проверить рядом с MP3 файлы `*.mic.wav` и `*.system.wav`.
  - Проверить скачивание `pyannote-community-1` через Hugging Face token и автотранскрибацию с GigaAM.

## Sync 2026-05-15

- Последнее изменение:
  - Вкладка `Запись` перестроена в framed-блоки:
    - календарный блок: checkbox автостарта по событию, iCal-ссылка, обновление календаря, фильтр по метке;
    - блок статуса записи: кнопки старта/остановки заменены XAML-иконками из `Resources/Buttons`;
    - блок автоостановки: checkbox включения автоостановки, настройки тишины, повтора после `Нет` и таймаута бездействия;
    - добавлен checkbox отключения всплывающих уведомлений.
  - Добавлены настройки:
    - `AutoStartRecordingFromCalendar`;
    - `AutoStopRecordingOnSilence`;
    - `NoAnswerStopPromptMinutes`;
    - `NotificationsEnabled`.
  - Календарный автостарт теперь не запускает запись, если выключен пользователем.
  - Автоостановка по тишине не создаёт stop policy, если выключена пользователем.
  - Диалог остановки использует настраиваемый таймаут бездействия вместо фиксированных 2 минут.
  - Tray/desktop notifications не показываются, если пользователь отключил уведомления.
- Проверка:
  - Targeted tests:
    - `SettingsStoreTests|RecordingCoordinatorTests|ScheduleMonitorTests|StopRecordingPromptTests|MainWindowTranscriptionSettingsTests` — 68/68 passed.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 395/395 passed.
- С чего продолжать:
  - Визуально проверить главный экран в запущенном приложении.
  - Проверить вручную:
    - выключенный автостарт календаря не стартует запись;
    - выключенная автоостановка не показывает запрос после тишины;
    - выключенные уведомления не показывают всплывающие сообщения.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлен экран лицензии public installer wizard:
    - страница wizard теперь получает реальный начальный размер до добавления anchored-контролов;
    - RichTextBox с лицензией больше не уезжает за правую границу;
    - checkbox `Я согласен с условиями лицензионного соглашения` снова виден;
    - кнопка `Далее >` остается disabled до согласия.
  - Добавлен regression test `InstallerWizardPagesHaveRealInitialSizeBeforeAnchoredControlsAreAdded`.
  - Public installer пересобран:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`;
    - размер `857.4 MiB`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` указывает на этот setup.
- Проверка:
  - `PublicReleaseInstallerTests` — 4/4 passed.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 396/396 passed.
- С чего продолжать:
  - Повторно открыть public installer и визуально проверить экран лицензии.
  - Затем продолжить проверку установки и скачивания `pyannote-community-1`.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлена установка в `C:\Program Files`:
    - выбор самой папки `C:\Program Files` нормализуется в `C:\Program Files\Autorecord`;
    - для защищённых путей installer перезапускается через UAC (`runas`);
    - опасные корни вроде `C:\` и системные папки Windows запрещены.
  - Добавлен regression test `InstallerNormalizesProgramFilesAndRelaunchesElevatedForProtectedInstallRoot`.
  - Старый `Autorecord-Setup-WithModels.exe` был заблокирован открытым installer window, поэтому исправленный setup собран отдельным файлом:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels-Fixed.exe`.
  - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на `Autorecord-Setup-WithModels-Fixed.exe`.
- Проверка:
  - `PublicReleaseInstallerTests` — 5/5 passed.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 397/397 passed.
- С чего продолжать:
  - Закрыть старое окно installer.
  - Запустить `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить установку в `C:\Program Files`: должен появиться UAC, установка должна идти в `C:\Program Files\Autorecord`.

## Sync 2026-05-15

- Последнее изменение:
  - Решено оставить public installer одним self-contained `.exe`; вариант `exe + payload.zip` отменён.
  - Причина: пользователю нельзя требовать скачивать/хранить два файла для установки, даже если большой `.exe` стартует на несколько секунд дольше.
  - Доработано отображение папки установки:
    - после выбора `C:\Program Files` через `Обзор...` поле сразу показывает `C:\Program Files\Autorecord`;
    - при ручном вводе путь нормализуется при уходе из поля и перед установкой;
    - UAC для protected install root сохранён.
  - Собран новый единый setup:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels-ProgramFilesFix.exe`;
    - размер `857.4 MiB`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на него.
- Проверка:
  - `PublicReleaseInstallerTests` — 5/5 passed.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 397/397 passed.
- С чего продолжать:
  - Запустить `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - На странице выбора папки выбрать `C:\Program Files` и проверить, что поле сразу меняется на `C:\Program Files\Autorecord`.
  - Продолжить установку и проверить UAC.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлены последние public-release замечания:
    - при неверном Hugging Face token показывается `Ошибка - неверный токен`;
    - заменён `src\Autorecord.App\Assets\HuggingFace\hf8.png` на новую версию из `artifacts\hf-dialog-preview\Инструкция для скачивания с hugginface\hf8.png`;
    - убрана лишняя надпись `Модель установлена и готова...` после установки модели;
    - статус ошибки скачивания остаётся видимым после завершения попытки.
  - Подтверждено: вкладка `Запись` уже исправлена в source; проблема была в старом publish внутри installer payload.
  - `scripts\publish.ps1` пересобрал свежий publish перед упаковкой installer.
  - Собран новый единый installer из свежего publish:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels-ReleaseFix.exe`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на этот installer.
  - Окно `Установка приложения Autorecord сейчас начнется` не добавлено.
    - Причина: задержка большого self-contained `.exe` происходит до выполнения кода installer, поэтому такое окно не решит паузу перед стартом.
- Проверка:
  - Targeted tests `UserFacingErrorMessagesTests|MainWindowTranscriptionSettingsTests|HuggingFaceTokenDialogTests` — 28/28 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1 -SkipPublish` — успешно.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 397/397 passed.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить, что установленная версия показывает обновлённую вкладку `Запись`.
  - Проверить скачивание `pyannote-community-1` с неверным token и увидеть `Ошибка - неверный токен`.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлен стартовый размер главного окна:
    - окно открывается `760x720`;
    - минимальный размер `640x520`;
    - изменение размера оставлено включённым.
  - Вкладка `Запись` обёрнута в вертикальный `ScrollViewer`, чтобы настройки не обрезались при уменьшении окна.
  - Добавлен regression test `MainWindowUsesLargerResizableDefaultSizeAndScrollableRecordingTab`.
  - Пересобран fresh publish и новый installer:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels-WindowSizeFix.exe`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на этот installer.
- Проверка:
  - `MainWindowTranscriptionSettingsTests` — 22/22 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1 -SkipPublish` — успешно.
  - `C:\Users\User\.dotnet\dotnet.exe build Autorecord.sln --no-restore` — без предупреждений и ошибок.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 398/398 passed.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить, что главное окно открывается достаточно высоким и вкладка `Запись` скроллится при уменьшении.
  - Затем продолжить проверку неверного Hugging Face token и скачивания `pyannote-community-1`.

## Sync 2026-05-15

- Последнее изменение:
  - На вкладку `О программе` добавлена нижняя строка: `Предложения и пожелания можно отправить на zitramonio@proton.me`.
  - Email сделан кликабельной `mailto:`-ссылкой через существующий `OpenLink_RequestNavigate`.
  - Обновлён regression test `AboutTabContainsModelLicensesAndRecordingNotice`.
  - Fresh publish пересобран.
  - Для упаковки installer восстановлена локальная bundled-модель `gigaam-v3-ru-quality` из предыдущей staging-папки.
  - Собран новый единый installer:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels-AboutContact.exe`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на этот installer.
- Проверка:
  - `AboutTabContainsModelLicensesAndRecordingNotice` — passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1 -SkipPublish` — успешно после восстановления локальной GigaAM модели.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить вкладку `О программе`: email должен быть внизу и открываться как `mailto:`.
  - Затем продолжить проверку неверного Hugging Face token и скачивания `pyannote-community-1`.

## Sync 2026-05-15

- Последнее изменение:
  - Ветка `master` влита в основную ветку `public-release`.
  - Перед merge незакоммиченные документальные изменения на `master` сохранены commit `ffffa34 docs: add public README`.
  - Merge commit на `public-release`: `7325751 Merge branch 'master' into public-release`.
  - Конфликты были только в `.gitignore` и `context/*`; сохранён актуальный `public-release` context, добавлены README и generic iCal/.ics формулировки из `master`.
  - `public-release` теперь является основной веткой для дальнейшей работы.
- Проверка:
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 398/398 passed.
  - `C:\Projects\autorecord\.worktrees\mvp` чистый на `public-release`, ahead of `origin/public-release` на 6 commits.
  - В `C:\Projects\autorecord` на `master` остался только untracked `buttons/` с исходным zip кнопок; в git не добавлялся.
- С чего продолжать:
  - Дальше работать в `C:\Projects\autorecord\.worktrees\mvp` на ветке `public-release`.
  - При необходимости удалить или оставить локальную папку `C:\Projects\autorecord\buttons`; она не нужна для сборки.

## Sync 2026-05-15

- Последнее изменение:
  - GigaAM v3 убрана из installer payload; public installer больше не включает модели транскрибации/диаризации.
  - Добавлено first-run окно установки моделей:
    - кнопка `Скачать модель транскрибации` для GigaAM v3;
    - кнопка `Скачать модель разделения на спикеров` для Pyannote Community-1;
    - `Позже` закрывает окно и сохраняет, что первичный prompt был отменён.
  - Если модели не установлены, приложение показывает, что транскрибация производиться не будет, и предлагает скачать модели на вкладке `Транскрибация`.
  - На вкладке `Транскрибация` кнопка заменена на `Скачать недостающие модели`; она видима, если отсутствует ASR или diarization model.
  - EULA installer обновлена: GigaAM v3 не входит в установщик и скачивается после установки.
  - Собран новый installer:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-NoBundledModels.exe`;
    - размер `461.2 MiB`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на него.
- Проверка:
  - Targeted tests `PublicReleaseInstallerTests|MainWindowTranscriptionSettingsTests|InitialModelSetupDialogTests` — 29/29 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 400/400 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1 -SkipPublish -OutputName Autorecord-Setup-NoBundledModels.exe` — успешно.
  - `artifacts\installer\staging\models` пустой.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить first-run окно, скачивание GigaAM и Pyannote, сценарий `Позже`, и статус отсутствующей транскрибации.

## Sync 2026-05-15

- Последнее изменение:
  - Убрана warning-строка со вкладки `Транскрибация`.
  - После нажатия `Позже` в first-run окне теперь открывается отдельный modal warning dialog с текстом, что транскрибация производиться не будет, и кнопкой `Ок`.
  - На вкладке `Транскрибация` вместо одной кнопки `Скачать недостающие модели` теперь две отдельные кнопки:
    - `Скачать модель транскрибации` — скачивает только GigaAM v3;
    - `Скачать модель разделения на спикеров` — скачивает только Pyannote Community-1.
  - Каждая кнопка скрывается после установки соответствующей модели.
  - Собран новый installer:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-NoBundledModels-TwoButtons.exe`;
    - размер `461.2 MiB`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на него.
- Проверка:
  - Targeted tests `InitialModelSetupDialogTests|MainWindowTranscriptionSettingsTests` — 25/25 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln --no-restore` — 401/401 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1 -SkipPublish -OutputName Autorecord-Setup-NoBundledModels-TwoButtons.exe` — успешно.
  - `artifacts\installer\staging\models` пустой.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить first-run `Позже` -> modal warning с `Ок`, две кнопки скачивания на вкладке `Транскрибация`, скачивание каждой модели отдельно.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлена логика запуска транскрибации при частично установленных моделях:
    - если GigaAM v3 не установлена, транскрибация не ставится в очередь и показывается modal warning `Для транскрибации нужно скачать модель транскрибации.`;
    - если GigaAM v3 установлена, а `pyannote-community-1` отсутствует, транскрибация запускается без диаризации и не ждёт модель разделения на спикеров;
    - prompt выбора количества спикеров не показывается, если диаризация недоступна;
    - текущая транскрибация без `DiarizationModelId` корректно отображается в UI.
  - Pipeline теперь подготавливает настройки под конкретный job: job без diarization model запускается с `EnableDiarization=false`, даже если публичные UI-настройки по умолчанию включают Pyannote.
  - Fresh publish и public installer пересобраны:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`;
    - размер `461.2 MiB`;
    - несмотря на имя файла, `IncludesModels` пустой, bundled models в payload нет;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на свежий setup.
- Проверка:
  - Targeted tests `PrepareForInstalledModels|PreparePipelineSettingsForJob|SelectCurrentTranscriptionJobKeepsJobWithoutDiarizationVisible` — 4/4 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 405/405 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1` — успешно.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить сценарий: скачана только GigaAM -> транскрибация идёт без разделения на спикеров.
  - Проверить сценарий: скачана только Pyannote -> при попытке транскрибации появляется modal warning о необходимости скачать модель транскрибации.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлен экспорт транскрипта без диаризации:
    - `TXT` теперь сохраняется одним сплошным текстом без таймкодов и без `Speaker 1`;
    - `Markdown` выводит обычный текст без speaker-блоков;
    - `SRT` сохраняет таймкоды, но больше не добавляет префикс `Speaker 1:`.
  - Добавлен regression test `ExportAsyncWritesPlainTextWithoutSpeakerLabelsWhenDiarizationIsDisabled`.
  - Fresh publish и public installer пересобраны:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на свежий setup.
- Проверка:
  - Targeted tests `ExportAsyncWritesPlainTextWithoutSpeakerLabelsWhenDiarizationIsDisabled|ExportAsyncCreatesTxtMdSrtAndJson|RunAsyncSkipsDiarizationWhenDisabled` — 3/3 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 406/406 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1` — успешно.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить сценарий `только GigaAM`: итоговый TXT должен быть единым текстом без `Speaker 1`.

## Sync 2026-05-15

- Последнее изменение:
  - Исправлено отображение этапов текущей транскрибации без диаризации:
    - job без `DiarizationModelId` больше не показывает строку `Диаризация`;
    - этапы отображаются как `Чтение файла`, `Транскрибация`, `Сохранение транскрипта`;
    - progress mapping для job без диаризации соответствует pipeline без Pyannote: после чтения файла сразу выполняется транскрибация.
  - Добавлен regression test `FromJobSkipsDiarizationStageWhenJobHasNoDiarizationModel`.
  - Fresh publish и public installer пересобраны:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-WithModels.exe`;
    - `C:\Projects\autorecord\Autorecord-Public-Setup.lnk` переключён на свежий setup.
- Проверка:
  - Targeted `TranscriptionJobListItemViewModelTests` — 8/8 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 407/407 passed.
  - `scripts\publish.ps1` — успешно.
  - `scripts\package-installer.ps1` — успешно.
- С чего продолжать:
  - Установить через `C:\Projects\autorecord\Autorecord-Public-Setup.lnk`.
  - Проверить сценарий `только GigaAM`: карточка текущей транскрибации не должна показывать этап `Диаризация`.

## Sync 2026-05-15

- Последнее изменение:
  - Оба тяжелых worker-компонента вынесены из public installer:
    - GigaAM worker больше не копируется в `publish\workers\gigaam`;
    - Pyannote Community worker больше не копируется в `publish\workers\pyannote-community`;
    - `scripts\publish.ps1` очищает publish-папку перед сборкой, чтобы старые worker-файлы не попали в payload.
  - В `models\catalog.json` добавлены `download.worker` metadata для GigaAM v3 и Pyannote Community-1:
    - URL ведут на GitHub Releases `releases/latest/download/...`;
    - указаны `targetFolder`, `requiredFiles` и SHA256 worker ZIP.
  - При скачивании модели приложение теперь прозрачно скачивает и устанавливает нужный worker в `%LOCALAPPDATA%\Autorecord\Workers`, без новых действий в UI.
  - Если модель установлена, но её worker отсутствует, модель считается `NotInstalled`, чтобы пользователь мог нажать обычную кнопку скачивания модели и восстановить недостающий компонент.
  - Добавлен `scripts\package-workers.ps1` для сборки release assets:
    - `autorecord-worker-gigaam-win-x64.zip`;
    - `autorecord-worker-pyannote-community-win-x64.zip`.
  - GitHub Release `v1.0.1` обновлён:
    - `Autorecord-Setup-NoModels.exe` заменён на новый setup без воркеров, размер около `80 MiB`;
    - добавлены worker assets: GigaAM около `156.5 MiB`, Pyannote около `224.3 MiB`.
- Проверка:
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 412/412 passed.
  - `scripts\package-installer.ps1` — успешно, installer `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-NoModels.exe`, размер около `80 MiB`.
  - Проверено: `artifacts\publish\Autorecord\workers` и `artifacts\installer\staging\app\workers` отсутствуют.
  - GitHub worker URLs отвечают `200`, release assets видны в `v1.0.1`.
- С чего продолжать:
  - Commit текущих изменений.
  - Установить свежий `Autorecord-Setup-NoModels.exe` из GitHub Release или локального installer и проверить сценарий fresh install: кнопка скачивания GigaAM скачивает worker + модель, затем транскрибация запускается.

## Sync 2026-05-19

- Последнее изменение:
  - Разобрана ошибка календаря `The SSL connection could not be established, see inner exception`.
  - Сохранённая iCal-ссылка проверена локально:
    - PowerShell `Invoke-WebRequest` получает HTTP 200 и `BEGIN:VCALENDAR`;
    - .NET `HttpClient` получает HTTP 200;
    - TLS к `calendar.360.yandex.ru` проходит без ошибок цепочки сертификатов.
  - Вывод: ошибка похожа на временный SSL/сетевой сбой, а не на неверную ссылку или постоянную проблему сертификата.
  - `CalendarSyncService` теперь повторяет скачивание календаря при `HttpRequestException`.
  - Статус `Ошибка календаря` теперь использует `CalendarSyncService.FormatDownloadError(ex)` и включает inner exception, чтобы видеть реальную причину сбоя.
- Проверка:
  - Targeted calendar tests — 2/2 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 414/414 passed.
  - Installer не пересобран: `scripts\package-installer.ps1` остановился, потому что был запущен `Autorecord.App`.
- С чего продолжать:
  - Закрыть Autorecord.
  - Пересобрать installer `scripts\package-installer.ps1`.
  - После проверки сделать commit текущих изменений.

## Sync 2026-05-19

- Последнее изменение:
  - Добавлен локальный кэш событий календаря `CalendarEventCacheService`.
  - После успешного скачивания календаря приложение сохраняет события в `%LOCALAPPDATA%\Autorecord\calendar-events-cache.json`.
  - При старте приложения кэш загружается до запуска polling loop расписания, чтобы запись могла стартовать по последнему успешному календарю даже при временном сетевом сбое.
  - При ошибке обновления календаря текущий список событий не очищается; приложение продолжает использовать последний успешно загруженный список.
  - Кэш привязан к текущей iCal-ссылке, режиму записи и метке, чтобы после смены настроек не запускаться по старым событиям.
  - При смене календарных настроек in-memory список событий очищается до следующего успешного обновления/совпадающего кэша.
- Проверка:
  - Targeted tests `CalendarEventCacheServiceTests|CalendarSyncServiceTests` — 10/10 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 417/417 passed.
  - `scripts\package-installer.ps1` — успешно.
  - Актуальный installer: `C:\Projects\autorecord\.worktrees\mvp\artifacts\installer\Autorecord-Setup-NoModels.exe`, около `80 MiB`.
  - Проверено: `workers` не попали в publish/staging.
- С чего продолжать:
  - Сделать commit текущих изменений.
  - Проверить установленное приложение: успешное обновление календаря создаёт кэш, временный сбой календаря не мешает старту записи по кэшированному событию.

## Sync 2026-05-19

- Текущее состояние Store-ветки:
  - Создана ветка `codex/ms-store-prep` в `C:\Projects\autorecord\.worktrees\mvp`.
  - Цель: подготовка отдельной Microsoft Store версии без изменения поведения `public-release`.
- Последнее изменение:
  - Добавлен отдельный Store-каталог `models/catalog.store.json`.
  - Store-каталог не содержит `download.worker` URL и не использует `releases/latest/download`; worker-компоненты должны быть bundled в Store-пакет.
  - Добавлен `scripts/package-store-msix.ps1`:
    - публикует self-contained `win-x64` build;
    - подменяет catalog только в MSIX staging;
    - включает `workers/gigaam/worker.exe` и `workers/pyannote-community/worker.exe`;
    - собирает MSIX через Windows SDK `MakeAppx.exe`.
  - Добавлен `docs/microsoft-store-submission.md` с проверенными Microsoft-ссылками, Store disclosure draft и списком оставшихся Partner Center inputs.
  - Добавлены guardrail tests:
    - Store catalog не скачивает worker executables;
    - Store catalog не использует `latest`;
    - Store MSIX packaging script использует Store catalog и bundled workers.
- Проверка:
  - Targeted tests `ModelCatalogTests|PublicReleaseInstallerTests` — 33/33 passed.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 420/420 passed.
  - `scripts\package-store-msix.ps1` успешно собрал:
    - `C:\Projects\autorecord\.worktrees\mvp\artifacts\store\Autorecord-Store-1.0.1.0-x64.msix`;
    - размер около `479.1 MiB`.
  - Проверено содержимое MSIX:
    - есть `Autorecord.App.exe`;
    - есть `models/catalog.json`;
    - есть `workers/gigaam/worker.exe`;
    - есть `workers/pyannote-community/worker.exe`;
    - catalog внутри MSIX не содержит `latest` и worker ZIP URL.
- Ограничение:
  - WACK не прогонялся: `appcert.exe /?` не завершился за 30 секунд; финальный прогон нужен после подстановки реальной Partner Center identity/подписи.
- С чего продолжать:
  - Получить из Partner Center `Identity Name`, `Publisher`, `PublisherDisplayName`.
  - Подготовить публичный Privacy Policy URL.
  - Решить отдельным подтверждением, добавлять ли privacy link в UI.
  - Пересобрать Store MSIX с реальной identity и прогнать Windows App Certification Kit.

## Sync 2026-05-19

- Последнее изменение:
  - Partner Center identity внесена в Store packaging script:
    - `Package/Identity/Name`: `Zitramonio.28872D036D604`;
    - `Package/Identity/Publisher`: `CN=FBE13DD2-2A26-4B36-B9A1-8B674B7465E5`;
    - `Package/Properties/PublisherDisplayName`: `Zitramonio`;
    - Store display name: `Стенограф`.
  - Добавлена privacy policy: `docs/privacy-policy.md`.
  - В `README.md` добавлена ссылка на privacy policy.
  - `docs/microsoft-store-submission.md` обновлён: identity больше не считается missing input; candidate Privacy Policy URL после merge:
    - `https://github.com/zitramonio/autorecord/blob/public-release/docs/privacy-policy.md`.
- Проверка:
  - Store MSIX пересобран: `C:\Projects\autorecord\.worktrees\mvp\artifacts\store\Autorecord-Store-1.0.1.0-x64.msix`.
  - Manifest внутри MSIX содержит правильные `Name`, `Publisher`, `PublisherDisplayName`, `Стенограф` и `runFullTrust`.
  - `C:\Users\User\.dotnet\dotnet.exe test Autorecord.sln` — 420/420 passed.
- С чего продолжать:
  - После merge/push использовать GitHub URL privacy policy в Partner Center.
  - Прогнать Windows App Certification Kit на финальном MSIX.
  - Отдельно подтвердить, добавлять ли privacy link в UI приложения.
