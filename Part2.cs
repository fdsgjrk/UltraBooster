using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UltraBooster
{
    public partial class MainForm : Form
    {
        void Cs2Tab()
        {
            content.Controls.Add(new Label { Text = T("Оптимизация Counter-Strike 2", "Оптимізація Counter-Strike 2", "Counter-Strike 2 Optimization"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });

            Row(62, T("Приоритет CPU/GPU + Очистка кэша + Бэкап конфигов", "Пріоритет CPU/GPU + Очищення кешу + Бекап конфігів", "CPU/GPU Priority + Cache Clean + Config Backup"), T("Высокий приоритет cs2.exe, High Performance GPU, чистка кэша 730 и бэкап cfg на Рабочий стол.", "Високий пріоритет cs2.exe, High Performance GPU, чистка кешу 730 та бекап cfg на Робочий стіл.", "High CPU priority for cs2.exe, High Performance GPU, shader cache clean & cfg backup."),
                Risk.Safe,
                () =>
                {
                    RunWithBusy(T("Оптимизация CS2...", "Оптимізація CS2...", "Optimizing CS2..."), () =>
                    {
                        object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                        string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                        string exe = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe");
                        Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
                        if (File.Exists(exe)) Reg(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;", RegistryValueKind.String);
                        Cmd("del /f /q \"" + stm + "\\dumps\\*.*\" & del /f /q \"" + stm + "\\appcache\\httpcache\\*.*\" & del /f /q \"" + stm + "\\steamapps\\shadercache\\730\\*.*\"");
                        string ud = Path.Combine(stm, "userdata");
                        if (Directory.Exists(ud)) foreach (var d in Directory.GetDirectories(ud)) { string cfg = Path.Combine(d, @"730\local\cfg"); if (Directory.Exists(cfg)) Cmd("xcopy \"" + cfg + "\\*.*\" \"" + Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\\CS2_Backup\\" + Path.GetFileName(d) + "\\\" /s /y /q"); }
                        Ok(T("CS2 оптимизирована, конфиги сохранены!", "CS2 оптимізовано, конфіги збережено!", "CS2 optimized, configs backed up!"));
                    });
                },
                () =>
                {
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\cs2.exe", false); } catch { }
                    try { var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", true); if (k != null) { foreach (var n in k.GetValueNames()) if (n.EndsWith("cs2.exe", StringComparison.OrdinalIgnoreCase)) k.DeleteValue(n, false); k.Close(); } } catch { }
                    Ok(T("Настройки CS2 сброшены.", "Налаштування CS2 скинуто.", "CS2 settings reverted."));
                });

            SingleRow(150, T("Параметры запуска Steam + autoexec.cfg", "Параметри запуску Steam + autoexec.cfg", "Steam Launch Options + autoexec.cfg"),
                T("Прописывает -high -novid -fullscreen +fps_max 0 и создаёт autoexec.cfg.", "Прописує -high -novid -fullscreen +fps_max 0 та створює autoexec.cfg.", "Sets -high -novid -fullscreen +fps_max 0 and creates autoexec.cfg."),
                T("Применить", "Застосувати", "Apply"), Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("Применение параметров CS2...", "Застосування параметрів CS2...", "Applying CS2 options..."), () =>
                    {
                        ApplyCs2LaunchOptions();
                        CreateCs2Autoexec();
                    });
                });

            SingleRow(236, T("Отключить FSO для CS2", "Вимкнути FSO для CS2", "Disable FSO for CS2"),
                T("Отключает полноэкранные оптимизации Windows для cs2.exe.", "Вимикає повноекранні оптимізації Windows для cs2.exe.", "Disables Windows fullscreen optimizations for cs2.exe."),
                T("Отключить", "Вимкнути", "Disable"), Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("Отключение FSO...", "Вимкнення FSO...", "Disabling FSO..."), () =>
                    {
                        DisableFsoForCs2();
                    });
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
            Ok(T("Лимит FPS в Roblox: " + fps + " FPS!", "Ліміт FPS у Roblox: " + fps + " FPS!", "Roblox FPS limit: " + fps + " FPS!"));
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
            content.Controls.Add(new Label { Text = T("Оптимизация Roblox (FPS и Графика)", "Оптимізація Roblox (FPS та Графіка)", "Roblox Optimization (FPS & Graphics)"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });
            Panel fpsCard = Card(28, 62, 895, 108);
            fpsCard.Controls.Add(new Label { Text = T("Выбор ограничения FPS (Автозакрытие Roblox + XML)", "Вибір обмеження FPS (Автозакриття Roblox + XML)", "Select FPS Limit (Auto-close Roblox + XML)"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            fpsCard.Controls.Add(new Label { Text = T("Нажмите на нужный лимит — программа закроет Roblox и пропишет FPS в GlobalBasicSettings_13.xml:", "Натисніть на потрібний ліміт — програма закриє Roblox та пропише FPS у GlobalBasicSettings_13.xml:", "Click a preset — closes Roblox and patches FramerateCap:"), Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 39), AutoSize = true, BackColor = Color.Transparent });

            int[] presets = new int[] { 60, 144, 240, 360, 480, 999 };
            for (int i = 0; i < presets.Length; i++)
            {
                int val = presets[i];
                fpsCard.Controls.Add(Btn(val + " FPS", 20 + i * 112, 64, 104, val != 60, () => SetRbxFps(val)));
            }
            AddRiskBadge(fpsCard, Risk.Safe);
            content.Controls.Add(fpsCard);

            Row(186, T("Удаление текстур и неба (Potato / Max FPS Mode)", "Видалення текстур та неба (Potato / Max FPS Mode)", "Remove Textures & Sky (Potato Mode)"), T("Убирает текстуры поверхностей и небо (сохраняет бэкап для отката).", "Прибирає текстури поверхонь та небо (зберігає бекап для відкату).", "Removes surface textures and skyboxes (keeps backup)."),
                Risk.Experimental,
                () =>
                {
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
                () =>
                {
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

            Row(274, T("Отключение травы (No Grass)", "Вимкнення трави (No Grass)", "Disable Grass"), T("Убирает отрисовку 3D-травы на картах для прироста FPS.", "Прибирає відмальовку 3D-трави на картах для приросту FPS.", "Disables 3D grass rendering."),
                Risk.Safe,
                () => { SetRbxFlag("FIntFRMMinGrassDistance", "0", T("Трава отключена!", "Траву вимкнено!", "Grass disabled!")); SetRbxFlag("FIntFRMMaxGrassDistance", "0", T("Трава отключена!", "Траву вимкнено!", "Grass disabled!")); },
                () => { SetRbxFlag("FIntFRMMinGrassDistance", "100", T("Трава возвращена.", "Траву повернуто.", "Grass restored.")); SetRbxFlag("FIntFRMMaxGrassDistance", "250", T("Трава возвращена.", "Траву повернуто.", "Grass restored.")); });

            Row(362, T("Отключение теней и пост-обработки (No Shadows / PostFX)", "Вимкнення тіней та пост-обробки (No Shadows / PostFX)", "Disable Shadows & PostFX"), T("Выключает динамические тени, свечение и размытие.", "Вимикає динамічні тіні, світіння та розмиття.", "Turns off dynamic shadows, bloom and blur."),
                Risk.Safe,
                () => { SetRbxFlag("FIntRenderShadowIntensity", "0", T("Тени и PostFX отключены!", "Тіні та PostFX вимкнено!", "Shadows & PostFX disabled!")); SetRbxFlag("FFlagDisablePostFx", "true", T("Тени и PostFX отключены!", "Тіні та PostFX вимкнено!", "Shadows & PostFX disabled!")); },
                () => { SetRbxFlag("FIntRenderShadowIntensity", "75", T("Тени и PostFX возвращены.", "Тіні та PostFX повернуто.", "Shadows & PostFX restored.")); SetRbxFlag("FFlagDisablePostFx", "false", T("Тени и PostFX возвращены.", "Тіні та PostFX повернуто.", "Shadows & PostFX restored.")); });

            SingleRow(450, T("Применить FastFlags (ClientAppSettings.json)", "Застосувати FastFlags (ClientAppSettings.json)", "Apply FastFlags (ClientAppSettings.json)"),
                T("Создаёт/обновляет JSON с актуальными флагами в рамках белого списка.", "Створює/оновлює JSON з актуальними прапорцями в рамках білого списку.", "Creates/updates JSON with allowlisted flags."),
                T("Применить", "Застосувати", "Apply"), Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("Применение FastFlags...", "Застосування FastFlags...", "Applying FastFlags..."), () =>
                    {
                        ApplyRobloxFastFlags();
                    });
                });

            SingleRow(536, T("Отключить FSO для Roblox", "Вимкнути FSO для Roblox", "Disable FSO for Roblox"),
                T("Отключает полноэкранные оптимизации Windows для RobloxPlayerBeta.exe.", "Вимикає повноекранні оптимізації Windows для RobloxPlayerBeta.exe.", "Disables Windows fullscreen optimizations for RobloxPlayerBeta.exe."),
                T("Отключить", "Вимкнути", "Disable"), Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("Отключение FSO...", "Вимкнення FSO...", "Disabling FSO..."), () =>
                    {
                        DisableFsoForRoblox();
                    });
                });
        }

        void ApplyCs2LaunchOptions()
        {
            try
            {
                int hz = 240;
                try { hz = Screen.PrimaryScreen.Bounds.Width >= 1920 ? 240 : 144; } catch { }

                string options = "-high -novid -fullscreen -refresh " + hz + " +fps_max 0 +exec autoexec.cfg";
                Reg(Registry.CurrentUser, @"Software\Valve\Steam\Apps\730", "LaunchOptions", options, RegistryValueKind.String);
                Ok(T("Параметры запуска CS2 прописаны! Перезапустите Steam.", "Параметри запуску CS2 прописані! Перезапустіть Steam.", "CS2 launch options set! Restart Steam."));
            }
            catch { Ok("Ошибка при прописывании параметров запуска."); }
        }

        void CreateCs2Autoexec()
        {
            try
            {
                object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                string cfgDir = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg");
                if (!Directory.Exists(cfgDir)) Directory.CreateDirectory(cfgDir);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("// UltraBooster autoexec.cfg");
                sb.AppendLine("fps_max 0");
                sb.AppendLine("rate 786432");
                sb.AppendLine("cl_interp_ratio 2");
                sb.AppendLine("mat_queue_mode 2");
                sb.AppendLine("r_drawtracers_firstperson 0");
                sb.AppendLine("func_break_max_pieces 0");
                sb.AppendLine("cl_detail_avoid_radius 0");
                sb.AppendLine("cl_detail_max_sway 0");
                sb.AppendLine("cl_crosshair_recoil 0");

                File.WriteAllText(Path.Combine(cfgDir, "autoexec.cfg"), sb.ToString());
                Ok(T("autoexec.cfg создан/обновлён!", "autoexec.cfg створено/оновлено!", "autoexec.cfg created/updated!"));
            }
            catch { Ok("Ошибка при создании autoexec.cfg."); }
        }

        void DisableFsoForCs2()
        {
            try
            {
                Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                Ok(T("FSO для CS2 отключён!", "FSO для CS2 вимкнено!", "FSO for CS2 disabled!"));
            }
            catch { Ok("Ошибка при отключении FSO."); }
        }

        void ApplyRobloxFastFlags()
        {
            try
            {
                string robloxRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
                if (!Directory.Exists(robloxRoot)) { Ok("Roblox не найден."); return; }

                string latest = null;
                DateTime latestDate = DateTime.MinValue;
                foreach (var d in Directory.GetDirectories(robloxRoot))
                {
                    if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe")))
                    {
                        DateTime dt = Directory.GetCreationTime(d);
                        if (dt > latestDate) { latestDate = dt; latest = d; }
                    }
                }
                if (latest == null) { Ok("Roblox не найден."); return; }

                string csDir = Path.Combine(latest, "ClientSettings");
                Directory.CreateDirectory(csDir);
                string jsonPath = Path.Combine(csDir, "ClientAppSettings.json");

                string json = "{\n" +
                    "  \"DFIntTaskSchedulerTargetFps\": 9999,\n" +
                    "  \"FFlagDebugGraphicsPreferD3D11\": \"True\",\n" +
                    "  \"FIntRuntimeMaxNumOfThreads\": 2400,\n" +
                    "  \"DFIntMaxFrameBufferSize\": 4,\n" +
                    "  \"FFlagDebugDisableTelemetryEphemeralCounter\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryEphemeralStat\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryEventIngest\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryPoint\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryV2Counter\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryV2Event\": \"True\",\n" +
                    "  \"FFlagDebugDisableTelemetryV2Stat\": \"True\",\n" +
                    "  \"FFlagHandleAltEnterFullscreenManually\": \"False\",\n" +
                    "  \"FFlagDebugDisplayFPS\": \"True\"\n" +
                    "}";
                File.WriteAllText(jsonPath, json);
                Ok(T("FastFlags для Roblox применены! Перезапустите Roblox.", "FastFlags для Roblox застосовані! Перезапустіть Roblox.", "Roblox FastFlags applied! Restart Roblox."));
            }
            catch { Ok("Ошибка при применении FastFlags."); }
        }

        void DisableFsoForRoblox()
        {
            try
            {
                Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                Ok(T("FSO для Roblox отключён!", "FSO для Roblox вимкнено!", "FSO for Roblox disabled!"));
            }
            catch { Ok("Ошибка при отключении FSO."); }
        }

        void DisableNicPowerSave()
        {
            try
            {
                using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4D36E972-E325-11CE-BFC1-08002bE10318}", false))
                {
                    if (baseKey == null) { Ok("Ключ сетевых адаптеров не найден."); return; }
                    int changed = 0;
                    foreach (string subName in baseKey.GetSubKeyNames())
                    {
                        using (RegistryKey sub = baseKey.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            object val = sub.GetValue("PnPCapabilities");
                            if (val != null)
                            {
                                int cur = Convert.ToInt32(val);
                                if ((cur & 0x18) != 0x18)
                                {
                                    sub.SetValue("PnPCapabilities", cur | 0x18, RegistryValueKind.DWord);
                                    changed++;
                                }
                            }
                        }
                    }
                    Ok(T("Энергосбережение NIC отключено (адаптеров: " + changed + ").",
                         "Енергозбереження NIC вимкнено (адаптерів: " + changed + ").",
                         "NIC power save disabled (adapters: " + changed + ")."));
                }
            }
            catch (Exception ex) { Ok("Ошибка NIC power save: " + ex.Message); }
        }

        void DisableNetBios()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces", true))
                {
                    if (key == null) { Ok("Ключ NetBT не найден."); return; }
                    int changed = 0;
                    foreach (string subName in key.GetSubKeyNames())
                    {
                        using (RegistryKey sub = key.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            sub.SetValue("NetbiosOptions", 2, RegistryValueKind.DWord);
                            changed++;
                        }
                    }
                    Ok(T("NetBIOS over TCP/IP отключён (интерфейсов: " + changed + ").",
                         "NetBIOS over TCP/IP вимкнено (інтерфейсів: " + changed + ").",
                         "NetBIOS over TCP/IP disabled (interfaces: " + changed + ")."));
                }
            }
            catch (Exception ex) { Ok("Ошибка NetBIOS: " + ex.Message); }
        }

        void EnableDoH()
        {
            try
            {
                Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters",
                    "EnableAutoDoh", 2, RegistryValueKind.DWord);
                Ok(T("DoH включён (EnableAutoDoh=2). Перезагрузите ПК или службу Dnscache.",
                     "DoH увімкнено (EnableAutoDoh=2). Перезавантажте ПК або службу Dnscache.",
                     "DoH enabled (EnableAutoDoh=2). Reboot PC or Dnscache service."));
            }
            catch (Exception ex) { Ok("Ошибка DoH: " + ex.Message); }
        }

        void FixTcpAutotuning()
        {
            try
            {
                Cmd("netsh int tcp set global autotuninglevel=normal");
                Ok(T("Receive Window Auto-Tuning = normal.", "Receive Window Auto-Tuning = normal.", "Receive Window Auto-Tuning = normal."));
            }
            catch (Exception ex) { Ok("Ошибка autotuning: " + ex.Message); }
        }

        void OptimizeDnsCache()
        {
            try
            {
                Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters",
                    "MaxCacheTTL", 86400, RegistryValueKind.DWord);
                Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters",
                    "MaxNegativeCacheTtl", 0, RegistryValueKind.DWord);
                Ok(T("DNS-кэш оптимизирован (MaxCacheTTL=86400, Negative=0).",
                     "DNS-кеш оптимізовано (MaxCacheTTL=86400, Negative=0).",
                     "DNS cache optimized (MaxCacheTTL=86400, Negative=0)."));
            }
            catch (Exception ex) { Ok("Ошибка DNS cache: " + ex.Message); }
        }

        void DisableIcmpRedirects()
        {
            try
            {
                Cmd("netsh int ip set global icmpredirects=disabled");
                Ok(T("ICMP Redirects отключены.", "ICMP Redirects вимкнено.", "ICMP Redirects disabled."));
            }
            catch (Exception ex) { Ok("Ошибка ICMP: " + ex.Message); }
        }

        void ShowTcpGlobal()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c netsh int tcp show global & pause")
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
            }
            catch { Ok("Не удалось открыть окно netsh."); }
        }

        void Net()
        {
            content.Controls.Add(new Label { Text = T("Сеть, DNS, Интернет и Пинг (24 сервера)", "Мережа, DNS, Інтернет та Пінг (24 сервери)", "Network, DNS, Internet & Ping (24 servers)"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });

            int y = 62;

            Panel dnsCard = Card(28, y, 895, 104);
            dnsCard.Controls.Add(new Label { Text = T("DNS серверы", "DNS сервери", "DNS Servers"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            dnsCard.Controls.Add(new Label { Text = T("Быстрые DNS для игр: Cloudflare, Google, Quad9, OpenDNS или автоматически (DHCP).", "Швидкі DNS для ігор: Cloudflare, Google, Quad9, OpenDNS або автоматично (DHCP).", "Fast gaming DNS: Cloudflare, Google, Quad9, OpenDNS or automatic (DHCP)."), Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 40), Size = new Size(620, 20), BackColor = Color.Transparent });
            dnsCard.Controls.Add(Btn("Cloudflare", 20, 58, 96, true, () => RunWithBusy("DNS Cloudflare...", () => SetDns("1.1.1.1", "1.0.0.1"))));
            dnsCard.Controls.Add(Btn("Google", 124, 58, 84, false, () => RunWithBusy("DNS Google...", () => SetDns("8.8.8.8", "8.8.4.4"))));
            dnsCard.Controls.Add(Btn("Quad9", 216, 58, 84, false, () => RunWithBusy("DNS Quad9...", () => SetDns("9.9.9.9", "149.112.112.112"))));
            dnsCard.Controls.Add(Btn("OpenDNS", 308, 58, 96, false, () => RunWithBusy("DNS OpenDNS...", () => SetDns("208.67.222.222", "208.67.220.220"))));
            dnsCard.Controls.Add(Btn(T("Авто", "Авто", "Auto"), 412, 58, 80, false, () => RunWithBusy("DNS Auto...", () => SetDnsAuto())));
            AddRiskBadge(dnsCard, Risk.Safe);
            content.Controls.Add(dnsCard);
            y += 104;

            Panel resetCard = Card(28, y, 895, 86);
            resetCard.Controls.Add(new Label { Text = T("Сброс сети и прокси", "Скидання мережі та проксі", "Reset Network & Proxy"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            resetCard.Controls.Add(new Label { Text = T("Winsock + TCP/IP + WinHTTP proxy + Internet Settings + сброс DNS кэша.", "Winsock + TCP/IP + WinHTTP проксі + Internet Settings + скидання DNS кешу.", "Winsock + TCP/IP + WinHTTP proxy + Internet Settings + DNS cache reset."), Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 40), Size = new Size(600, 32), BackColor = Color.Transparent });
            resetCard.Controls.Add(Btn(T("СБРОСИТЬ", "СКИНУТИ", "RESET"), 720, 25, 160, true, () =>
            {
                RunWithBusy(T("Сброс сети...", "Скидання мережі...", "Resetting network..."), () =>
                {
                    Cmd("ipconfig /release & ipconfig /renew & ipconfig /flushdns & netsh winsock reset & netsh int ip reset & netsh winhttp reset proxy");
                    Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Internet Settings", "ProxyEnable", 0, RegistryValueKind.DWord);
                    Ok(T("Сеть и прокси сброшены! Перезагрузите ПК.", "Мережу та проксі скинуто! Перезавантажте ПК.", "Network & proxy reset! Reboot PC."));
                });
            }));
            AddRiskBadge(resetCard, Risk.Safe);
            content.Controls.Add(resetCard);
            y += 86;

            Panel tcpCard = Card(28, y, 895, 292);
            tcpCard.Controls.Add(new Label { Text = T("TCP/IP твики (ручная настройка)", "TCP/IP твіки (ручне налаштування)", "TCP/IP Tweaks (manual)"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            tcpCard.Controls.Add(new Label { Text = T("Каждый твик можно применить отдельно. Некоторые параметры требуют перезагрузки.", "Кожен твік можна застосувати окремо. Деякі параметри потребують перезавантаження.", "Each tweak can be applied separately. Some require reboot."), Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 40), Size = new Size(850, 20), BackColor = Color.Transparent });

            int cw = 200;
            int c0 = 20, c1 = 232, c2 = 444, c3 = 656;
            int r0 = 68, r1 = 110, r2 = 152, r3 = 194, r4 = 236;

            Button t1 = Btn("Autotuning Normal", c0, r0, cw, false, () => { Cmd("netsh int tcp set global autotuninglevel=normal"); Ok("Autotuning = Normal"); });
            Button t2 = Btn("RSS Enabled", c1, r0, cw, false, () => { Cmd("netsh int tcp set global rss=enabled"); Ok("RSS enabled"); });
            Button t3 = Btn("ECN Disabled", c2, r0, cw, false, () => { Cmd("netsh int tcp set global ecncapability=disabled"); Ok("ECN disabled"); });
            Button t4 = Btn("Timestamps Disabled", c3, r0, cw, false, () => { Cmd("netsh int tcp set global timestamps=disabled"); Ok("Timestamps disabled"); });

            Button t5 = Btn("Fast Open Enabled", c0, r1, cw, false, () => { Cmd("netsh int tcp set global fastopen=enabled & netsh int tcp set global fastopenfallback=enabled"); Ok("Fast Open enabled"); });
            Button t6 = Btn("Heuristics Disabled", c1, r1, cw, false, () => { Cmd("netsh int tcp set heuristics disabled"); Ok("Heuristics disabled"); });
            Button t7 = Btn("Chimney Disabled", c2, r1, cw, false, () => { Cmd("netsh int tcp set global chimney=disabled"); Ok("Chimney disabled"); });
            Button t8 = Btn("DCA Disabled", c3, r1, cw, false, () => { Cmd("netsh int tcp set global dca=disabled"); Ok("DCA disabled"); });

            Button t9 = Btn("NetDMA Disabled", c0, r2, cw, false, () => { Cmd("netsh int tcp set global netdma=disabled"); Ok("NetDMA disabled"); });
            Button t10 = Btn("RSC Disabled", c1, r2, cw, false, () => { Cmd("netsh int tcp set global rsc=disabled"); Ok("RSC disabled"); });
            Button t11 = Btn("NonsackRTT Disabled", c2, r2, cw, false, () => { Cmd("netsh int tcp set global nonsackrttresiliency=disabled"); Ok("NonsackRTT disabled"); });
            Button t12 = Btn("Congestion CTCP", c3, r2, cw, false, () => { Cmd("netsh int tcp set supplemental template=internet congestionprovider=ctcp"); Ok("Congestion = CTCP"); });

            Button t13 = Btn("Network Throttling Off", c0, r3, cw, false, () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 0xFFFFFFFF, RegistryValueKind.DWord); Ok("Network Throttling disabled"); });
            Button t14 = Btn("SystemResponsiveness 0", c1, r3, cw, false, () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0, RegistryValueKind.DWord); Ok("SystemResponsiveness = 0"); });
            Button t15 = Btn("Nagle Off (all adapters)", c2, r3, cw, false, () => { SetNagleOff(); Ok("Nagle disabled on all interfaces"); });
            Button t16 = Btn("QoS Reserved 0%", c3, r3, cw, false, () => { Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", 0, RegistryValueKind.DWord); Ok("QoS reserve = 0%"); });

            Button t17 = Btn("TcpTimedWaitDelay 30", c0, r4, cw, false, () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "TcpTimedWaitDelay", 30, RegistryValueKind.DWord); Ok("TcpTimedWaitDelay = 30"); });

            tcpCard.Controls.Add(t1); tcpCard.Controls.Add(t2); tcpCard.Controls.Add(t3); tcpCard.Controls.Add(t4);
            tcpCard.Controls.Add(t5); tcpCard.Controls.Add(t6); tcpCard.Controls.Add(t7); tcpCard.Controls.Add(t8);
            tcpCard.Controls.Add(t9); tcpCard.Controls.Add(t10); tcpCard.Controls.Add(t11); tcpCard.Controls.Add(t12);
            tcpCard.Controls.Add(t13); tcpCard.Controls.Add(t14); tcpCard.Controls.Add(t15); tcpCard.Controls.Add(t16);
            tcpCard.Controls.Add(t17);
            AddRiskBadge(tcpCard, Risk.Experimental);
            content.Controls.Add(tcpCard);
            y += 292;

            SingleRow(y, T("Отключить энергосбережение сетевого адаптера", "Вимкнути енергозбереження мережевого адаптера", "Disable NIC Power Save"),
                T("Снимает галочку «Разрешить отключение устройства для экономии энергии». Убирает микро-лаги сети.", "Знімає прапорець «Дозволити відключення пристрою для економії енергії». Прибирає мікро-лаги мережі.", "Unchecks 'Allow the computer to turn off this device to save power'. Removes network micro-stutters."),
                T("Отключить", "Вимкнути", "Disable"), Risk.Safe,
                () => RunWithBusy(T("NIC power save...", "NIC power save...", "NIC power save..."), () => DisableNicPowerSave()));
            y += 86;

            SingleRow(y, T("Отключить NetBIOS over TCP/IP", "Вимкнути NetBIOS over TCP/IP", "Disable NetBIOS over TCP/IP"),
                T("Убирает legacy-протокол, создающий фоновый шум в локальной сети.", "Прибирає legacy-протокол, що створює фоновий шум у локальній мережі.", "Removes legacy protocol causing background noise on LAN."),
                T("Отключить", "Вимкнути", "Disable"), Risk.Safe,
                () => RunWithBusy(T("NetBIOS...", "NetBIOS...", "NetBIOS..."), () => DisableNetBios()));
            y += 86;

            Row(y, T("DNS over HTTPS (DoH)", "DNS over HTTPS (DoH)", "DNS over HTTPS (DoH)"),
                T("Шифрует DNS-запросы через HTTPS. На некоторых роутерах может ломать интернет.", "Шифрує DNS-запити через HTTPS. На деяких роутерах може ламати інтернет.", "Encrypts DNS queries via HTTPS. May break internet on some routers."),
                Risk.Experimental,
                () => RunWithBusy(T("DoH...", "DoH...", "DoH..."), () => EnableDoH()),
                () => { RegDel(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Dnscache\Parameters", "EnableAutoDoh"); Ok("DoH отключён."); });
            y += 86;

            SingleRow(y, T("Проверить/исправить TCP Autotuning", "Перевірити/виправити TCP Autotuning", "Fix TCP Autotuning"),
                T("Возвращает Receive Window Auto-Tuning в normal, если он был отключён.", "Повертає Receive Window Auto-Tuning у normal, якщо він був вимкнений.", "Restores Receive Window Auto-Tuning to normal if disabled."),
                T("Исправить", "Виправити", "Fix"), Risk.Safe,
                () => RunWithBusy(T("Autotuning...", "Autotuning...", "Autotuning..."), () => FixTcpAutotuning()));
            y += 86;

            SingleRow(y, T("Оптимизировать DNS-кэш", "Оптимізувати DNS-кеш", "Optimize DNS Cache"),
                T("Увеличивает TTL успешного кэша и обнуляет негативный кэш — быстрее повторные запросы.", "Збільшує TTL успішного кешу та обнуляє негативний кеш — швидші повторні запити.", "Increases positive cache TTL and zeroes negative cache — faster repeat lookups."),
                T("Оптимизировать", "Оптимізувати", "Optimize"), Risk.Safe,
                () => RunWithBusy(T("DNS cache...", "DNS cache...", "DNS cache..."), () => OptimizeDnsCache()));
            y += 86;

            SingleRow(y, T("Отключить ICMP Redirects", "Вимкнути ICMP Redirects", "Disable ICMP Redirects"),
                T("Убирает служебные пакеты перенаправления. На сложных сетях может чуть ухудшить маршрутизацию.", "Прибирає службові пакети перенаправлення. На складних мережах може трохи погіршити маршрутизацію.", "Removes ICMP redirect packets. May slightly affect routing on complex networks."),
                T("Отключить", "Вимкнути", "Disable"), Risk.Experimental,
                () => RunWithBusy(T("ICMP Redirects...", "ICMP Redirects...", "ICMP Redirects..."), () => DisableIcmpRedirects()));
            y += 86;

            SingleRow(y, T("Показать текущие TCP-параметры (netsh)", "Показати поточні TCP-параметри (netsh)", "Show current TCP parameters (netsh)"),
                T("Открывает окно cmd с выводом netsh int tcp show global.", "Відкриває вікно cmd з виводом netsh int tcp show global.", "Opens cmd window with netsh int tcp show global output."),
                T("Показать", "Показати", "Show"), Risk.Safe,
                () => ShowTcpGlobal());
            y += 86;

            Panel pc = Card(28, y, 895, 310);
            Label poL = new Label { Text = T("Нажмите «Замерить пинг» для проверки 24 серверов...", "Натисніть «Заміряти пінг» для перевірки 24 серверів...", "Click «Check Ping» to test 24 servers..."), Font = new Font("Consolas", 9f), ForeColor = textMain, Location = new Point(20, 62), Size = new Size(425, 230), BackColor = Color.Transparent };
            Label poR = new Label { Text = "", Font = new Font("Consolas", 9f), ForeColor = textMain, Location = new Point(455, 62), Size = new Size(425, 230), BackColor = Color.Transparent };
            pc.Controls.Add(new Label { Text = T("Проверка пинга (24 узла: DNS, EU, US, Asia)", "Перевірка пінгу (24 вузли: DNS, EU, US, Asia)", "Ping Check (24 nodes: DNS, EU, US, Asia)"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 18), AutoSize = true, BackColor = Color.Transparent });

            Button netBtn1 = Btn(T("Сетевые адаптеры", "Мережеві адаптери", "Adapters"), 500, 13, 130, false, () => OpenShell("ncpa.cpl"));
            Button netBtn2 = Btn(T("Настройки сети", "Налаштування мережі", "Net Settings"), 636, 13, 120, false, () => OpenShell("ms-settings:network-status"));
            Button pingBtn = Btn(T("Замерить пинг", "Заміряти пінг", "Check Ping"), 760, 13, 115, true, () =>
            {
                poL.Text = T("Замер...", "Замір...", "Pinging...");
                poR.Text = "";
                var hsL = new Dictionary<string, string>();
                hsL.Add("Cloudflare", "1.1.1.1");
                hsL.Add("Google DNS", "8.8.8.8");
                hsL.Add("Quad9", "9.9.9.9");
                hsL.Add("OpenDNS", "208.67.222.222");
                hsL.Add("Netherlands (AMS)", "145.220.21.40");
                hsL.Add("Germany (FRA)", "213.133.98.98");
                hsL.Add("UK (London)", "193.62.22.80");
                hsL.Add("France (Paris)", "194.117.0.2");
                hsL.Add("Poland (Warsaw)", "212.77.98.9");
                hsL.Add("Czechia (Prague)", "195.113.144.233");
                hsL.Add("Austria (Vienna)", "193.171.255.2");
                hsL.Add("Switzerland (Zurich)", "195.176.0.1");

                var hsR = new Dictionary<string, string>();
                hsR.Add("Sweden (Stockholm)", "213.80.98.2");
                hsR.Add("Finland (Helsinki)", "193.166.4.1");
                hsR.Add("Norway (Oslo)", "193.69.0.1");
                hsR.Add("Denmark (Copenhagen)", "130.225.0.1");
                hsR.Add("Spain (Madrid)", "193.145.233.6");
                hsR.Add("Italy (Milan)", "192.12.192.1");
                hsR.Add("Turkey (Istanbul)", "193.140.0.1");
                hsR.Add("Ukraine (Kyiv)", "193.110.0.1");
                hsR.Add("USA (New York)", "4.2.2.1");
                hsR.Add("USA (Los Angeles)", "4.2.2.2");
                hsR.Add("Japan (Tokyo)", "202.12.27.33");
                hsR.Add("Singapore", "165.21.83.88");

                new Thread(() =>
                {
                    List<string> rL = new List<string>();
                    List<string> rR = new List<string>();
                    using (Ping p = new Ping())
                    {
                        foreach (var h in hsL) { try { var x = p.Send(h.Value, 700); rL.Add(h.Key.PadRight(24) + ": " + (x.Status == IPStatus.Success ? x.RoundtripTime + " ms" : "timeout")); } catch { rL.Add(h.Key.PadRight(24) + ": error"); } }
                        foreach (var h in hsR) { try { var x = p.Send(h.Value, 700); rR.Add(h.Key.PadRight(24) + ": " + (x.Status == IPStatus.Success ? x.RoundtripTime + " ms" : "timeout")); } catch { rR.Add(h.Key.PadRight(24) + ": error"); } }
                    }
                    string resL = string.Join("\r\n", rL);
                    string resR = string.Join("\r\n", rR);
                    try { BeginInvoke((Action)(() => { if (!poL.IsDisposed) poL.Text = resL; if (!poR.IsDisposed) poR.Text = resR; Ok(T("Замер пинга завершён (24 сервера).", "Замір пінгу завершено (24 сервери).", "Ping completed (24 servers).")); })); } catch { }
                }) { IsBackground = true }.Start();
            });
            pc.Controls.Add(netBtn1); pc.Controls.Add(netBtn2); pc.Controls.Add(pingBtn);
            pc.Controls.Add(poL); pc.Controls.Add(poR);
            AddRiskBadge(pc, Risk.Safe);
            content.Controls.Add(pc);
        }

        void SetDns(string primary, string secondary)
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up) continue;
                if (n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" static " + primary + " primary & netsh interface ipv4 add dnsservers name=\"" + n.Name + "\" " + secondary + " index=2");
            }
            Cmd("ipconfig /flushdns");
            Ok(T("DNS установлен: " + primary, "DNS встановлено: " + primary, "DNS set: " + primary));
        }

        void SetDnsAuto()
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up) continue;
                if (n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                Cmd("netsh interface ipv4 set dnsservers name=\"" + n.Name + "\" source=dhcp");
            }
            Cmd("ipconfig /flushdns");
            Ok(T("DNS возвращен в автоматический режим.", "DNS повернуто в автоматичний режим.", "DNS restored to automatic."));
        }

        void SetNagleOff()
        {
            try
            {
                using (var ifs = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                {
                    if (ifs != null)
                    {
                        foreach (var sub in ifs.GetSubKeyNames())
                        {
                            using (var k = ifs.OpenSubKey(sub, true))
                            {
                                if (k != null)
                                {
                                    k.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                    k.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                    k.SetValue("TcpDelAckTicks", 0, RegistryValueKind.DWord);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        void OpenShell(string target)
        {
            try { Process.Start(new ProcessStartInfo("cmd.exe", "/c start \"\" \"" + target + "\"") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
        }

        void InputLag()
        {
            content.Controls.Add(new Label { Text = T("Снижение задержки ввода (Input Lag)", "Зниження затримки введення (Input Lag)", "Reduce Input Lag"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });
            Row(62, T("Оптимизация буферов клавиатуры и мыши + Win32Priority", "Оптимізація буферів клавіатури та миші + Win32Priority", "Keyboard/Mouse Buffers + Win32Priority"), T("Очередь HID 32, отключение залипания клавиш и приоритет окон 26 (hex).", "Черга HID 32, вимкнення залипання клавіш та пріоритет вікон 26 (hex).", "HID queue 32, disable StickyKeys, Win32PrioritySeparation 26 (hex)."),
                Risk.Experimental,
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 32, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, RegistryValueKind.DWord); Ok(T("Твики Input Lag применены! Перезагрузите ПК.", "Твіки Input Lag застосовано! Перезавантажте ПК.", "Input Lag tweaks applied! Reboot PC.")); },
                () => { Reg(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "510", RegistryValueKind.String); Reg(Registry.CurrentUser, @"Control Panel\Accessibility\Keyboard Response", "Flags", "126", RegistryValueKind.String); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\kbdclass\Parameters", "KeyboardDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\mouclass\Parameters", "MouseDataQueueSize", 100, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 2, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1, RegistryValueKind.DWord); Ok(T("Настройки ввода возвращены!", "Налаштування введення повернуто!", "Input settings reverted!")); });
        }

        // ==================== COMING SOON ====================
        void DriversSoon()
        {
            content.Controls.Add(new Label { Text = T("Драйверы GPU и панели управления", "Драйвери GPU та панелі керування", "GPU Drivers & Control Panels"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });

            Panel card = Card(28, 62, 895, 440);
            card.Controls.Add(new Label { Text = "🖥️", Font = new Font("Segoe UI Emoji", 56f), ForeColor = accent, Location = new Point(385, 48), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = T("СКОРО ВЫЙДЕТ", "НЕЗАБАРОМ", "COMING SOON"), Font = new Font("Segoe UI", 24f, FontStyle.Bold), ForeColor = accent, Location = new Point(290, 168), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = T("Модуль появится в обновлении v2.3", "Модуль з'явиться в оновленні v2.3", "Module will appear in update v2.3"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textDim, Location = new Point(255, 220), AutoSize = true, BackColor = Color.Transparent });

            string features = T(
                "Что планируется внутри:\n\n" +
                "   •  Информация о видеокартах (модель, версия драйвера, дата) через WMI\n" +
                "   •  Кнопки запуска панелей: NVIDIA Control Panel, AMD Software\n" +
                "   •  Быстрый доступ к dxdiag и Диспетчеру устройств (devmgmt.msc)\n" +
                "   •  Безопасные твики NVIDIA (телеметрия, ShadowPlay, кэш шейдеров)\n" +
                "   •  Проверка актуальности драйверов\n\n" +
                "Кнопки внутри вкладки будут недоступны до релиза v2.3.",
                "Що планується всередині:\n\n" +
                "   •  Інформація про відеокарти (модель, версія драйвера, дата) через WMI\n" +
                "   •  Кнопки запуску панелей: NVIDIA Control Panel, AMD Software\n" +
                "   •  Швидкий доступ до dxdiag та Диспетчеру пристроїв (devmgmt.msc)\n" +
                "   •  Безпечні твіки NVIDIA (телеметрія, ShadowPlay, кеш шейдерів)\n" +
                "   •  Перевірка актуальності драйверів\n\n" +
                "Кнопки всередині вкладки будуть недоступні до релізу v2.3.",
                "Planned features:\n\n" +
                "   •  GPU info (model, driver version, date) via WMI\n" +
                "   •  Launch buttons: NVIDIA Control Panel, AMD Software\n" +
                "   •  Quick access to dxdiag and Device Manager (devmgmt.msc)\n" +
                "   •  Safe NVIDIA tweaks (telemetry, ShadowPlay, shader cache)\n" +
                "   •  Driver freshness check\n\n" +
                "Buttons inside this tab will be unavailable until v2.3."
            );
            card.Controls.Add(new Label { Text = features, Font = new Font("Segoe UI", 9.5f), ForeColor = textMain, Location = new Point(90, 270), Size = new Size(720, 150), BackColor = Color.Transparent });

            AddRiskBadge(card, Risk.Safe);
            content.Controls.Add(card);
        }

        void TempsSoon()
        {
            content.Controls.Add(new Label { Text = T("Температуры и датчики (Градусы)", "Температури та датчики (Градуси)", "Temperatures & Sensors (°C)"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });

            Panel card = Card(28, 62, 895, 440);
            card.Controls.Add(new Label { Text = "🌡️", Font = new Font("Segoe UI Emoji", 56f), ForeColor = accent2, Location = new Point(385, 48), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = T("СКОРО ВЫЙДЕТ", "НЕЗАБАРОМ", "COMING SOON"), Font = new Font("Segoe UI", 24f, FontStyle.Bold), ForeColor = accent2, Location = new Point(290, 168), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = T("Модуль появится в обновлении v2.5", "Модуль з'явиться в оновленні v2.5", "Module will appear in update v2.5"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textDim, Location = new Point(255, 220), AutoSize = true, BackColor = Color.Transparent });

            string features = T(
                "Что планируется внутри:\n\n" +
                "   •  Температура GPU через NVML (NVIDIA) в реальном времени\n" +
                "   •  Температура CPU через MSAcpi_ThermalZoneTemperature (WMI)\n" +
                "   •  Загрузка CPU и использование RAM\n" +
                "   •  Обновление показателей каждые 2 секунды\n" +
                "   •  Цветовой индикатор: зелёный / жёлтый / красный\n\n" +
                "Кнопки внутри вкладки будут недоступны до релиза v2.5.",
                "Що планується всередині:\n\n" +
                "   •  Температура GPU через NVML (NVIDIA) у реальному часі\n" +
                "   •  Температура CPU через MSAcpi_ThermalZoneTemperature (WMI)\n" +
                "   •  Завантаження CPU та використання RAM\n" +
                "   •  Оновлення показників кожні 2 секунди\n" +
                "   •  Колірний індикатор: зелений / жовтий / червоний\n\n" +
                "Кнопки всередині вкладки будуть недоступні до релізу v2.5.",
                "Planned features:\n\n" +
                "   •  GPU temperature via NVML (NVIDIA) in real time\n" +
                "   •  CPU temperature via MSAcpi_ThermalZoneTemperature (WMI)\n" +
                "   •  CPU load and RAM usage\n" +
                "   •  Updates every 2 seconds\n" +
                "   •  Color indicator: green / yellow / red\n\n" +
                "Buttons inside this tab will be unavailable until v2.5."
            );
            card.Controls.Add(new Label { Text = features, Font = new Font("Segoe UI", 9.5f), ForeColor = textMain, Location = new Point(90, 270), Size = new Size(720, 150), BackColor = Color.Transparent });

            AddRiskBadge(card, Risk.Safe);
            content.Controls.Add(card);
        }

        void Cmd(string c) { try { var pr = Process.Start(new ProcessStartInfo("cmd.exe", "/c " + c) { CreateNoWindow = true, UseShellExecute = false }); if (pr != null) pr.WaitForExit(3000); } catch { } }
        void Reg(RegistryKey r, string p, string n, object v, RegistryValueKind k) { try { using (var key = r.CreateSubKey(p)) if (key != null) key.SetValue(n, v, k); } catch { } }
        void RegDel(RegistryKey r, string p, string n) { try { using (var key = r.OpenSubKey(p, true)) if (key != null) key.DeleteValue(n, false); } catch { } }

        void CleanGpu()
        {
            try
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string[] dirs = {
                    Path.Combine(local, @"D3DSCache"),
                    Path.Combine(local, @"NVIDIA\DXCache"),
                    Path.Combine(local, @"NVIDIA\GLCache"),
                    Path.Combine(local, @"AMD\DxCache"),
                    Path.Combine(local, @"AMD\GLCache")
                };
                foreach (var d in dirs)
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (var f in Directory.GetFiles(d)) { try { File.Delete(f); } catch { } }
                    foreach (var sub in Directory.GetDirectories(d)) { try { Directory.Delete(sub, true); } catch { } }
                }
            }
            catch { }
        }
    }
}