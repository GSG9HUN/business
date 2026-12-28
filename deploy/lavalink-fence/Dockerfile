FROM eclipse-temurin:21-jdk AS guard
WORKDIR /build
COPY ProcessGuard.java .
RUN javac --release 17 ProcessGuard.java && \
    printf 'Premain-Class: ProcessGuard\n' > manifest && \
    jar cfm guard.jar manifest ProcessGuard.class && \
    mkdir -p /seed/state && chmod 1777 /seed/state

FROM ghcr.io/lavalink-devs/lavalink:4.2.1
COPY --from=guard /build/guard.jar /opt/mm-guard.jar
COPY --from=guard /seed/ /mm-fence/
ENV JDK_JAVA_OPTIONS="-javaagent:/opt/mm-guard.jar=/mm-fence/state"
