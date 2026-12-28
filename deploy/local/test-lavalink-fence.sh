#!/bin/sh
set -eu
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
java -m jdk.compiler/com.sun.tools.javac.Main -d "$work" deploy/lavalink-fence/*.java
printf 'Premain-Class: ProcessGuard\n' > "$work/manifest"
export MM_TEST_GUARD_JAR="$work/test-guard.jar"
java -m jdk.jartool/sun.tools.jar.Main cfm "$MM_TEST_GUARD_JAR" "$work/manifest" -C "$work" ProcessGuard.class -C "$work" TestNode.class
dotnet test tests/Playback --filter 'FullyQualifiedName~IntegrationTests.Recovery'
