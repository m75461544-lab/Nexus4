# NEXUS Combat Test Harness

## هدف
این پوشه ابزارهای آزمایش جدا از کد تولیدی بازی را نگه می‌دارد. اسمبلی Editor فقط در Unity Editor کامپایل می‌شود. کدهای Runtime با شرط C# زیر محدود شده‌اند:

`#if UNITY_EDITOR || DEVELOPMENT_BUILD || NEXUS_TEST_HARNESS`

این شرط در Editor و Development Build فعال است و در Release عادی غیرفعال می‌ماند. عمداً از عبارت OR داخل `defineConstraints` استفاده نشده، چون عناصر آن فهرست در Unity باید همگی برقرار باشند.

## ساخت خودکار صحنه
1. پروژه را در Unity 6.3 LTS باز کنید و مطمئن شوید Unity UI (UGUI) نصب است.
2. از منوی `NEXUS > Testing > Build Combat Test Scene` استفاده کنید.
3. اسکریپت لایه‌های `Environment`, `Player`, `Enemy`, `PlayerHitbox`, `EnemyHitbox` را در TagManager ایجاد می‌کند. فقط خانه‌های خالی User Layer استفاده می‌شوند.
4. صحنه `Assets/Scenes/NEXUS_Combat_Test.unity` و چهار Attack Definition در `Assets/_NEXUS/Testing/Combat/Generated` ساخته می‌شوند.
5. صحنه را باز و Play کنید. دکمه‌های Damage Player، Select Next Enemy، Reset Selected Enemy، Pause/Resume و Player Attack برای تست در نظر گرفته شده‌اند.

## رفتار Harness
- HUD سلامتی بازیکن و دو دشمن، Alive/Dead، حالت فعلی AI و تاریخچه Died/Revived را نمایش می‌دهد.
- Reset دشمن ابتدا `HealthComponent.ResetHealth()` و سپس `EnemyBrain.ResetForSpawn(respawnPoint.position)` را اجرا می‌کند.
- Pause مقدار قبلی `Time.timeScale` را نگه می‌دارد و در Resume، OnDisable یا OnDestroy آن را بازیابی می‌کند.
- رویدادهای Health در OnEnable متصل و در OnDisable جدا می‌شوند. هر دشمن callback مختص خودش دارد تا دشمنانی با مقدار سلامتی یکسان با یکدیگر اشتباه نشوند.
- دکمه Player Attack از `IPointerDownHandler` استفاده می‌کند؛ لمس دکمه در GraphicRaycaster ثبت می‌شود و ورودی حرکت/دوربین نباید هم‌زمان مصرف شود.

## محدودیت و ایمنی Build
- صحنه آزمایشی را به فهرست صحنه‌های Build نسخه Release اضافه نکنید.
- در Release عادی، `DEVELOPMENT_BUILD` و `NEXUS_TEST_HARNESS` نباید تعریف شده باشند. نماد سفارشی `NEXUS_TEST_HARNESS` فقط برای ساخت آزمایشی صریح است.
- اسمبلی Editor فقط برای Editor است.
- Builder یک صحنه sandbox ساده با primitiveهای Unity می‌سازد؛ این صحنه نسخه هنری نهایی یا محیط جهان‌باز نیست.
- اگر پروژه Package manifest یا تنظیمات Unity کامل نداشته باشد، ابتدا باید پروژه واقعی در Unity Editor باز و UGUI نصب شود.

## وضعیت اعتبارسنجی
بررسی ایستای کد و ساختار Git انجام شده است. Unity 6.3 C# compile، اجرای Menu Item، Play Mode، تست لمس روی Android و Build IL2CPP هنوز اجرا نشده‌اند و وضعیت آن‌ها `NOT_RUN` است.
