import java.io.IOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.PosixFilePermissions;
import java.util.UUID;

/** One lifetime lock per dedicated node. No HTTP, Docker API or Discord credentials. */
public final class ProcessGuard {
    // Never close or reopen this inode in this JVM. POSIX locks belong to the process.
    private static FileLock lifetime;

    public static void premain(String directory) throws IOException {
        var root = Path.of(directory);
        var channel = FileChannel.open(root.resolve("lifetime"), StandardOpenOption.CREATE, StandardOpenOption.WRITE);
       
        lifetime = channel.tryLock(0, 1, false);
       
        if (lifetime == null) {
            throw new IOException("Lavalink slot already occupied");
        }

        String incarnation = UUID.randomUUID().toString();
        var bytes = ByteBuffer.wrap(incarnation.getBytes(StandardCharsets.US_ASCII));
       
        channel.truncate(0);
       
        while (bytes.hasRemaining()) {
            channel.write(bytes);
        }
       
        channel.force(true);
        Files.setPosixFilePermissions(root.resolve("lifetime"), PosixFilePermissions.fromString("rw-r--r--"));

        Thread guard = new Thread(() -> watch(root.resolve("revoke"), incarnation), "node-fence");
        
        guard.setDaemon(true);
        guard.start();
    }

    private static void watch(Path request, String incarnation) {
        while (true) {
            try {
                Thread.sleep(250);
                if (Files.exists(request) && incarnation.equals(Files.readString(request))) {
                    // Acknowledgement comes exclusively from the kernel releasing our lock.
                    Runtime.getRuntime().halt(75);
                }
            } catch (IOException ignored) {
                // Inaccessible storage cannot revoke ownership. Playback will keep waiting.
            } catch (InterruptedException stopped) {
                Thread.currentThread().interrupt();
                return;
            }
        }
    }
}
