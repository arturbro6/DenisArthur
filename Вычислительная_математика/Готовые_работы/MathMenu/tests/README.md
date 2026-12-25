# Проверка элементарных функций

Из Developer Command Prompt for Visual Studio 2022, находясь в корне MathMenu:

    csc /nologo /out:ElementaryChecks.exe MathMenu\core\Elementary.cs tests\ElementaryChecks.cs
    ElementaryChecks.exe

Это консольная проверка вычислительного ядра без WPF и без дополнительных пакетов.
Для запуска самого приложения откройте MathMenu.sln, восстановите имеющиеся NuGet-пакеты,
соберите решение и нажмите F5. Требуется Windows и Developer Pack .NET Framework 4.7.2.
