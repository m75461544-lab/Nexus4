# NEXUS Combat V1

## دامنه
این نسخه یک پایه قابل‌بازی برای مبارزه نزدیک است، نه سیستم کامل انیمیشن/قفل هدف/کمبو. منطق حمله از Animator مستقل است و برای بازیکن و دشمن از `MeleeAttackController` مشترک استفاده می‌کند.

## فایل‌ها
- `NEXUS.Gameplay.Combat.asmdef`: وابستگی فقط به `NEXUS.Core`.
- `MeleeAttackDefinition.cs`: داده‌های قابل‌تنظیم حمله در ScriptableObject.
- `MeleeAttackController.cs`: فازهای Ready/Windup/Active/Recovery، تشخیص OverlapSphereNonAlloc و جلوگیری از آسیب چندباره در هر حمله.
- `EnemyBrain.cs`: ماشین حالت Idle/Chase/Attack/Dead بدون NavMesh.

## راه‌اندازی در Unity
1. مطمئن شوید بسته Unity UI قبلی پروژه نصب است و Input Handling مطابق README اصلی تنظیم شده است.
2. از منوی Create > NEXUS > Combat > Melee Attack یک asset بسازید و Damage، Radius، Local Center، Target Layers و زمان‌بندی را تنظیم کنید.
3. برای بازیکن، `MeleeAttackController` را روی ریشه بازیکن قرار دهید؛ Attack Definition را متصل کنید؛ در Combat Input Source همان `MobileTouchInputSource` را بدهید؛ اگر HealthComponent روی فرزند قرار دارد، به‌صورت یکتا پیدا می‌شود؛ اگر چند IHealthReadable وجود دارد، Owner Health را صریحاً تعیین کنید.
4. یک UI Button برای حمله بسازید و رویداد OnClick آن را به `MobileTouchInputSource.PressAttack` متصل کنید. دکمه باید داخل Safe Area باشد و با دکمه‌های پرش/تغییر دوربین هم‌پوشانی نداشته باشد.
5. برای هر دشمن، CharacterController، HealthComponent و MeleeAttackController اضافه کنید. همان Attack Definition یا یک نسخه متعادل‌شده مخصوص دشمن را بدهید. در EnemyBrain، Target، Target Health، Owner Health و Melee Attack را اگر HealthComponent روی فرزند است و یکتا نیست، Owner Health را صریحاً متصل کنید.
6. در Target Layers فقط لایه‌های Hitboxهای قابل آسیب را انتخاب کنید. لایه بازیکن را در حمله بازیکن و لایه دشمن را در حمله دشمن بگذارید تا خودی‌زنی/ضربه به تیم هم‌گروه رخ ندهد.
7. Colliderهای Hitbox می‌توانند چندگانه باشند؛ هدفی که چند Collider دارد در هر حمله فقط یک بار آسیب می‌بیند. Colliderهای هدف باید در والد یا همان شیء دارای کامپوننت پیاده‌ساز IDamageable باشند.

## محدودیت‌ها و نکات
- دکمه حمله در این نسخه edge-triggered و با OnClick است؛ نگه‌داشتن دکمه، کمبو یا حمله خودکار پیاده‌سازی نشده است.
- تشخیص برخورد از OverlapSphereNonAlloc با بافر محدود انجام می‌شود. اگر تعداد برخوردها به ظرفیت برسد، هشدار داده می‌شود؛ ظرفیت یا LayerMask را متناسب تنظیم کنید.
- Hit detection در هر فریم فاز Active اجرا می‌شود، اما HashSet شناسه ریشه مانع آسیب چندباره به یک هدف در همان Swing می‌شود.
- دشمن در V1 حرکت مستقیم دارد؛ مانع‌یابی، NavMesh، انیمیشن، صدا، stagger، block، dodge و pooling پیشرفته خارج از دامنه‌اند.
- وقتی دشمن یا هدف بمیرد، حمله لغو می‌شود. دشمن با ResetHealth دوباره فعال می‌شود؛ برای pooling باید GameObject را با ترتیب فعال/غیرفعال‌سازی مناسب مدیریت کنید.
- برای Prefabهای چند Health، فیلدهای Owner Health و Target Health را صریحاً تنظیم کنید.
- تست Unity Compile، PlayMode، Android touch و IL2CPP تا زمان اجرای پروژه در Unity Editor برابر NOT_RUN است.
