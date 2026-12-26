# NEXUS - اولین برش قابل‌بازی

این مرحله سیستم‌های پایه زیر را اضافه می‌کند:
- Input: ورودی لمسی با ناحیه حرکت در نیمه چپ و کنترل نگاه در نیمه راست (Legacy Input).
- Player: حرکت، چرخش، گرانش، پرش و انتشار وضعیت حرکت.
- Camera: دوربین سوم‌شخص، حالت نزدیک اول‌شخص و برخورد با محیط.
- اسمبلی‌های مجزا برای Core، Input، Player و Camera با وابستگی‌های مشخص.

## مسیر صحیح فایل‌ها
کدهای Unity در مخزن داخل `UnityProject/Assets/_NEXUS/` نگهداری می‌شوند. برای واردکردن به یک پروژه Unity 6.3 LTS، محتوای این پوشه را در مسیر `Assets/_NEXUS/` پروژه قرار دهید. فایل‌های `.meta` همراه کدها هستند و باید حفظ شوند.

## وابستگی‌های لازم
1. از Package Manager مطمئن شوید بسته **Unity UI (com.unity.ugui)** نصب شده باشد. اسمبلی `NEXUS.Input` به اسمبلی `UnityEngine.UI` ارجاع می‌دهد تا بتواند از `EventSystem` و `GraphicRaycaster` برای تشخیص دقیق لمس روی UI استفاده کند.
2. در Player Settings > Other Settings، Active Input Handling را روی **Both** یا **Input Manager (Old)** قرار دهید؛ این نسخه از API داخلی Touch استفاده می‌کند و هنوز به New Input System مهاجرت نکرده است.

## اتصال در Unity 6.3 LTS
1. پوشه `UnityProject/Assets/_NEXUS` را به پوشه `Assets` پروژه 3D URP منتقل/کپی کنید.
2. روی Player مؤلفه‌های CharacterController، MobileTouchInputSource و PlayerLocomotionController را اضافه کنید.
3. فیلد Input Source Component در PlayerLocomotionController را به MobileTouchInputSource همان بازیکن وصل کنید.
4. روی Camera مؤلفه NexusCameraController را اضافه کنید. Camera Context Component را به PlayerLocomotionController و Input Source Component را به MobileTouchInputSource وصل کنید.
5. یک UI Button برای پرش بسازید: Pointer Down به PressJump و Pointer Up به ReleaseJump. روی پنل SafeAreaRoot مؤلفه SafeAreaFitter را قرار دهید تا دکمه‌ها با Screen.safeArea دستگاه هماهنگ شوند.
6. یک UI Button برای تغییر نما بسازید و OnClick آن را به PressCameraToggle وصل کنید.
7. لایه Player را از Collision Mask دوربین حذف کنید تا دوربین به کپسول بازیکن برخورد نکند.
8. CharacterController را متناسب با قد مدل تنظیم و صحنه را روی دستگاه لمسی آزمایش کنید.

## کنترل‌ها
- شروع لمس در نیمه چپ Safe Area: حرکت.
- شروع لمس در نیمه راست Safe Area: چرخاندن دوربین.
- لمس‌هایی که مستقیماً روی عناصر UI قرار می‌گیرند، با Raycast همان فریم شناسایی و از کنترل دوربین/حرکت جدا می‌شوند.
- شعاع حرکت بر اساس DPI محاسبه و با عرض Safe Area محدود می‌شود تا جابه‌جایی کامل جوی‌استیک در نیمه چپ صفحه دست‌یافتنی بماند.
- Look Delta نیز بر اساس DPI نرمال‌سازی می‌شود؛ مقدار حساسیت نهایی همچنان فقط در NexusCameraController تنظیم می‌شود.

## مکث و بازگشت
- وقتی `Time.timeScale` صفر باشد، ورودی‌های حرکتی و نگاه پاک می‌شوند و لمس نگه‌داشته‌شده در زمان مکث پس از Resume به‌صورت خودکار ادامه پیدا نمی‌کند؛ بازیکن باید لمس تازه‌ای آغاز کند.
- رویدادهای دکمه‌های Jump و Camera Toggle در زمان مکث یا وقتی برنامه فوکوس ندارد پذیرفته نمی‌شوند.
- با غیرفعال‌شدن مؤلفه، رفتن برنامه به پس‌زمینه یا از دست رفتن فوکوس، وضعیت ورودی پاک می‌شود.

## محدودیت‌های فعلی
- ورودی هنوز بر پایه Legacy Input است؛ New Input System و فایل `.inputactions` هنوز پیاده‌سازی نشده‌اند.
- تشخیص لمس UI به Unity UI / EventSystem وابسته است؛ بسته `com.unity.ugui` باید نصب باشد.
- حالت اول‌شخص فعلی یک نمای بسیار نزدیک دوربین است، نه سیستم کامل بدن/سلاح اول‌شخص.
- صحنه، Prefab، انیمیشن و UI نهایی در مخزن ساخته نشده‌اند.

## اعتبارسنجی
این مخزن سورس و راهنمای اتصال اجزا را ارائه می‌کند. Unity Editor در این محیط اجرا نشده؛ بنابراین کامپایل C#، تست صحنه، تست دستگاه و ساخت APK انجام نشده‌اند.
