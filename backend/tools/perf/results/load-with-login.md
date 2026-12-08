# Load test with login (2026-12-08)

`python3 backend/tools/perf/load.py --users 20|50 --seconds 20`, after JWT login was added.
Every worker signs in once and sends `Authorization: Bearer` on each call. Full stack in Docker on a MacBook
(SQL Server under x86 emulation), through nginx and two API instances. Other projects' containers were stopped first.

## 20 concurrent users

20 concurrent users, 20 s, 2256 requests (113/s)

| Scenario | Requests | Errors | p50 (ms) | p95 (ms) | p99 (ms) |
|---|---:|---:|---:|---:|---:|
| list: newest first | 452 | 0 | 147 | 359 | 992 |
| list: status + priority | 423 | 0 | 98 | 230 | 619 |
| list: search (Full-Text) | 474 | 0 | 276 | 704 | 1048 |
| list: sort by priority | 470 | 0 | 144 | 490 | 1141 |
| summary (cached) | 437 | 0 | 29 | 110 | 860 |

## 50 concurrent users

50 concurrent users, 20 s, 2681 requests (134/s)

| Scenario | Requests | Errors | p50 (ms) | p95 (ms) | p99 (ms) |
|---|---:|---:|---:|---:|---:|
| list: newest first | 549 | 0 | 376 | 802 | 1242 |
| list: status + priority | 516 | 0 | 222 | 634 | 1066 |
| list: search (Full-Text) | 509 | 0 | 807 | 1524 | 1892 |
| list: sort by priority | 546 | 0 | 354 | 682 | 1032 |
| summary (cached) | 561 | 0 | 28 | 109 | 252 |
