# وظیفه بازبینی NEXUS-GODOT-001

## هدف
بازبینی فقط‌خواندنی ساختار اولیه Godot 4.8 برای Android.

## مخزن و شاخه
- مخزن: m75461544-lab/Nexus4
- شاخه مرجع: nexus-godot-android-migration
- نقش: بازبین مستقل؛ هیچ commit یا push انجام نده.

## محدوده
- GodotProject/project.godot
- صحنه‌های GodotProject/scenes/
- تمام فایل‌های GodotProject/scripts/
- README_ARCHITECTURE_FA.md
- README_FIRST_PLAYABLE_FA.md
- README_GODOT_ANDROID_FA.md

## بررسی‌های لازم
1. سازگاری ساختار و نحو GDScript با Godot 4.8.
2. صحت مسیرهای res:// و منابع صحنه.
3. ورودی چندلمسی و جداسازی ناحیه HUD از ناحیه حرکت/نگاه.
4. منطق حرکت CharacterBody3D و دوربین.
5. انتخاب Compatibility Renderer برای Android.
6. هر ریسک عملکردی یا سازگاری در Android Editor.

## محدودیت
- فقط گزارش بده؛ هیچ فایلی را تغییر نده.
- ادعای اجرای Godot یا تست APK نکن مگر واقعاً اجرا شده باشد.
- پروژه را به Unity یا وب تبدیل نکن.
- هیچ وابستگی پولی یا سرویس نیازمند Cloud Billing پیشنهاد نکن.

## خروجی
گزارش با شدت‌بندی، مسیر فایل، شواهد، پیشنهاد اصلاح و فهرست تست‌های انجام‌نشده.
