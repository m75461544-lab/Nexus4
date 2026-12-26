# NEXUS - اولین برش قابل‌بازی

این مرحله سیستم‌های پایه زیر را اضافه می‌کند:
- Input: جوی‌استیک لمسی در نیمه چپ و کنترل نگاه در نیمه راست.
- Player: حرکت، چرخش، گرانش، پرش و انتشار وضعیت حرکت.
- Camera: دوربین سوم‌شخص، حالت نزدیک اول‌شخص و برخورد با محیط.
- اسمبلی‌های مجزا برای Input، Player و Camera با وابستگی به Core.

## اتصال در Unity 6.3 LTS
1. پوشه Assets/_NEXUS را به پروژه 3D URP منتقل کنید.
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

## اعتبارسنجی
این commit فقط سورس و راهنمای اتصال اجزا را اضافه می‌کند. Unity Editor در این محیط اجرا نشده؛ بنابراین کامپایل C#، تست صحنه، تست دستگاه و ساخت APK انجام نشده‌اند.
