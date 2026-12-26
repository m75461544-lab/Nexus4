# NEXUS - اولین برش قابل‌بازی

این مرحله سیستم‌های پایه زیر را اضافه می‌کند:
- Input: ورودی لمسی با ناحیه حرکت در نیمه چپ و کنترل نگاه در نیمه راست (Legacy Input).
- Player: حرکت، چرخش، گرانش، پرش و انتشار وضعیت حرکت.
- Camera: دوربین سوم‌شخص، حالت نزدیک اول‌شخص و برخورد با محیط.
- اسمبلی‌های مجزا برای Core، Input، Player و Camera با وابستگی‌های مشخص.

## مسیر صحیح فایل‌ها
کدهای Unity در مخزن داخل `UnityProject/Assets/_NEXUS/` نگهداری می‌شوند. برای واردکردن به یک پروژه Unity 6.3 LTS، محتوای این پوشه را در مسیر `Assets/_NEXUS/` پروژه قرار دهید. فایل‌های `.meta` همراه کدها هستند و باید حفظ شوند.

## اتصال در Unity 6.3 LTS
1. پوشه `UnityProject/Assets/_NEXUS` را به پوشه `Assets` پروژه 3D URP منتقل/کپی کنید.
2. در Player Settings > Other Settings، Active Input Handling را روی Both یا Input Manager (Old) قرار دهید؛ این نسخه از API داخلی Touch استفاده می‌کند.
3. روی Player مؤلفه‌های CharacterController، MobileTouchInputSource و PlayerLocomotionController را اضافه کنید.
4. فیلد Input Source Component در PlayerLocomotionController را به MobileTouchInputSource همان بازیکن وصل کنید.
5. روی Camera مؤلفه NexusCameraController را اضافه کنید. Camera Context Component را به PlayerLocomotionController و Input Source Component را به MobileTouchInputSource وصل کنید.
6. یک UI Button برای پرش بسازید: Pointer Down به PressJump و Pointer Up به ReleaseJump.
7. یک UI Button برای تغییر نما بسازید و OnClick آن را به PressCameraToggle وصل کنید.
8. لایه Player را از Collision Mask دوربین حذف کنید تا دوربین به کپسول بازیکن برخورد نکند.
9. CharacterController را متناسب با قد مدل تنظیم و صحنه را روی دستگاه لمسی آزمایش کنید.

## کنترل‌ها
- کشیدن در نیمه چپ: حرکت.
- کشیدن در نیمه راست و بالاتر از ۲۵٪ پایین صفحه: چرخاندن دوربین.
- یک‌چهارم پایین سمت راست را برای دکمه‌های UI پرش و تغییر نما خالی بگذارید تا لمس دکمه‌ها دوربین را نچرخاند.

## محدودیت‌های فعلی
- ورودی هنوز بر پایه Legacy Input است؛ New Input System و فیلتر عمومی EventSystem هنوز پیاده‌سازی نشده‌اند.
- حالت اول‌شخص فعلی یک نمای بسیار نزدیک دوربین است، نه سیستم کامل بدن/سلاح اول‌شخص.
- صحنه، Prefab، انیمیشن و UI نهایی در مخزن ساخته نشده‌اند.

## اعتبارسنجی
این مخزن سورس و راهنمای اتصال اجزا را ارائه می‌کند. Unity Editor در این محیط اجرا نشده؛ بنابراین کامپایل C#، تست صحنه، تست دستگاه و ساخت APK انجام نشده‌اند.
