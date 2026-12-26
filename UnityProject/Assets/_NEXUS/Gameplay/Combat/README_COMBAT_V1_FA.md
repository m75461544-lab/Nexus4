# NEXUS Combat V1

## دامنه
این نسخه پایه مبارزه نزدیک است، نه سیستم کامل انیمیشن/قفل هدف/کمبو. منطق حمله از Animator مستقل است و برای بازیکن و دشمن از `MeleeAttackController` مشترک استفاده می‌کند.

## فایل‌ها
- `NEXUS.Gameplay.Combat.asmdef`: وابستگی فقط به `NEXUS.Core`.
- `MeleeAttackDefinition.cs`: داده‌های قابل‌تنظیم حمله در ScriptableObject.
- `MeleeAttackController.cs`: فازهای Ready/Windup/Active/Recovery، تشخیص OverlapSphereNonAlloc و جلوگیری از آسیب چندباره در هر حمله.
- `EnemyBrain.cs`: ماشین حالت Idle/Chase/Attack/Dead بدون NavMesh.

## راه‌اندازی در Unity
1. مطمئن شوید بسته Unity UI قبلی پروژه نصب است و Input Handling مطابق README اصلی تنظیم شده است.
2. از منوی Create > NEXUS > Combat > Melee Attack یک asset بسازید.
3. در Attack Definition یک لایه اختصاصی مانند `DamageableHitbox` برای Hitboxهای قابل آسیب تعریف کنید. این لایه را در تنظیمات پروژه بسازید و فقط همان لایه‌ها را انتخاب کنید. مقدار Nothing عمداً هیچ هدفی را نمی‌زند. در صورت استفاده از لایه Override، تیک Use Target Layers Override را فعال کنید؛ حتی مقدار Nothing در Override نیز معتبر است.
4. Damage، Radius، Local Center، Trigger Interaction و زمان‌بندی را تنظیم کنید. Cooldown مؤثر هیچ‌وقت از مجموع Windup + Active Duration + Recovery کمتر نخواهد بود.
5. برای بازیکن، `MeleeAttackController` را روی ریشه بازیکن قرار دهید؛ Attack Definition و MobileTouchInputSource را متصل کنید. اگر بیش از یک IHealthReadable در Prefab وجود دارد، Owner Health را صریحاً تعیین کنید.
6. برای دکمه حمله، رویداد Pointer Down را به `MobileTouchInputSource.PressAttack` متصل کنید تا ورودی در شروع لمس ثبت شود. اتصال Button OnClick نیز کار می‌کند اما در لحظه رها کردن لمس ثبت می‌شود. دکمه باید داخل Safe Area باشد و با کنترل‌های دیگر هم‌پوشانی نداشته باشد.
7. برای هر دشمن، CharacterController، HealthComponent و MeleeAttackController اضافه کنید. در EnemyBrain، Target، Target Health و در صورت ابهام Owner Health را صریحاً متصل کنید.
8. برای pooling، پس از بازیابی سلامتی، `EnemyBrain.ResetForSpawn(position)` را فراخوانی کنید تا spawn point، حرکت و cooldown مبارزه بازنشانی شوند. این متد پیش از جابه‌جایی، `CharacterController` را موقتاً غیرفعال و پس از تنظیم موقعیت، متناسب با وضعیت زنده/مرده دوباره تنظیم می‌کند.

## رفتار و محدودیت‌ها
- هر گیرنده آسیب (`IDamageable`) در هر Swing فقط یک بار آسیب می‌بیند؛ شناسه از خود کامپوننت آسیب‌پذیر گرفته می‌شود، نه `transform.root`. بنابراین چند دشمن زیر یک والد مشترک، اهداف جدا باقی می‌مانند. فیلتر self-hit ریشه، فرزندان و اجداد کنترلر حمله را پوشش می‌دهد؛ با وجود چند Health روی Prefab، Owner Health را صریحاً تعیین کنید.
- Colliderهای غیرفعال یا کامپوننت‌های غیرفعال در تشخیص آسیب نادیده گرفته می‌شوند.
- تشخیص برخورد از OverlapSphereNonAlloc با بافر محدود انجام می‌شود. هنگام پرشدن بافر هشدار ثبت می‌شود؛ LayerMask را محدود و ظرفیت را متناسب تنظیم کنید.
- دشمن هنگام بازگشت به نقطه شروع، تا ورود به شعاع خانه باقی می‌ماند؛ شروع دوباره تعقیب در مرز leash رخ نمی‌دهد.
- حمله‌ای که آغاز شده، با عقب رفتن کوتاه هدف از attackRange قطع نمی‌شود؛ مرگ هدف یا خروج از محدوده leash همچنان آن را لغو می‌کند.
- هدف دشمن باید Transform و IHealthReadable معتبر داشته باشد. نبود Target Health خطای پیکربندی است و دشمن عمداً حمله نمی‌کند.
- `CancelAttack()` فقط حمله جاری را لغو می‌کند و cooldown را نگه می‌دارد. `ResetAttackState()` برای pooling و پاک‌کردن cooldown است.
- دکمه حمله در V1 edge-triggered است؛ نگه‌داشتن دکمه، کمبو، انیمیشن، صدا، stagger، block و dodge خارج از دامنه‌اند.
- تست Unity Compile، PlayMode، Android touch و IL2CPP تا زمان اجرای پروژه در Unity Editor برابر NOT_RUN است.


## نکته‌های صحنه آزمایشی NEXUS_Combat_Test
- روی فرزند تمام‌صفحه Canvas با نام SafeAreaRoot، مؤلفه `SafeAreaFitter` از اسمبلی `NEXUS.Input` را اضافه کنید؛ صرفاً تغییر نام RectTransform به SafeAreaRoot، آن را با بریدگی صفحه هماهنگ نمی‌کند.
- برای جلوگیری از Friendly Fire ناخواسته، در تست عادی از دو لایه جداگانه `PlayerHitbox` و `EnemyHitbox` استفاده کنید. تعریف حمله بازیکن فقط `EnemyHitbox` و تعریف حمله دشمن فقط `PlayerHitbox` را هدف بگیرد.
- برای آزمون واقعی Self-Hit، موقتاً LayerMask Override را طوری تنظیم کنید که لایه Hitbox خود مهاجم نیز در آن باشد. این آزمون را در محیط جداگانه یا با دشمن دوم غیرفعال انجام دهید؛ لایه مشترک می‌تواند برخورد هم‌تیمی‌ها را نیز مجاز کند.
- برای آزمون چند دشمن با والد مشترک، هر دو دشمن باید روی لایه `EnemyHitbox` باشند و تعریف حمله بازیکن همان لایه را هدف بگیرد.
- CameraTarget در ارتفاع 1.55 و targetHeight برابر صفر، یا CameraTarget در مبدأ و targetHeight برابر 1.55 باشد؛ این دو مقدار را هم‌زمان روی 1.55 نگذارید.
- `SafeAreaFitter` فقط RectTransform رابط کاربری را تنظیم می‌کند؛ EventSystem و GraphicRaycaster همچنان لازم‌اند. برای UI مبتنی بر Legacy Input از StandaloneInputModule استفاده کنید.
- صحنه، Prefab، assetهای MeleeAttackDefinition و فایل‌های ProjectSettings/Packages در این مخزن تولید نشده‌اند. این سند نقشه اتصال است، نه صحنه آماده اجرا.
