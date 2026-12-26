# چک‌لیست راه‌اندازی Unity در پروژه NEXUS

**نسخه هدف:** Unity 6.3 LTS (6000.3.x)  
**مسیر پروژه:** `UnityProject/`  
**رندر:** URP  
**سکوی هدف:** Android، IL2CPP، ARM64

## وضعیت فعلی مخزن

در حال حاضر پوشه `Assets/_NEXUS/` و فایل‌های متادیتای آن در مخزن موجودند، اما این پوشه هنوز یک پروژه کامل Unity نیست. پوشه‌های `Packages/` و `ProjectSettings/` باید با بازکردن یک پروژه واقعی در Unity تولید شوند. ابزار ساخت صحنه مبارزه به فایل `ProjectSettings/TagManager.asset` نیاز دارد.

## تصمیم‌های فنی تأییدشده

- حداقل نسخه پشتیبانی‌شده Android در Unity 6.3 برابر Android 7.1، یعنی API Level 25 است. API 23 را به‌عنوان حداقل نسخه Unity 6.3 انتخاب نکنید.
- از ۳۱ اوت ۲۰۲۶، Google Play برای اپلیکیشن‌ها و به‌روزرسانی‌های جدید، Target API Level 36 یا بالاتر را الزام می‌کند. این الزام انتشار در فروشگاه است، نه حداقل نسخه Android قابل اجرای بازی.
- نسخه URP و uGUI را از روی حدس در manifest قفل نکنید. اجازه دهید Unity 6.3 نصب‌شده نسخه‌های سازگار را resolve کند و فایل‌های `manifest.json` و `packages-lock.json` را بسازد.
- فایل `MobileTouchInputSource.cs` از `UnityEngine.Input.GetTouch` استفاده می‌کند. تا زمان مهاجرت و تست سیستم ورودی جدید، گزینه Active Input Handling باید روی **Input Manager (Old)** یا **Both** باشد.
- ابزار ساخت صحنه، پیش از ایجاد لایه‌ها به `ProjectSettings/TagManager.asset` نیاز دارد.
- صحنه `NEXUS_Combat_Test` یک محیط آزمایشی است و نباید در Build عادی Release فعال باشد. اعتبارسنجی پیش از Build نیز این محدودیت را کنترل می‌کند.
- اجرای دوباره Scene Builder، مقادیر Assetهای موجود در پوشه `Generated/` را با داده‌های آزمایشی تعریف‌شده بازنویسی می‌کند. پیش از اجرا، تغییرات دستی این Assetها را ذخیره یا نسخه‌برداری کنید.

## ماتریس برخورد پیشنهادی

این تنظیمات باید در Physics Settings پروژه واقعی و پس از بررسی رفتار بازی انجام شوند؛ Scene Builder آن‌ها را خودکار تغییر نمی‌دهد.

- برخورد فیزیکی Environment با Player و Enemy فعال بماند.
- برخورد Player با Enemy برای برخورد بدنه‌ها فعال بماند، مگر اینکه طراحی حرکت بازی خلاف آن را بخواهد.
- Hitboxها باید Trigger باشند و تشخیص هدف حمله از طریق Layer Mask و Physics Queryهای کد مبارزه انجام شود.
- صرفاً برای حذف برخورد Triggerها، ماتریس را بدون تست تغییر ندهید؛ ابتدا بررسی کنید که Physics Query و دریافت‌کننده‌های آسیب همچنان هدف‌ها را پیدا می‌کنند.
- دوربین باید محیط را ببیند و Player را از collision mask خودش مستثنا کند؛ مقدار دقیق به تنظیمات prefab و لایه‌های صحنه بستگی دارد.

## ترتیب راه‌اندازی

1. در Unity Hub یک پروژه موقت با قالب **Unity 6.3 LTS، 3D (URP)** در یک مسیر خالی بسازید. ساخت پروژه جدید مستقیماً در پوشه غیرخالی فعلی ممکن است توسط Unity Hub رد شود.
2. Unity Editor را ببندید و پوشه‌های تولیدشده `Packages/` و `ProjectSettings/` را از پروژه موقت به `UnityProject/` منتقل کنید. فایل‌های تولیدشده Unity را دستی و ناقص بازنویسی نکنید.
3. پوشه موجود مخزن یعنی `Assets/_NEXUS/` را با تمام فایل‌های `.meta` به `UnityProject/Assets/_NEXUS/` منتقل کنید.
4. پروژه `UnityProject/` را با همان Unity 6.3 باز کنید و اجازه دهید Package Manager وابستگی‌ها را resolve کند. سپس manifest و lock file واقعی را در Git ثبت کنید.
5. Active Input Handling را روی **Input Manager (Old)** یا **Both** قرار دهید. برای Android، Scripting Backend را IL2CPP و Target Architecture را ARM64 انتخاب کنید.
6. برای انتشار در Google Play پس از ۳۱ اوت ۲۰۲۶، Target API Level را 36 یا بالاتر تنظیم و SDK/Build Tools متناسب را نصب کنید.
7. ابتدا صحنه‌های باز را ذخیره کنید، سپس از منوی `NEXUS > Testing > Build Combat Test Scene` استفاده کنید. Builder پیش از ساخت فایل‌ها وجود و ظرفیت TagManager را بررسی می‌کند.
8. صحنه آزمایشی را در Editor اجرا کنید. قبل از Build غیرتوسعه‌ای، مطمئن شوید `NEXUS_Combat_Test` در فهرست صحنه‌های فعال Build قرار ندارد؛ در غیر این صورت محافظ Build آن را متوقف می‌کند.
9. ابتدا Play Mode و سپس Development Android Build را آزمایش کنید. لمس، Safe Area، مبارزه، توقف/ادامه و Respawn باید روی دستگاه واقعی بررسی شوند.
10. پوشه‌های تولیدی محلی، خروجی APK/AAB و کلیدهای امضای Android را وارد Git نکنید. فایل `.gitignore` کنار این راهنما، الگوهای پایه را پوشش می‌دهد.

## مواردی که هنوز اجرا نشده‌اند

کامپایل در Unity Editor، Resolve شدن Package Manager، اجرای منوی ساخت صحنه، Play Mode، تست دستگاه Android و بیلد IL2CPP هنوز اجرا نشده‌اند و وضعیت همه آن‌ها **NOT_RUN** است.
