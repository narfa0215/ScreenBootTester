using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace ScreenBootTester
{
    internal class Program
    {
        private static string appDir = AppDomain.CurrentDomain.BaseDirectory;
        private static string toolDir = Path.Combine(appDir, "tool");
        private static string sourceDir = Path.Combine(appDir, "source");
        private static string scrcpyDir = Path.Combine(appDir, "scrcpy");
        private static string pythonDir = Path.Combine(appDir, "python");

        public static void Main(string[] args)
        {
            Console.WriteLine("=== 设备树修改与刷入工具 ===\n");

            try
            {
                CompileDtsToDtb();
                CreateBootImage();
                RebootToLoader();
                ListDevices();
                FlashBootImage();

                Console.WriteLine("\n=== 所有操作完成! ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n错误: {ex.Message}");
                Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
            }

            for (int i = 10; i > 0; i--)
            {
                Console.Write($"\r{i} 秒后退出... (按回车键立即退出)");
                if (Console.IsInputRedirected)
                {
                    System.Threading.Thread.Sleep(1000);
                }
                else
                {
                    for (int j = 0; j < 10; j++)
                    {
                        if (Console.KeyAvailable && Console.ReadKey().Key == ConsoleKey.Enter)
                        {
                            i = 0;
                            break;
                        }
                        System.Threading.Thread.Sleep(100);
                    }
                }
                if (i > 1) Console.Write("\r" + new string(' ', 50) + "\r");
            }
        }

        private static void CompileDtsToDtb()
        {
            Console.WriteLine("[1/5] 正在编译DTS到DTB...");
            string dtcPath = Path.Combine(toolDir, "dtc.exe");
            string dtsFile = Path.Combine(appDir, "dts");
            string dtbOutput = Path.Combine(appDir, "dtb");

            if (!File.Exists(dtcPath))
                throw new FileNotFoundException($"找不到 dtc.exe: {dtcPath}");

            if (!File.Exists(dtsFile))
                throw new FileNotFoundException($"找不到 dts 文件: {dtsFile}");

            RunCommand(dtcPath, $"-I dts -O dtb \"{dtsFile}\" -o \"{dtbOutput}\"", appDir);
            Console.WriteLine("DTS编译完成!");
        }

        private static void CreateBootImage()
        {
            Console.WriteLine("[2/5] 正在创建boot.img...");
            string mkbootimgPath = Path.Combine(toolDir, "mkbootimg.py");
            string pythonPath = Path.Combine(pythonDir, "python.exe");
            string kernelPath = Path.Combine(sourceDir, "kernel");
            string ramdiskPath = Path.Combine(sourceDir, "ramdisk");
            string dtbPath = Path.Combine(appDir, "dtb");
            string secondPath = Path.Combine(sourceDir, "second");
            string outputPath = Path.Combine(appDir, "boot.img");

            if (!File.Exists(mkbootimgPath))
                throw new FileNotFoundException($"找不到 mkbootimg.py: {mkbootimgPath}");
            if (!File.Exists(pythonPath))
                throw new FileNotFoundException($"找不到 python.exe: {pythonPath}");
            if (!File.Exists(kernelPath))
                throw new FileNotFoundException($"找不到 kernel 文件: {kernelPath}");
            if (!File.Exists(ramdiskPath))
                throw new FileNotFoundException($"找不到 ramdisk 文件: {ramdiskPath}");
            if (!File.Exists(dtbPath))
                throw new FileNotFoundException($"找不到 dtb 文件: {dtbPath}");

            string cmdline = "console=ttyFIQ0 firmware_class.path=/vendor/etc/firmware init=/init rootwait ro loop.max_part=7 " +
                             "androidboot.console=ttyFIQ0 androidboot.wificountrycode=CN androidboot.hardware=rk30board " +
                             "androidboot.boot_devices=fe310000.sdhci,fe330000.nandc androidboot.selinux=permissive buildvariant=userdebug";

            string arguments = $"--kernel {kernelPath} --ramdisk {ramdiskPath} --dtb {dtbPath} " +
                               $"--cmdline \"{cmdline}\" --os_version 12 --os_patch_level 2022-07-05 " +
                               $"--second {secondPath} --header_version 2 --output {outputPath}";

            RunCommand(pythonPath, $"\"{mkbootimgPath}\" {arguments}", toolDir);
            Console.WriteLine("boot.img创建完成!");
            WaitSeconds(20);
        }

        private static void RebootToLoader()
        {
            Console.WriteLine("[3/5] 正在重启到loader模式...");
            string adbPath = Path.Combine(scrcpyDir, "adb.exe");

            if (!File.Exists(adbPath))
                throw new FileNotFoundException($"找不到 adb.exe: {adbPath}");

            try
            {
                RunCommand(adbPath, "reboot loader", scrcpyDir);
            }
            finally
            {
                RunCommand(adbPath, "kill-server", scrcpyDir);
            }

            WaitSeconds(15);
            Console.WriteLine("已发送重启命令，等待设备进入loader模式...");
        }

        private static void ListDevices()
        {
            Console.WriteLine("[4/5] 正在列出设备...");
            string upgradeToolPath = Path.Combine(toolDir, "upgrade_tool.exe");

            if (!File.Exists(upgradeToolPath))
                throw new FileNotFoundException($"找不到 upgrade_tool.exe: {upgradeToolPath}");

            WaitSeconds(5);
            RunCommand(upgradeToolPath, "LD", toolDir);
            Console.WriteLine("设备已列出!");
        }

        private static void FlashBootImage()
        {
            Console.WriteLine("[5/5] 正在刷入boot.img...");
            string upgradeToolPath = Path.Combine(toolDir, "upgrade_tool.exe");
            string bootImgPath = Path.Combine(appDir, "boot.img");

            if (!File.Exists(upgradeToolPath))
                throw new FileNotFoundException($"找不到 upgrade_tool.exe: {upgradeToolPath}");
            if (!File.Exists(bootImgPath))
                throw new FileNotFoundException($"找不到 boot.img: {bootImgPath}");

            RunCommand(upgradeToolPath, $"DI -b {bootImgPath}", toolDir);
            Console.WriteLine("刷入完成!");

            RunCommand(upgradeToolPath, "RD 0", toolDir);
            Console.WriteLine("设备已重启!");

            WaitSeconds(20);
        }

        private static void RunCommand(string fileName, string arguments, string workingDirectory)
        {
            Console.WriteLine($"执行: {fileName} {arguments}");

            var processInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(processInfo))
            {
                if (process == null)
                    throw new Exception("无法启动进程");

                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();

                process.WaitForExit();

                if (!string.IsNullOrWhiteSpace(output))
                    Console.WriteLine(output);
                if (!string.IsNullOrWhiteSpace(error))
                    Console.WriteLine($"错误: {error}");

                if (process.ExitCode != 0)
                    throw new Exception($"命令执行失败，退出代码: {process.ExitCode}");
            }
        }

        private static void WaitSeconds(int seconds)
        {
            for (int i = seconds; i > 0; i--)
            {
                Console.Write($"\r等待 {i} 秒...");
                System.Threading.Thread.Sleep(1000);
            }
            Console.Write("\r" + new string(' ', 50) + "\r");
        }
    }
}
