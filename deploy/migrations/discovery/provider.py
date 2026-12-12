"""Disposable REST fixture. No player endpoint, external requests or voice credentials."""
import json
import os
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlsplit


class Provider(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_GET(self):
        if self.headers.get("Authorization") != os.environ["DISCOVERY_REST_KEY"]:
            self.send_error(401)
            return
        path = urlsplit(self.path)
        query = parse_qs(path.query)
        if path.path == "/v4/info":
            value = {"sourceManagers": ["youtube", "spotify"], "plugins": []}
        elif path.path == "/v4/lyrics" and query.get("track") in (["slow"], ["track"]):
            if query["track"] == ["slow"]:
                time.sleep(3)
            value = {"text": "line"}
        elif path.path == "/v4/loadtracks" and query.get("identifier") == ["ytsearch:test"]:
            value = {"loadType": "search", "data": [{"info": {
                "identifier": "test", "title": "Sample", "uri": "https://youtu.be/test"
            }}]}
        elif path.path == "/v4/loadtracks" and query.get("identifier") == ["sprec:mix:track:seed"]:
            value = {"loadType": "playlist", "data": {"tracks": [{"encoded": "candidate"}]}}
        else:
            self.send_error(404)
            return
        body = json.dumps(value).encode()
        try:
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
        except (BrokenPipeError, ConnectionResetError):
            pass  # The timeout scenario closes its socket before the delayed response.


if __name__ == "__main__":
    ThreadingHTTPServer((os.getenv("FIXTURE_HOST", "0.0.0.0"), 2333), Provider).serve_forever()
