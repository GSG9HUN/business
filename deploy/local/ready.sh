#!/usr/bin/env bash
# The .NET runtime images include bash but no HTTP command line client.
set -eu
exec 3<>/dev/tcp/127.0.0.1/8080
printf 'GET /health/ready HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n' >&3
read -r protocol status rest <&3
test "$status" = 200
