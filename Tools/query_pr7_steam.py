"""Check the Valve A2S_INFO response on the dedicated server's query port."""

import argparse
import socket
import time


def query(host, port):
    request = b"\xff\xff\xff\xffTSource Engine Query\0"
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as stream:
        stream.settimeout(2)
        stream.connect((host, port))
        stream.send(request)
        reply = stream.recv(8192)
        if reply.startswith(b"\xff\xff\xff\xffA") and len(reply) == 9:
            stream.send(request + reply[5:])
            reply = stream.recv(8192)
    if not reply.startswith(b"\xff\xff\xff\xffI"):
        raise ValueError("Expected a Steam A2S_INFO reply")
    required = (b"Rooftop\0VentRoof\0", b"rooftop_catgame_pr7", b"build_pr7_v1")
    if any(field not in reply for field in required):
        raise ValueError(f"Unexpected server metadata {reply!r}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("host")
    parser.add_argument("port", type=int)
    args = parser.parse_args()
    deadline = time.monotonic() + 30
    while True:
        try:
            query(args.host, args.port)
            break
        except (OSError, ValueError):
            if time.monotonic() >= deadline:
                raise
            time.sleep(1)
    print("PR7 A2S_INFO PASS: Rooftop · VentRoof / rooftop_catgame_pr7 / build_pr7_v1")
