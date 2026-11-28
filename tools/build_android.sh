#!/bin/bash
# Builds the signed APK. The keystore and its password live outside the repository.
cd "$(dirname "$0")/.."
set -a; . ~/work/_secrets/ib-of-two-android.env; set +a
tools/unity.sh buildandroid Build.Android -buildTarget Android "$@"
