rem tool\upgrade_tool.exe SFI update.img
rem md extract_image
rem tool\upgrade_tool.exe EXF update.img extract_image
rem md unpack_boot
rem python\python.exe tool\unpack_bootimg.py --boot_img extract_image\boot.img --out unpack_boot
rem tool\dtc.exe -I dtb -O dts unpack_boot\dtb -o unpack_boot\dts
rem python\python.exe tool\hex2dec.py unpack_boot\dts unpack_boot\dts
rem mod unpack_boot\boot.img-dts
rem tool\dtc.exe -I dts -O dtb unpack_boot\dts -o unpack_boot\dtb
tool\dtc.exe -I dts -O dtb dts -o dtb
python\python.exe tool\mkbootimg.py --kernel source\kernel --ramdisk source\ramdisk --dtb dtb --cmdline "console=ttyFIQ0 firmware_class.path=/vendor/etc/firmware init=/init rootwait ro loop.max_part=7 androidboot.console=ttyFIQ0 androidboot.wificountrycode=CN androidboot.hardware=rk30board androidboot.boot_devices=fe310000.sdhci,fe330000.nandc androidboot.selinux=permissive buildvariant=userdebug" --os_version 12 --os_patch_level 2022-07-05 --second source\second --header_version 2 --output boot.img
timeout /t 40
scrcpy\adb.exe reboot loader
timeout /t 20
tool\upgrade_tool.exe LD
tool\upgrade_tool.exe DI -b boot.img
