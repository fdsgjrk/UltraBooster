using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UltraBooster
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                if (!new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator))
                {
                    try { Process.Start(new ProcessStartInfo { FileName = Application.ExecutablePath, UseShellExecute = true, Verb = "runas" }); } catch { }
                    return;
                }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public partial class MainForm : Form
    {
        Color bgMain = Color.FromArgb(17, 19, 18), bgSide = Color.FromArgb(14, 16, 15), bgCard = Color.FromArgb(24, 27, 25);
        Color accent = Color.FromArgb(163, 230, 53), textMain = Color.FromArgb(240, 244, 241), textDim = Color.FromArgb(140, 150, 144);
        Panel content; Label status; List<Button> nav = new List<Button>();
        string lang = "RU";
        int curTab = 0;

        string T(string ru, string ua, string en) { return lang == "UA" ? ua : (lang == "EN" ? en : ru); }

        public MainForm()
        {
            Text = "UltraBooster v1.2.1 Mini Patch"; Size = new Size(1180, 680); StartPosition = FormStartPosition.CenterScreen;
            BackColor = bgMain; ForeColor = textMain; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel side = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = bgSide };
            side.Controls.Add(new Label { Text = "UB  UltraBooster", Font = new Font("Segoe UI", 13.5f, FontStyle.Bold), ForeColor = accent, Location = new Point(18, 22), AutoSize = true });
            side.Controls.Add(new Label { Text = "v1.2.1 MINI PATCH", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(250, 204, 21), Location = new Point(45, 48), AutoSize = true });

            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                Button b = new Button { Size = new Size(190, 40), Location = new Point(15, 82 + i * 46), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10), TextAlign = ContentAlignment.MiddleLeft, ForeColor = textDim, BackColor = bgSide, Cursor = Cursors.Hand };
                b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => Tab(idx);
                nav.Add(b); side.Controls.Add(b);
            }

            string[] langs = { "RU", "UA", "EN" };
            for (int i = 0; i < 3; i++)
            {
                string lCode = langs[i];
                Button lb = new Button { Text = lCode, Size = new Size(58, 30), Location = new Point(15 + i * 66, 580), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), BackColor = Color.FromArgb(28, 32, 30), ForeColor = accent, Cursor = Cursors.Hand };
                lb.FlatAppearance.BorderSize = 0;
                lb.Click += (s, e) => { lang = lCode; UpdateNav(); Tab(curTab); Ok(T("Язык: Русский", "Мова: Українська", "Language: English")); };
                side.Controls.Add(lb);
            }

            content = new Panel { Dock = DockStyle.Fill, BackColor = bgMain, AutoScroll = true };
            status = new Label { Dock = DockStyle.Bottom, Height = 34, BackColor = Color.FromArgb(22, 26, 24), ForeColor = accent, Font = new Font("Segoe UI", 9.5f), TextAlign = ContentAlignment.MiddleLeft };
            Controls.Add(content); Controls.Add(status); Controls.Add(side);

            UpdateNav();
            Ok(T("Готов к работе [v1.2.1 Mini Patch].", "Готовий до роботи [v1.2.1 Mini Patch].", "Ready [v1.2.1 Mini Patch]."));
            ShowPatchPopup();
            Tab(0);
        }

        void ShowPatchPopup()
        {
            Form f = new Form { Size = new Size(470, 235), StartPosition = FormStartPosition.CenterScreen, BackColor = bgCard, ForeColor = textMain, FormBorderStyle = FormBorderStyle.None };
            f.Paint += (s, e) => { using (Pen p = new Pen(accent, 2)) e.Graphics.DrawRectangle(p, 1, 1, f.Width - 3, f.Height - 3); };
            f.Controls.Add(new Label { Text = "⚡  MINI PATCH  v1.2.1", Font = new Font("Segoe UI", 13.5f, FontStyle.Bold), ForeColor = Color.FromArgb(250, 204, 21), Location = new Point(24, 20), AutoSize = true });
            f.Controls.Add(new Label { Text = T("Вышло обновление Mini Patch v1.2.1!\n• Разделены вкладки CS2 и Roblox\n• Добавлены пресеты FPS (60–999) и удаление текстур/неба/травы в Roblox.", "Вийшло оновлення Mini Patch v1.2.1!\n• Розділено вкладки CS2 та Roblox\n• Додано пресети FPS (60–999) та видалення текстур/неба/трави у Roblox.", "Mini Patch v1.2.1 is here!\n• Separated CS2 & Roblox tabs\n• Added FPS presets (60–999) and texture/sky/grass removal for Roblox."), Font = new Font("Segoe UI", 9.8f), ForeColor = textMain, Location = new Point(24, 62), Size = new Size(420, 90) });
            f.Controls.Add(Btn(T("Понятно, продолжить", "Зрозуміло, продовжити", "Got it, continue"), 135, 172, 200, true, () => f.Close()));
            f.ShowDialog();
        }

        void UpdateNav()
        {
            string[] names = { T("Главная", "Головна", "Dashboard"), T("Оптимизация", "Оптимізація", "Optimization"), "Counter-Strike 2", "Roblox", T("Сеть и DNS", "Мережа та DNS", "Network & DNS"), "Input Lag" };
            for (int i = 0; i < nav.Count; i++) nav[i].Text = "   " + names[i];
        }

        void Ok(string m) { status.Text = "   [OK] " + m; }
        Panel Card(int x, int y, int w, int h) { return new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = bgCard }; }
        Button Btn(string t, int x, int y, int w, bool pri, Action act)
        {
            Button b = new Button { Text = t, Location = new Point(x, y), Size = new Size(w, 34), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, pri ? FontStyle.Bold : FontStyle.Regular), BackColor = pri ? accent : Color.FromArgb(35, 40, 37), ForeColor = pri ? Color.Black : textMain, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => act(); return b;
        }
        void Row(int y, string t, string d, Action on, Action off)
        {
            Panel p = Card(25, y, 880, 74);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(16, 12), AutoSize = true });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 9), ForeColor = textDim, Location = new Point(16, 39), AutoSize = true });
            p.Controls.Add(Btn(T("Включить", "Увімкнути", "Enable"), 660, 20, 100, true, on));
            p.Controls.Add(Btn(T("Откатить", "Відкотити", "Revert"), 768, 20, 96, false, off));
            content.Controls.Add(p);
        }
        void SingleRow(int y, string t, string d, string btnText, Action act)
        {
            Panel p = Card(25, y, 880, 74);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(16, 12), AutoSize = true });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 9), ForeColor = textDim, Location = new Point(16, 39), AutoSize = true });
            p.Controls.Add(Btn(btnText, 730, 20, 134, true, act));
            content.Controls.Add(p);
        }

        void Tab(int idx)
        {
            curTab = idx;
            for (int i = 0; i < nav.Count; i++) { nav[i].BackColor = i == idx ? Color.FromArgb(30, 36, 32) : bgSide; nav[i].ForeColor = i == idx ? accent : textDim; }
            content.Controls.Clear();
            if (idx == 0) Home(); if (idx == 1) WinOpt(); if (idx == 2) Cs2Tab(); if (idx == 3) RobloxTab(); if (idx == 4) Net(); if (idx == 5) InputLag();
        }

        string Wmi(string c, string p) { try { using (var s = new ManagementObjectSearcher("SELECT " + p + " FROM " + c)) foreach (ManagementObject o in s.Get()) if (o[p] != null) return o[p].ToString().Trim(); } catch { } return "N/A"; }

        void Home()
        {
            content.Controls.Add(new Label { Text = T("Конфигурация системы", "Конфігурація системи", "System Configuration"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            long rb = 0; long.TryParse(Wmi("Win32_ComputerSystem", "TotalPhysicalMemory"), out rb);
            string[] t = { T("Процессор", "Процесор", "Processor"), T("Видеокарта", "Відеокарта", "Graphics Card"), T("Память", "Пам'ять", "Memory"), T("Диск C:", "Диск C:", "Drive C:") };
            string[] v = { Wmi("Win32_Processor", "Name"), Wmi("Win32_VideoController", "Name"), (rb > 0 ? Math.Round(rb / 1073741824.0) + " GB RAM" : "N/A"), Math.Round(new DriveInfo("C").AvailableFreeSpace / 1073741824.0) + " GB Free" };
            for (int i = 0; i < 4; i++)
            {
                Panel c = Card(25 + (i % 2) * 305, 65 + (i / 2) * 105, 290, 90);
                c.Controls.Add(new Label { Text = t[i], Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = accent, Location = new Point(15, 12), AutoSize = true });
                c.Controls.Add(new Label { Text = v[i], Font = new Font("Segoe UI", 9.5f), ForeColor = textMain, Location = new Point(15, 38), Size = new Size(265, 42) });
                content.Controls.Add(c);
            }

            Panel log = Card(640, 65, 285, 330);            log.Controls.Add(new Label { Text = T("Mini Patch v1.2.1 (Обновления)", "Mini Patch v1.2.1 (Оновлення)", "Mini Patch v1.2.1 (Changelog)"), Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = accent, Location = new Point(16, 15), AutoSize = true });
            string notes = T(
                "• Отдельные вкладки CS2 и Roblox\n\n• Кнопки выбора FPS в Roblox:\n   60, 144, 240, 360, 480, 999\n\n• В Roblox добавлено:\n   - Удаление текстур и неба\n   - Отключение травы\n   - Отключение теней и PostFX\n\n• Перевод всех вкладок:\n   RU / UA / EN\n\n• TCP-оптимизация сети",
                "• Окремі вкладки CS2 та Roblox\n\n• Кнопки вибору FPS у Roblox:\n   60, 144, 240, 360, 480, 999\n\n• У Roblox додано:\n   - Видалення текстур та неба\n   - Вимкнення трави\n   - Вимкнення тіней та PostFX\n\n• Переклад усіх вкладок:\n   RU / UA / EN\n\n• TCP-оптимізація мережі",
                "• Separate CS2 & Roblox tabs\n\n• Preset FPS buttons in Roblox:\n   60, 144, 240, 360, 480, 999\n\n• Added to Roblox:\n   - Remove textures & sky\n   - Disable grass\n   - Disable shadows & PostFX\n\n• Full translation:\n   RU / UA / EN\n\n• TCP network optimization"
            );
            log.Controls.Add(new Label { Text = notes, Font = new Font("Segoe UI", 9), ForeColor = textMain, Location = new Point(16, 48), Size = new Size(255, 265) });
            content.Controls.Add(log);

            Panel q = Card(25, 285, 595, 110);
            q.Controls.Add(new Label { Text = T("Быстрый игровой буст (1 клик)", "Швидкий ігровий буст (1 клік)", "Quick Gaming Boost (1-Click)"), Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 18), AutoSize = true });
            q.Controls.Add(new Label { Text = T("Очистка Temp, схема питания Max Performance, сброс DNS и кэша GPU.", "Очищення Temp, схема живлення Max Performance, скидання DNS та кешу GPU.", "Clean Temp, Max Performance Power Plan, Flush DNS & GPU Cache."), Font = new Font("Segoe UI", 9), ForeColor = textDim, Location = new Point(20, 48), Size = new Size(375, 42) });
            q.Controls.Add(Btn(T("ЗАПУСТИТЬ БУСТ", "ЗАПУСТИТИ БУСТ", "RUN BOOST"), 410, 36, 165, true, () => {
                Cmd("del /f /q \"%temp%\\*.*\" & del /f /q \"C:\\Windows\\Temp\\*.*\" & ipconfig /flushdns");
                Cmd("powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
                CleanGpu(); Ok(T("Быстрый игровой буст выполнен!", "Швидкий ігровий буст виконано!", "Quick Gaming Boost completed!"));
            }));
            content.Controls.Add(q);
        }

        void WinOpt()
        {
            content.Controls.Add(new Label { Text = T("Оптимизация Windows (Pro Tweaks)", "Оптимізація Windows (Pro Tweaks)", "Windows Optimization (Pro Tweaks)"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, T("Максимальная мощность и очистка Temp", "Максимальна потужність та очищення Temp", "Max Power Plan & Temp Clean"), T("Включает Max Performance, убирает троттлинг CPU и чистит Temp.", "Вмикає Max Performance, прибирає тротлінг CPU та чистить Temp.", "Enables Max Performance, 100% CPU state and cleans Temp files."),
                () => { Cmd("del /f /q \"%temp%\\*.*\" & del /f /q \"C:\\Windows\\Temp\\*.*\" & sc stop SysMain & powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setactive e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setacvalueindex scheme_current sub_processor PROCTHROTTLEMIN 100 & powercfg -setactive scheme_current"); Ok(T("Игровой режим питания 100% CPU включен!", "Ігровий режим живлення 100% CPU увімкнено!", "Max Power Plan 100% CPU enabled!")); },
                () => { Cmd("powercfg -setactive 381b4222-f694-41f0-9685-ff5bb260df2e & sc start SysMain"); Ok(T("Обычный режим питания возвращен.", "Звичайний режим живлення повернуто.", "Balanced Power Plan restored.")); });
            Row(148, T("HAGS (Аппаратное ускорение GPU) + Game Mode", "HAGS (Апаратне прискорення GPU) + Game Mode", "HAGS (Hardware GPU Scheduling) + Game Mode"), T("Снижает нагрузку на CPU при рендере и включает игровой режим.", "Знижує навантаження на CPU при рендері та вмикає ігровий режим.", "Reduces CPU render overhead and activates Windows Game Mode."),
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord); Ok(T("HAGS и Game Mode включены!", "HAGS та Game Mode увімкнено!", "HAGS & Game Mode enabled!")); },
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1, RegistryValueKind.DWord); Ok(T("HAGS возвращен по умолчанию.", "HAGS повернуто за замовчуванням.", "HAGS reverted to default.")); });
            Row(231, T("Отключение GameDVR, FSO, фона UWP и мыши 1:1", "Вимкнення GameDVR, FSO, фону UWP та миші 1:1", "Disable GameDVR, FSO, Background Apps & 1:1 Mouse"), T("Убирает запись экрана, оптимизацию во весь экран и акселерацию.", "Прибирає запис екрана, оптимізацію на весь екран та акселерацию.", "Disables screen recording, fullscreen optimizations and acceleration."),
                () => { Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String); Ok(T("GameDVR, FSO и фон отключены!", "GameDVR, FSO та фон вимкнено!", "GameDVR, FSO & background apps disabled!")); },
                () => { Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1, RegistryValueKind.DWord); try { var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR", true); if (k != null) { k.DeleteValue("AllowGameDVR", false); k.Close(); } } catch { } Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "1", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "6", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "10", RegistryValueKind.String); Ok(T("Настройки Windows возвращены.", "Налаштування Windows повернуто.", "Windows defaults restored.")); });
            Row(314, T("Игровой приоритет MMCSS (CPU / GPU) и сеть", "Ігровий пріоритет MMCSS (CPU / GPU) та мережа", "MMCSS Gaming Priority (CPU / GPU) & Network"), T("Выделяет максимум ресурсов планировщика под активную игру.", "Виділяє максимум ресурсів планувальника під активну гру.", "Allocates maximum multimedia scheduler resources to games."),
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", unchecked((int)0xffffffff), RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6, RegistryValueKind.DWord); Ok(T("Приоритет MMCSS оптимизирован!", "Пріоритет MMCSS оптимізовано!", "MMCSS priority optimized!")); },
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 20, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 2, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 2, RegistryValueKind.DWord); Ok(T("MMCSS возвращен по умолчанию.", "MMCSS повернуто за замовчуванням.", "MMCSS reverted to default.")); });
            Row(397, T("Таймеры BCDEDIT и отключение телеметрии", "Таймери BCDEDIT та вимкнення телеметрії", "BCDEDIT Timers & Disable Telemetry"), T("Стабилизирует фреймтайм и останавливает службу DiagTrack.", "Стабілізує фреймтайм та зупиняє службу DiagTrack.", "Stabilizes frametime and disables DiagTrack telemetry."),
                () => { Cmd("bcdedit /set disabledynamictick yes & sc config DiagTrack start= disabled & sc stop DiagTrack"); Ok(T("Динамические тики и телеметрия отключены!", "Динамічні тіки та телеметрію вимкнено!", "Dynamic tick & telemetry disabled!")); },                () => { Cmd("bcdedit /deletevalue disabledynamictick & sc config DiagTrack start= auto & sc start DiagTrack"); Ok(T("Таймеры и телеметрия возвращены.", "Таймери та телеметрію повернуто.", "Timers & telemetry restored.")); });
            SingleRow(480, T("Очистка кэша шейдеров видеокарты", "Очищення кешу шейдерів відеокарти", "Clean GPU Shader Cache"), T("Удаляет устаревший кэш AMD, NVIDIA и DirectX.", "Видаляє застарілий кеш AMD, NVIDIA та DirectX.", "Deletes old AMD, NVIDIA and DirectX shader cache."), T("Удалить", "Видалити", "Delete"),
                () => { CleanGpu(); Ok(T("Кэш шейдеров AMD / NVIDIA / DirectX удален!", "Кеш шейдерів AMD / NVIDIA / DirectX видалено!", "GPU Shader Cache deleted!")); });
            content.Controls.Add(new Panel { Location = new Point(25, 560), Size = new Size(10, 20), BackColor = bgMain });
        }
    }
}

