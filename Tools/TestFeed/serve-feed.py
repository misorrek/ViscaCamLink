"""Serves the ViscaCamLink test update feed (releases/testfeed) over HTTP.

Test-only helper for Docs/UpdateTesting.md. The app never runs this; it only fetches from it.

    python Tools/TestFeed/serve-feed.py [--port 8080] [--kbps 0] [--dir releases/testfeed]

--kbps  throttle every response to this many KB/s (0 = full speed). Use e.g. 200 to test Cancel mid-download.
Ctrl+C stops the server. Stopping it simulates a lost network (test the error and Retry path).
"""

import argparse
import functools
import http.server
import socket
import sys
import time
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
CHUNK_SIZE = 16 * 1024


def make_handler(directory: Path, kbps: int):
    class FeedHandler(http.server.SimpleHTTPRequestHandler):
        def copyfile(self, source, outputfile):
            if kbps <= 0:
                return super().copyfile(source, outputfile)
            delay = CHUNK_SIZE / (kbps * 1024)
            while True:
                chunk = source.read(CHUNK_SIZE)
                if not chunk:
                    break
                outputfile.write(chunk)
                time.sleep(delay)

        def log_message(self, fmt, *args):
            sys.stderr.write(f"{self.log_date_time_string()} {self.address_string()} {fmt % args}\n")

    return functools.partial(FeedHandler, directory=str(directory))


def lan_ip() -> str:
    # Connecting a UDP socket sends no packets; it only reveals which local address routes outward.
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        try:
            probe.connect(("192.0.2.1", 9))
            return probe.getsockname()[0]
        except OSError:
            return "127.0.0.1"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--port", type=int, default=8080)
    parser.add_argument("--kbps", type=int, default=0)
    parser.add_argument("--dir", type=Path, default=REPO_ROOT / "releases" / "testfeed")
    args = parser.parse_args()

    feed_dir = args.dir.resolve()
    if not feed_dir.is_dir():
        print(f"Feed folder not found: {feed_dir}", file=sys.stderr)
        return 1

    server = http.server.ThreadingHTTPServer(("0.0.0.0", args.port), make_handler(feed_dir, args.kbps))
    print(f"Serving {feed_dir}")
    print(f"Build the test app with: -TestFeedUrl http://{lan_ip()}:{args.port}/")
    print(f"Throttle: {args.kbps or 'off'} KB/s. Ctrl+C to stop.")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("Stopped.")
    finally:
        server.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
