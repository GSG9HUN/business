import java.nio.channels.FileChannel;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;

public final class TestNode {
    public static void main(String[] args) throws Exception {
        if (args.length == 0) {
            waitForExit();
            return;
        }

        // Hold the real kernel lock while ignoring all stop requests.
        try (var file = FileChannel.open(Path.of(args[0], "lifetime"), StandardOpenOption.WRITE);
             var ignored = file.lock(0, 1, false)) {
            waitForExit();
        }
    }

    private static void waitForExit() throws InterruptedException {
        System.out.println("ready");
        Thread.sleep(60000);
    }
}
