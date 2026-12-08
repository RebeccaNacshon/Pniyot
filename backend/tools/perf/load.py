#!/usr/bin/env python3
"""
End-to-end response times through the gateway (nginx -> two API instances -> SQL Server / Redis)
with concurrent users. Python standard library only.

    python3 backend/tools/perf/load.py --base http://localhost:8080 --users 20 --seconds 20
"""
import argparse
import json
import random
import statistics
import threading
import time
import urllib.request

SCENARIOS = {
    "list: newest first": lambda: "/api/v1/requests?pageSize=20&page=" + str(random.randint(1, 50)),
    "list: status + priority": lambda: "/api/v1/requests?status=New&status=InProgress&priority=High&pageSize=20",
    "list: search (Full-Text)": lambda: "/api/v1/requests?pageSize=20&search=" + random.choice(
        ["perm", "license", "renewal", "inquiry", "audit", "tax", "safety"]),
    "list: sort by priority": lambda: "/api/v1/requests?sortBy=Priority&sortDirection=Desc&pageSize=50",
    "summary (cached)": lambda: "/api/v1/requests/summary",
}

def login(base: str, user: str, password: str) -> str:
    body = json.dumps({"userName": user, "password": password}).encode()
    request = urllib.request.Request(base + "/api/v1/auth/login", data=body,
                                     headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(request, timeout=10) as response:
        return json.load(response)["accessToken"]

def worker(base: str, token: str, deadline: float, results: dict, lock: threading.Lock) -> None:
    names = list(SCENARIOS)
    while time.perf_counter() < deadline:
        name = random.choice(names)
        request = urllib.request.Request(base + SCENARIOS[name](), headers={"Authorization": f"Bearer {token}"})
        start = time.perf_counter()
        try:
            with urllib.request.urlopen(request, timeout=10) as response:
                response.read()
                ok = response.status == 200
        # URLError, timeouts and dropped connections are all OSError: count them as failed requests.
        except OSError:
            ok = False
        elapsed = (time.perf_counter() - start) * 1000
        with lock:
            results.setdefault(name, []).append((elapsed, ok))

def percentile(values: list[float], p: float) -> float:
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(round(p / 100 * (len(ordered) - 1))))]

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="http://localhost:8080", help="gateway URL")
    parser.add_argument("--users", type=int, default=20, help="concurrent users")
    parser.add_argument("--seconds", type=int, default=20, help="test duration in seconds")
    parser.add_argument("--user", default="dana", help="demo user to sign in as")
    parser.add_argument("--password", default="Pniyot2026!", help="demo password (see README)")
    args = parser.parse_args()

    token = login(args.base, args.user, args.password)

    results: dict[str, list[tuple[float, bool]]] = {}
    lock = threading.Lock()
    deadline = time.perf_counter() + args.seconds
    threads = [threading.Thread(target=worker, args=(args.base, token, deadline, results, lock)) for _ in range(args.users)]
    for t in threads:
        t.start()
    for t in threads:
        t.join()

    total = sum(len(v) for v in results.values())
    print(f"{args.users} concurrent users, {args.seconds} s, {total} requests ({total / args.seconds:.0f}/s)\n")
    print("| Scenario | Requests | Errors | p50 (ms) | p95 (ms) | p99 (ms) |")
    print("|---|---:|---:|---:|---:|---:|")
    for name in SCENARIOS:
        samples = results.get(name, [])
        times = [t for t, ok in samples if ok]
        errors = sum(1 for _, ok in samples if not ok)
        if times:
            print(f"| {name} | {len(samples)} | {errors} | {statistics.median(times):.0f} | "
                  f"{percentile(times, 95):.0f} | {percentile(times, 99):.0f} |")

if __name__ == "__main__":
    main()
