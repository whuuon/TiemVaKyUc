@echo off
chcp 65001 >nul
set ADB="C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
cd /d "%~dp0.."
%ADB% connect 127.0.0.1:5555
%ADB% shell setprop log.tag.FA VERBOSE
%ADB% shell setprop log.tag.FA-SVC VERBOSE
%ADB% shell setprop debug.firebase.analytics.app com.huong.dearthreads
%ADB% logcat -c
echo.
echo === Bay gio: tat han game trong BlueStacks, mo lai, choi 1 man, bam Undo, thoat ra menu. ===
echo === Doi khoang 30 giay roi quay lai day bam phim bat ky. ===
pause
%ADB% logcat -d -s Unity FA FA-SVC AndroidRuntime > log_fa.txt
echo Da luu log_fa.txt trong thu muc project.
pause
