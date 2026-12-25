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

        public MainForm()
        {
            Text = "UltraBooster v1.1"; Size = new Size(1050, 630); StartPosition = FormStartPosition.CenterScreen;
            BackColor = bgMain; ForeColor = textMain; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel side = new Panel { Dock = DockStyle.Left, Width = 210, BackColor = bgSide };
            side.Controls.Add(new Label { Text = "UB  UltraBooster", Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = accent, Location = new Point(18, 22), AutoSize = true });

            string[] tabs = { "Главная", "Оптимизация", "CS2 и Roblox", "Сеть и DNS", "Input Lag" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                Button b = new Button { Text = "   " + tabs[i], Size = new Size(180, 40), Location = new Point(15, 75 + i * 48), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10), TextAlign = ContentAlignment.MiddleLeft, ForeColor = textDim, BackColor = bgSide, Cursor = Cursors.Hand };
                b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => Tab(idx);
                nav.Add(b); side.Controls.Add(b);
            }

            content = new Panel { Dock = DockStyle.Fill, BackColor = bgMain, AutoScroll = true };
            status = new Label { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.FromArgb(22, 26, 24), ForeColor = accent, Font = new Font("Segoe UI", 9.5f), TextAlign = ContentAlignment.MiddleLeft, Text = "   Готов к работе [v1.1]." };
            Controls.Add(content); Controls.Add(status); Controls.Add(side);
            Tab(0);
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
            Panel p = Card(25, y, 760, 72);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(16, 12), AutoSize = true });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 8.8f), ForeColor = textDim, Location = new Point(16, 38), AutoSize = true });
            p.Controls.Add(Btn("Включить", 545, 19, 98, true, on));
            p.Controls.Add(Btn("Откатить", 650, 19, 95, false, off));
            content.Controls.Add(p);
        }
        void SingleRow(int y, string t, string d, string btnText, Action act)
        {
            Panel p = Card(25, y, 760, 72);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(16, 12), AutoSize = true });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 8.8f), ForeColor = textDim, Location = new Point(16, 38), AutoSize = true });
            p.Controls.Add(Btn(btnText, 615, 19, 130, true, act));
            content.Controls.Add(p);
        }

        void Tab(int idx)
        {
            for (int i = 0; i < nav.Count; i++) { nav[i].BackColor = i == idx ? Color.FromArgb(30, 36, 32) : bgSide; nav[i].ForeColor = i == idx ? accent : textDim; }
            content.Controls.Clear();
            if (idx == 0) Home(); if (idx == 1) WinOpt(); if (idx == 2) Games(); if (idx == 3) Net(); if (idx == 4) InputLag();
        }

        string Wmi(string c, string p) { try { using (var s = new ManagementObjectSearcher("SELECT " + p + " FROM " + c)) foreach (ManagementObject o in s.Get()) if (o[p] != null) return o[p].ToString().Trim(); } catch { } return "N/A"; }

        void Home()
        {
            content.Controls.Add(new Label { Text = "Конфигурация системы", Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            long rb = 0; long.TryParse(Wmi("Win32_ComputerSystem", "TotalPhysicalMemory"), out rb);
            string[] t = { "Процессор", "Видеокарта", "Память", "Диск C:" };
            string[] v = { Wmi("Win32_Processor", "Name"), Wmi("Win32_VideoController", "Name"), (rb > 0 ? Math.Round(rb / 1073741824.0) + " ГБ ОЗУ" : "N/A"), Math.Round(new DriveInfo("C").AvailableFreeSpace / 1073741824.0) + " ГБ свободно" };
            for (int i = 0; i < 4; i++)
            {
                Panel c = Card(25 + (i % 2) * 385, 65 + (i / 2) * 95, 370, 82);
                c.Controls.Add(new Label { Text = t[i], Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = accent, Location = new Point(15, 12), AutoSize = true });
                c.Controls.Add(new Label { Text = v[i], Font = new Font("Segoe UI", 9.5f), ForeColor = textMain, Location = new Point(15, 38), Size = new Size(340, 35) });
                content.Controls.Add(c);
            }
            Panel q = Card(25, 275, 755, 105);
            q.Controls.Add(new Label { Text = "Быстрый игровой буст (1 клик)", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 18), AutoSize = true });
            q.Controls.Add(new Label { Text = "Очистка Temp, схема питания Max Performance, сброс DNS и кэша GPU.", Font = new Font("Segoe UI", 9), ForeColor = textDim, Location = new Point(20, 48), AutoSize = true });
            q.Controls.Add(Btn("ЗАПУСТИТЬ БУСТ", 560, 35, 175, true, () => {
                Cmd("del /f /q \"%temp%\\*.*\" & del /f /q \"C:\\Windows\\Temp\\*.*\" & ipconfig /flushdns");
                Cmd("powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
                CleanGpu(); Ok("Быстрый игровой буст выполнен!");
            }));
            content.Controls.Add(q);
        }

        void WinOpt()
        {
            content.Controls.Add(new Label { Text = "Оптимизация Windows (YouTube & Pro Tweaks)", Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });

            Row(65, "Максимальная мощность и очистка Temp", "Включает Max Performance, убирает троттлинг CPU и удаляет временные файлы.",
                () => { Cmd("del /f /q \"%temp%\\*.*\" & del /f /q \"C:\\Windows\\Temp\\*.*\" & sc stop SysMain & powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setactive e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setacvalueindex scheme_current sub_processor PROCTHROTTLEMIN 100 & powercfg -setactive scheme_current"); Ok("Игровой режим питания 100% CPU включен!"); },
                () => { Cmd("powercfg -setactive 381b4222-f694-41f0-9685-ff5bb260df2e & sc start SysMain"); Ok("Обычный режим питания возвращен."); });

            Row(148, "HAGS (Аппаратное ускорение GPU) + Игровой режим", "Снижает нагрузку на процессор при отрисовке кадров и активирует Game Mode.",
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord); Ok("HAGS и Game Mode включены! (Нужен перезапуск ПК)"); },
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1, RegistryValueKind.DWord); Ok("HAGS возвращен по умолчанию."); });

            Row(231, "Отключение GameDVR, FSO, фоновых приложений и мыши 1:1", "Убирает запись экрана, оптимизацию во весь экран, фон UWP и акселерацию.",
                () => { Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String); Ok("GameDVR, FSO, фон и акселерация отключены!"); },
                () => { Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1, RegistryValueKind.DWord); try { var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR", true); if (k != null) { k.DeleteValue("AllowGameDVR", false); k.Close(); } } catch { } Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "1", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "6", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "10", RegistryValueKind.String); Ok("Настройки Windows возвращены."); });

            Row(314, "Игровой приоритет MMCSS (CPU / GPU) и троттлинг сети", "Выделяет максимум ресурсов планировщика под игру и снимает лимит пакетов.",
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", unchecked((int)0xffffffff), RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6, RegistryValueKind.DWord); Ok("Приоритет MMCSS и сети оптимизирован!"); },
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 20, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 2, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 2, RegistryValueKind.DWord); Ok("MMCSS возвращен по умолчанию."); });

            Row(397, "Таймеры BCDEDIT (DisableDynamicTick) и Телеметрия", "Стабилизирует фреймтайм (убирает статтеры) и отключает сбор данных DiagTrack.",
                () => { Cmd("bcdedit /set disabledynamictick yes & sc config DiagTrack start= disabled & sc stop DiagTrack"); Ok("Динамические тики и телеметрия отключены!"); },
                () => { Cmd("bcdedit /deletevalue disabledynamictick & sc config DiagTrack start= auto & sc start DiagTrack"); Ok("Таймеры и телеметрия возвращены."); });

            Row(480, "Отключение энергосбережения PCI-E и USB портов", "Запрещает видеокарте и игровой периферии уходить в режим сна.",
                () => { Cmd("powercfg -setacvalueindex scheme_current 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 0 & powercfg -setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0 & powercfg -setactive scheme_current"); Ok("Энергосбережение PCI-E и USB отключено!"); },
                () => { Cmd("powercfg -setacvalueindex scheme_current 501a4d13-42af-4429-9fd1-a8218c268e20 ee12f906-d277-404b-b6da-e5fa1a576df5 2 & powercfg -setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1 & powercfg -setactive scheme_current"); Ok("Энергосбережение портов возвращено."); });

            SingleRow(563, "Очистка кэша шейдеров видеокарты", "Полностью удаляет устаревший кэш AMD, NVIDIA и DirectX для устранения фризов.", "Удалить",
                () => { CleanGpu(); Ok("Кэш шейдеров AMD / NVIDIA / DirectX полностью удален!"); });

            Panel spacer = new Panel { Location = new Point(25, 645), Size = new Size(10, 20), BackColor = bgMain };
            content.Controls.Add(spacer);
        }
    }
}
