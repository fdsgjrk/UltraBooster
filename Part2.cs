using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UltraBooster
{
    public partial class MainForm : Form
    {
        void Cs2Tab()
        {
            content.Controls.Add(new Label { Text = T("Оптимизация Counter-Strike 2", "Оптимізація Counter-Strike 2", "Counter-Strike 2 Optimization"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, T("Приоритет CPU/GPU + Очистка кэша + Бэкап конфигов", "Пріоритет CPU/GPU + Очищення кешу + Бекап конфігів", "CPU/GPU Priority + Cache Clean + Config Backup"), T("Высокий приоритет cs2.exe, High Performance GPU, чистка кэша 730 и бэкап cfg на Рабочий стол.", "Високий пріоритет cs2.exe, High Performance GPU, чистка кешу 730 та бекап cfg на Робочий стіл.", "High CPU priority for cs2.exe, High Performance GPU, shader cache clean & cfg backup."),
                () => {
                    object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                    string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                    string exe = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe");
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
                    if (File.Exists(exe)) Reg(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;", RegistryValueKind.String);
                    Cmd("del /f /q \"" + stm + "\\dumps\\*.*\" & del /f /q \"" + stm + "\\appcache\\httpcache\\*.*\" & del /f /q \"" + stm + "\\steamapps\\shadercache\\730\\*.*\"");
                    string ud = Path.Combine(stm, "userdata");
                    if (Directory.Exists(ud)) foreach (var d in Directory.GetDirectories(ud)) { string cfg = Path.Combine(d, @"730\local\cfg"); if (Directory.Exists(cfg)) Cmd("xcopy \"" + cfg + "\\*.*\" \"" + Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\\CS2_Backup\\" + Path.GetFileName(d) + "\\\" /s /y /q"); }
                    Ok(T("CS2 оптимизирована, конфиги сохранены на Рабочий стол!", "CS2 оптимізовано, конфіги збережено на Робочий стіл!", "CS2 optimized, configs backed up to Desktop!"));
                },
                () => {
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe", false); } catch { }
                    try { var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", true); if (k != null) { foreach (var n in k.GetValueNames()) if (n.EndsWith("cs2.exe", StringComparison.OrdinalIgnoreCase)) k.DeleteValue(n, false); k.Close(); } } catch { }
                    Ok(T("Настройки CS2 сброшены по умолчанию.", "Налаштування CS2 скинуто за замовчуванням.", "CS2 settings reverted to default."));
                });
        }

        void SetRbxFps(int fps)
        {
            Cmd("taskkill /f /im RobloxPlayerBeta.exe");
            Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RobloxPlayerBeta.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
            string rbxRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");
            string xmlPath = Path.Combine(rbxRoot, "GlobalBasicSettings_13.xml");
            if (File.Exists(xmlPath))
            {
                try { string xml = File.ReadAllText(xmlPath); xml = Regex.Replace(xml, @"<int name=""FramerateCap"">\d+</int>", "<int name=\"FramerateCap\">" + fps + "</int>"); File.WriteAllText(xmlPath, xml); } catch { }
            }
            string vd = Path.Combine(rbxRoot, "Versions");
            if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd))
            {
                string exe = Path.Combine(d, "RobloxPlayerBeta.exe");
                if (File.Exists(exe))
                {
                    Reg(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;", RegistryValueKind.String);
                    string cs = Path.Combine(d, "ClientSettings"); Directory.CreateDirectory(cs);
                    File.WriteAllText(Path.Combine(cs, "ClientAppSettings.json"), "{\"DFIntTaskSchedulerTargetFps\": " + fps + "}");
                }
            }
            Ok(T("Лимит FPS в Roblox: " + fps + " FPS!", "Ліміт FPS у Roblox: " + fps + " FPS!", "Roblox FPS limit set to: " + fps + " FPS!"));
        }

        void SetRbxFlag(string key, string val, string msgOk)
        {
            Cmd("taskkill /f /im RobloxPlayerBeta.exe");
            string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
            if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd)) if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe")))
            {
                string cs = Path.Combine(d, "ClientSettings"); Directory.CreateDirectory(cs);
                string f = Path.Combine(cs, "ClientAppSettings.json");
                string cur = File.Exists(f) ? File.ReadAllText(f).Trim() : "{}";
                if (cur.EndsWith("}")) cur = cur.Substring(0, cur.Length - 1).Trim();
                if (cur.Length > 2 && !cur.EndsWith(",")) cur += ",";
                File.WriteAllText(f, cur + " \"" + key + "\": " + val + " }");
            }
            Ok(msgOk);
        }
        void RobloxTab()
        {
            content.Controls.Add(new Label { Text = T("Оптимизация Roblox (FPS и Графика)", "Оптимізація Roblox (FPS та Графіка)", "Roblox Optimization (FPS & Graphics)"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Panel fpsCard = Card(25, 65, 880, 105);
            fpsCard.Controls.Add(new Label { Text = T("Выбор ограничения FPS (Автозакрытие Roblox + XML)", "Вибір обмеження FPS (Автозакриття Roblox + XML)", "Select FPS Limit (Auto-close Roblox + XML)"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(16, 12), AutoSize = true });
            fpsCard.Controls.Add(new Label { Text = T("Нажмите на нужный лимит — программа закроет Roblox и пропишет FPS в GlobalBasicSettings_13.xml:", "Натисніть на потрібний ліміт — програма закриє Roblox та пропише FPS у GlobalBasicSettings_13.xml:", "Click a preset — closes Roblox and patches FramerateCap in GlobalBasicSettings_13.xml:"), Font = new Font("Segoe UI", 9), ForeColor = textDim, Location = new Point(16, 36), AutoSize = true });

            int[] presets = new int[] { 60, 144, 240, 360, 480, 999 };
            for (int i = 0; i < presets.Length; i++)
            {
                int val = presets[i];
                fpsCard.Controls.Add(Btn(val + " FPS", 16 + i * 112, 62, 102, val != 60, () => SetRbxFps(val)));
            }
            content.Controls.Add(fpsCard);

            Row(185, T("Удаление текстур и неба (Potato / Max FPS Mode)", "Видалення текстур та неба (Potato / Max FPS Mode)", "Remove Textures & Sky (Potato / Max FPS Mode)"), T("Убирает текстуры поверхностей и небо (сохраняет бэкап для отката).", "Прибирає текстури поверхонь та небо (зберігає бекап для відкату).", "Removes surface textures and skyboxes (keeps backup for revert)."),
                () => {
                    Cmd("taskkill /f /im RobloxPlayerBeta.exe");
                    string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
                    if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd)) if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe")))
                    {
                        string tex = Path.Combine(d, @"PlatformContent\pc\textures");
                        string sky = Path.Combine(d, @"content\sky");
                        string bak = Path.Combine(d, "UB_Backup");
                        if (Directory.Exists(tex)) { Directory.CreateDirectory(Path.Combine(bak, "textures")); Cmd("robocopy \"" + tex + "\" \"" + Path.Combine(bak, "textures") + "\" /E /MOVE /NFL /NDL /NJH /NJS"); Directory.CreateDirectory(tex); }
                        if (Directory.Exists(sky)) { Directory.CreateDirectory(Path.Combine(bak, "sky")); Cmd("robocopy \"" + sky + "\" \"" + Path.Combine(bak, "sky") + "\" /E /MOVE /NFL /NDL /NJH /NJS"); Directory.CreateDirectory(sky); }
                    }
                    Ok(T("Текстуры и небо в Roblox удалены!", "Текстури та небо у Roblox видалено!", "Roblox textures & sky removed!"));
                },
                () => {
                    Cmd("taskkill /f /im RobloxPlayerBeta.exe");
                    string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
                    if (Directory.Exists(vd)) foreach (var d in Directory.GetDirectories(vd))
                    {
                        string bak = Path.Combine(d, "UB_Backup");
                        if (Directory.Exists(Path.Combine(bak, "textures"))) Cmd("robocopy \"" + Path.Combine(bak, "textures") + "\" \"" + Path.Combine(d, @"PlatformContent\pc\textures") + "\" /E /MOVE /NFL /NDL /NJH /NJS");
                        if (Directory.Exists(Path.Combine(bak, "sky"))) Cmd("robocopy \"" + Path.Combine(bak, "sky") + "\" \"" + Path.Combine(d, @"content\sky") + "\" /E /MOVE /NFL /NDL /NJH /NJS");
                    }
                    Ok(T("Текстуры и небо Roblox восстановлены!", "Текстури та небо Roblox відновлено!", "Roblox textures & sky restored!"));
                });

            Row(272, T("Отключение травы (No Grass)", "Вимкнення трави (No Grass)", "Disable Grass (No Grass)"), T("Убирает отрисовку 3D-травы на картах для прироста FPS.", "Прибирає відмальовку 3D-трави на картах для приросту FPS.", "Disables 3D grass rendering on maps for higher FPS."),
                () => { SetRbxFlag("FIntFRMMinGrassDistance", "0", T("Трава отключена!", "Траву вимкнено!", "Grass disabled!")); SetRbxFlag("FIntFRMMaxGrassDistance", "0", T("Трава отключена!", "Траву вимкнено!", "Grass disabled!")); },
                () => { SetRbxFlag("FIntFRMMinGrassDistance", "100", T("Трава возвращена.", "Траву повернуто.", "Grass restored.")); SetRbxFlag("FIntFRMMaxGrassDistance", "250", T("Трава возвращена.", "Траву повернуто.", "Grass restored.")); });

            Row(359, T("Отключение теней и пост-обработки (No Shadows / PostFX)", "Вимкнення тіней та пост-обробки (No Shadows / PostFX)", "Disable Shadows & PostFX"), T("Выключает динамические тени, свечение и размытие.", "Вимикає динамічні тіні, світіння та розмиття.", "Turns off dynamic shadows, bloom and blur effects."),
                () => { SetRbxFlag("FIntRenderShadowIntensity", "0", T("Тени и PostFX отключены!", "Тіні та PostFX вимкнено!", "Shadows & PostFX disabled!")); SetRbxFlag("FFlagDisablePostFx", "true", T("Тени и PostFX отключены!", "Тіні та PostFX вимкнено!", "Shadows & PostFX disabled!")); },
                () => { SetRbxFlag("FIntRenderShadowIntensity", "75", T("Тени и PostFX возвращены.", "Тіні та PostFX повернуто.", "Shadows & PostFX restored.")); SetRbxFlag("FFlagDisablePostFx", "false", T("Тени и PostFX возвращены.", "Тіні та PostFX повернуто.", "Shadows & PostFX restored.")); });
        }

        void Net()
        {
            content.Controls.Add(new Label { Text = T("Сеть, DNS и Пинг до Европы", "Мережа, DNS та Пінг до Європи", "Network, DNS & EU Server Ping"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, T("Игровой DNS Cloudflare (1.1.1.1 / 1.0.0.1)", "Ігровий DNS Cloudflare (1.1.1.1 / 1.0.0.1)", "Cloudflare Gaming DNS (1.1.1.1 / 1.0.0.1)"), T("Снижает задержку отклика DNS и очищает сетевой кэш.", "Знижує затримку відгуку DNS та очищає мережевий кеш.", "Reduces DNS lookup latency and flushes network cache."),
                () => { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" static 1.1.1.1 primary & netsh interface ipv4 add dnsservers name=\"" + n.Name + "\" 1.0.0.1 index=2"); Cmd("ipconfig /flushdns"); Ok(T("Установлен DNS Cloudflare 1.1.1.1!", "Встановлено DNS Cloudflare 1.1.1.1!", "Cloudflare DNS 1.1.1.1 applied!")); },
                () => { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" source=dhcp"); Cmd("ipconfig /flushdns"); Ok(T("Возвращен автоматический DNS.", "Повернуто автоматичний DNS.", "Automatic DHCP DNS restored.")); });
            Row(152, T("Оптимизация пакетов TCP (Отключение алгоритма Нейгла)", "Оптимізація пакетів TCP (Вимкнення алгоритму Нейгла)", "TCP Packet Optimization (Disable Nagle's Algorithm)"), T("Включает TcpAckFrequency=1 и TCPNoDelay=1 для мгновенной отправки пакетов.", "Вмикає TcpAckFrequency=1 та TCPNoDelay=1 для миттєвої відправки пакетів.", "Sets TcpAckFrequency=1 & TCPNoDelay=1 for instant packet delivery."),
                () => { try { using (var ifs = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true)) if (ifs != null) foreach (var sub in ifs.GetSubKeyNames()) using (var k = ifs.OpenSubKey(sub, true)) if (k != null) { k.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord); k.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord); } } catch { } Ok(T("Сетевые пакеты TCP оптимизированы!", "Мережеві пакети TCP оптимізовано!", "TCP packet delivery optimized!")); },
                () => { try { using (var ifs = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true)) if (ifs != null) foreach (var sub in ifs.GetSubKeyNames()) using (var k = ifs.OpenSubKey(sub, true)) if (k != null) { k.DeleteValue("TcpAckFrequency", false); k.DeleteValue("TCPNoDelay", false); } } catch { } Ok(T("Настройки TCP возвращены по умолчанию.", "Налаштування TCP повернуто за замовчуванням.", "TCP settings reverted to default.")); });

            Panel pc = Card(25, 240, 880, 185);
            Label po = new Label { Text = T("Нажмите кнопку для замера пинга до серверов CS2 в Европе...", "Натисніть кнопку для заміру пінгу до серверів CS2 у Європі...", "Click the button to ping CS2 servers in Europe..."), Font = new Font("Consolas", 10), ForeColor = textMain, Location = new Point(20, 60), Size = new Size(840, 110) };
            pc.Controls.Add(new Label { Text = T("Проверка пинга (Европа)", "Перевірка пінгу (Європа)", "Ping Check (Europe)"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(20, 18), AutoSize = true });
            pc.Controls.Add(Btn(T("Замерить пинг", "Заміряти пінг", "Check Ping"), 715, 14, 145, true, () => {
                po.Text = T("Замер...", "Замір...", "Pinging..."); Application.DoEvents();
                var hs = new Dictionary<string, string> { { "Cloudflare", "1.1.1.1" }, { T("Польша (Варшава)", "Польща (Варшава)", "Poland (Warsaw)"), "212.77.98.9" }, { T("Германия (Франкфурт)", "Німеччина (Франкфурт)", "Germany (Frankfurt)"), "213.133.98.98" }, { T("Швеция (Стокгольм)", "Швеція (Стокгольм)", "Sweden (Stockholm)"), "213.80.98.2" } };
List<string> r = new List<string>();
                using (Ping p = new Ping()) foreach (var h in hs) { try { var x = p.Send(h.Value, 800); r.Add(h.Key.PadRight(24) + ": " + (x.Status == IPStatus.Success ? x.RoundtripTime + " ms" : T("Таймаут", "Таймаут", "Timeout"))); } catch { r.Add(h.Key.PadRight(24) + ": Error"); } }
                po.Text = string.Join("\r\n", r); Ok(T("Замер пинга завершен.", "Замір пінгу завершено.", "Ping check completed."));
            }));
            pc.Controls.Add(po); content.Controls.Add(pc);
        }

        void InputLag()
        {
            content.Controls.Add(new Label { Text = T("Снижение задержки ввода (Input Lag)", "Зниження затримки введення (Input Lag)", "Reduce Input Lag"), Font = new Font("Segoe UI", 15, FontStyle.Bold), Location = new Point(25, 20), AutoSize = true });
            Row(65, T("Оптимизация буферов клавиатуры и мыши + Win32Priority", "Оптимізація буферів клавіатури та миші + Win32Priority", "Keyboard/Mouse Buffer Optimization + Win32Priority"), T("Очередь HID 32, отключение залипания клавиш и приоритет окон 26 (hex).", "Черга HID 32, вимкнення залипання клавіш та пріоритет вікон 26 (hex).", "HID queue 32, disable StickyKeys and set Win32PrioritySeparation 26 (hex)."),
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, RegistryValueKind.DWord); Ok(T("Твики Input Lag применены! Перезагрузите ПК.", "Твіки Input Lag застосовано! Перезавантажте ПК.", "Input Lag tweaks applied! Reboot PC.")); },
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "510", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "126", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1, RegistryValueKind.DWord); Ok(T("Настройки ввода возвращены!", "Налаштування введення повернуто!", "Input settings reverted!")); });
        }

        void CleanGpu() { string l = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); Cmd("del /f /q \"" + l + "\\AMD\\DxCache\\*.*\" \"" + l + "\\AMD\\GLCache\\*.*\" \"" + l + "\\NVIDIA\\DXCache\\*.*\" \"" + l + "\\NVIDIA\\GLCache\\*.*\" \"" + l + "\\D3DSCache\\*.*\""); }
        void Cmd(string c) { try { var pr = Process.Start(new ProcessStartInfo("cmd.exe", "/c " + c) { CreateNoWindow = true, UseShellExecute = false }); if (pr != null) pr.WaitForExit(3000); } catch { } }
        void Reg(RegistryKey r, string p, string n, object v, RegistryValueKind k) { try { using (var key = r.CreateSubKey(p)) if (key != null) key.SetValue(n, v, k); } catch { } }
    }
}
