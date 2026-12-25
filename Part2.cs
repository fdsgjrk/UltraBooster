using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UltraBooster
{
    public partial class MainForm : Form
    {
        void Games()
        {
            content.Controls.Add(new Label { Text = "Оптимизация CS2 и Roblox", Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, "Counter-Strike 2 (Приоритет + GPU + Бэкап конфигов)", "Высокий приоритет cs2.exe, High Performance GPU, чистка кэша и бэкап cfg на Рабочий стол.",
                () => {
                    object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                    string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                    string exe = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe");
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
                    if (File.Exists(exe)) Reg(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;", RegistryValueKind.String);
                    Cmd("del /f /q \"" + stm + "\\dumps\\*.*\" & del /f /q \"" + stm + "\\steamapps\\shadercache\\730\\*.*\"");
                    string ud = Path.Combine(stm, "userdata");
                    if (Directory.Exists(ud)) foreach (var d in Directory.GetDirectories(ud)) { string cfg = Path.Combine(d, @"730\local\cfg"); if (Directory.Exists(cfg)) Cmd("xcopy \"" + cfg + "\\*.*\" \"" + Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\\CS2_Backup\\" + Path.GetFileName(d) + "\\\" /s /y /q"); }
                    Ok("CS2 оптимизирована, конфиги сохранены на Рабочий стол!");
                },
                () => { try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe", false); } catch { } try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", true)) if (k != null) k.DeleteValue("cs2.exe", false); } catch { } Ok("Приоритет CS2 сброшен."); });

            Panel rbx = Card(25, 150, 760, 95);
            rbx.Controls.Add(new Label { Text = "Roblox FPS Unlocker + FFlags", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(16, 12), AutoSize = true });
            rbx.Controls.Add(new Label { Text = "Отключает пост-обработку, тени, траву и снимает лимит FPS.", Font = new Font("Segoe UI", 8.8f), ForeColor = textDim, Location = new Point(16, 36), AutoSize = true });
            TextBox fb = new TextBox { Text = "240", Location = new Point(16, 60), Size = new Size(70, 24), BackColor = bgMain, ForeColor = accent, BorderStyle = BorderStyle.FixedSingle };
            rbx.Controls.Add(fb);
            rbx.Controls.Add(Btn("Применить FPS", 520, 30, 120, true, () => {
                int fps = 240; int.TryParse(fb.Text, out fps);
                Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RobloxPlayerBeta.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
                string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
                if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd)) if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))) { string cs = Path.Combine(d, "ClientSettings"); Directory.CreateDirectory(cs); File.WriteAllText(Path.Combine(cs, "ClientAppSettings.json"), "{\"DFIntTaskSchedulerTargetFps\": " + fps + ", \"FFlagDisablePostFx\": true, \"FIntRenderShadowIntensity\": 0, \"FIntFRMMinGrassDistance\": 0, \"FIntFRMMaxGrassDistance\": 0}"); }
                Ok("Roblox оптимизирован (" + fps + " FPS)!");
            }));
            rbx.Controls.Add(Btn("Сбросить 60 FPS", 648, 30, 98, false, () => {
                try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RobloxPlayerBeta.exe", false); } catch { }
                string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
                if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd)) try { File.Delete(Path.Combine(d, @"ClientSettings\ClientAppSettings.json")); } catch { }
                Ok("Roblox сброшен на 60 FPS.");
            }));
            content.Controls.Add(rbx);
        }

        void Net()
        {
            content.Controls.Add(new Label { Text = "Сеть, DNS и Пинг до Европы", Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, "Игровой DNS Cloudflare (1.1.1.1 / 1.0.0.1)", "Снижает задержку отклика DNS и очищает сетевой кэш.",
                () => { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" static 1.1.1.1 primary & netsh interface ipv4 add dnsservers name=\"" + n.Name + "\" 1.0.0.1 index=2"); Cmd("ipconfig /flushdns"); Ok("Установлен DNS 1.1.1.1!"); },
                () => { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" source=dhcp"); Cmd("ipconfig /flushdns"); Ok("Возвращен автоматический DNS."); });

            Panel pc = Card(25, 155, 760, 185);
            Label po = new Label { Text = "Нажмите кнопку для замера пинга до серверов CS2 в Европе...", Font = new Font("Consolas", 10), ForeColor = textMain, Location = new Point(20, 60), Size = new Size(720, 110) };
            pc.Controls.Add(new Label { Text = "Проверка пинга (Европа)", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(20, 18), AutoSize = true });
            pc.Controls.Add(Btn("Замерить пинг", 600, 14, 140, true, () => {
                po.Text = "Замер..."; Application.DoEvents();
                var hs = new Dictionary<string, string> { { "Cloudflare", "1.1.1.1" }, { "Польша (Варшава)", "212.77.98.9" }, { "Германия (Франкфурт)", "213.133.98.98" }, { "Швеция (Стокгольм)", "213.80.98.2" } };
                List<string> r = new List<string>();
                using (Ping p = new Ping()) foreach (var h in hs) { try { var x = p.Send(h.Value, 800); r.Add(h.Key.PadRight(22) + ": " + (x.Status == IPStatus.Success ? x.RoundtripTime + " мс" : "Таймаут")); } catch { r.Add(h.Key.PadRight(22) + ": Ошибка"); } }
                po.Text = string.Join("\r\n", r); Ok("Замер пинга завершен.");
            }));
            pc.Controls.Add(po); content.Controls.Add(pc);
        }

        void InputLag()
        {
            content.Controls.Add(new Label { Text = "Снижение задержки ввода (Input Lag)", Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, "Оптимизация буферов клавиатуры и мыши + Win32Priority", "Очередь событий HID 32, отключение залипания клавиш и приоритет окон 26 (hex).",
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, RegistryValueKind.DWord); Ok("Твики Input Lag применены! Перезагрузите ПК."); },
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "510", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "126", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1, RegistryValueKind.DWord); Ok("Настройки ввода возвращены!"); });
        }

        void CleanGpu() { string l = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); Cmd("del /f /q \"" + l + "\\AMD\\DxCache\\*.*\" \"" + l + "\\AMD\\GLCache\\*.*\" \"" + l + "\\NVIDIA\\DXCache\\*.*\" \"" + l + "\\NVIDIA\\GLCache\\*.*\" \"" + l + "\\D3DSCache\\*.*\""); }
        void Cmd(string c) { try { var pr = Process.Start(new ProcessStartInfo("cmd.exe", "/c " + c) { CreateNoWindow = true, UseShellExecute = false }); if (pr != null) pr.WaitForExit(3000); } catch { } }
        void Reg(RegistryKey r, string p, string n, object v, RegistryValueKind k) { try { using (var key = r.CreateSubKey(p)) if (key != null) key.SetValue(n, v, k); } catch { } }
    }
}