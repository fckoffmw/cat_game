"""Run two development clients against a dedicated server and save their evidence."""

import argparse
import asyncio
from pathlib import Path
import sys

from check_practice import wait_for


async def check(args):
    args.output.mkdir(parents=True, exist_ok=True)
    processes = []
    logs = []
    try:
        for role in ("A", "B"):
            log = (args.output / f"ip-client-{role}.log").resolve()
            log.write_text("")
            display = ["-batchmode", "-nographics"]
            if args.screenshots:
                display = ["-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "800",
                           "-roofCapture", str((args.output / f"ip-client-{role}.png").resolve())]
                if sys.platform == "linux":
                    display.append("-force-glcore")
            process = await asyncio.create_subprocess_exec(
                str(args.player.resolve()), *display, "-noaudio", "-client", "-roofPR7Probe", role,
                "-roofProbeAddress", args.host, "-roofPort", str(args.port), "-logFile", str(log),
                stdout=asyncio.subprocess.DEVNULL, stderr=asyncio.subprocess.DEVNULL,
            )
            processes.append(process)
            logs.append(log)
            await wait_for(log, f"PR7 PROBE_JOINED role={role}", timeout=35)

        for role, log in zip(("A", "B"), logs):
            await wait_for(log, f"PR7 PROBE_MOVEMENT role={role}", timeout=40)
            await wait_for(log, f"PR7 PROBE_BOTH_SCORED role={role} own=1 peer=1")
        await wait_for(logs[0], "PR7 PROBE_LEFT role=A")
        await wait_for(logs[1], "PR7 PROBE_SURVIVOR role=B score=2 round=Playing")
        for process in processes:
            if await asyncio.wait_for(process.wait(), timeout=12):
                raise RuntimeError("A client exited with an error")
        if args.screenshots:
            for role in ("A", "B"):
                if not (args.output / f"ip-client-{role}.png").is_file():
                    raise RuntimeError(f"Screenshot missing for client {role}")
        print("PR7 IP PASS: both see movement and score; B scores again after A leaves")
    finally:
        for process in processes:
            if process.returncode is None:
                process.kill()
        await asyncio.gather(*(process.wait() for process in processes))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", default=7777, type=int)
    parser.add_argument("--screenshots", action="store_true")
    asyncio.run(check(parser.parse_args()))
