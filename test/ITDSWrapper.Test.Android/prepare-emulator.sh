#!/bin/bash
set -e
adb root
sleep 2
adb wait-for-device
adb shell "setprop ro.hw_timeout_multiplier 10; setprop sys.boot_completed 0; stop; start"
timeout 180 bash -c 'until [ "$(adb shell getprop sys.boot_completed | tr -d "\r")" = 1 ]; do sleep 1; done'
adb shell settings put secure immersive_mode_confirmations confirmed
adb install -r "$1"
