import argparse
import json
import subprocess
import sys
import threading
import time

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")
if hasattr(sys.stderr, "reconfigure"):
    sys.stderr.reconfigure(encoding="utf-8")


def stderr_reader(stream, sink):
    for line in iter(stream.readline, b""):
        sink.append(line.decode("utf-8", "replace").rstrip())


def read_json_line(process, response_id, timeout_seconds, transcript):
    deadline = time.monotonic() + timeout_seconds
    while time.monotonic() < deadline:
        if process.poll() is not None:
            raise RuntimeError(f"MCP server exited early with code {process.returncode}")

        line = process.stdout.readline()
        if not line:
            time.sleep(0.05)
            continue

        text = line.decode("utf-8", "replace").rstrip("\r\n")
        transcript.append(f"OUT {text}")
        try:
            message = json.loads(text)
        except json.JSONDecodeError:
            continue

        if message.get("id") == response_id:
            return message

    raise TimeoutError(f"Timed out waiting for MCP response id {response_id}.")


def send_json_line(process, message, transcript):
    text = json.dumps(message, separators=(",", ":"), ensure_ascii=False)
    transcript.append(f"SEND {text}")
    process.stdin.write(text.encode("utf-8") + b"\n")
    process.stdin.flush()


def structured_result(message):
    if "error" in message and message["error"]:
        raise RuntimeError(f"MCP error: {message['error'].get('message', message['error'])}")

    result = message.get("result") or {}
    if "structuredContent" in result:
        return result["structuredContent"]

    content = result.get("content") or []
    text_parts = [item.get("text", "") for item in content if isinstance(item, dict)]
    text = "\n".join(part for part in text_parts if part)
    if text:
        return json.loads(text)

    return result


def payload_from_structured(value):
    if isinstance(value, dict) and "result" in value:
        return value["result"]
    return value


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--tool")
    parser.add_argument("--arguments-json", default="{}")
    parser.add_argument("--arguments-file")
    parser.add_argument("--timeout", type=int, default=60)
    parser.add_argument("--default-instance", default="Match3LogueLike")
    parser.add_argument("--list-tools", action="store_true")
    parser.add_argument("--raw", action="store_true")
    args = parser.parse_args()

    if not args.tool and not args.list_tools:
        parser.error("Pass --tool or --list-tools.")

    command = [
        "uv",
        "tool",
        "run",
        "--from",
        "mcpforunityserver",
        "mcp-for-unity",
        "--transport",
        "stdio",
        "--default-instance",
        args.default_instance,
    ]
    process = subprocess.Popen(
        command,
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
    )

    transcript = []
    stderr_lines = []
    thread = threading.Thread(target=stderr_reader, args=(process.stderr, stderr_lines), daemon=True)
    thread.start()

    try:
        send_json_line(
            process,
            {
                "jsonrpc": "2.0",
                "id": 1,
                "method": "initialize",
                "params": {
                    "protocolVersion": "2024-11-05",
                    "capabilities": {},
                    "clientInfo": {"name": "match3-unity-mcp-stdio", "version": "1"},
                },
            },
            transcript,
        )
        init = read_json_line(process, 1, args.timeout, transcript)

        send_json_line(process, {"jsonrpc": "2.0", "method": "notifications/initialized"}, transcript)

        if args.list_tools:
            send_json_line(
                process,
                {"jsonrpc": "2.0", "id": 2, "method": "tools/list", "params": {}},
                transcript,
            )
            response = read_json_line(process, 2, args.timeout, transcript)
        else:
            if args.arguments_file:
                with open(args.arguments_file, "r", encoding="utf-8-sig") as handle:
                    arguments = json.load(handle)
            else:
                arguments = json.loads(args.arguments_json)
            send_json_line(
                process,
                {
                    "jsonrpc": "2.0",
                    "id": 2,
                    "method": "tools/call",
                    "params": {"name": args.tool, "arguments": arguments},
                },
                transcript,
            )
            response = read_json_line(process, 2, args.timeout, transcript)

        output = response if args.raw else {
            "initialize": init.get("result", {}),
            "response": response,
            "payload": payload_from_structured(structured_result(response)),
            "stderr_tail": stderr_lines[-30:],
        }
        print(json.dumps(output, ensure_ascii=False, indent=2))
        return 0
    except Exception as exc:
        print(
            json.dumps(
                {
                    "error": str(exc),
                    "transcript": transcript[-20:],
                    "stderr_tail": stderr_lines[-50:],
                },
                ensure_ascii=False,
                indent=2,
            ),
            file=sys.stderr,
        )
        return 1
    finally:
        if process.poll() is None:
            process.kill()


if __name__ == "__main__":
    raise SystemExit(main())
