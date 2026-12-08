#!/usr/bin/env python3
"""
Runs the API's real queries (the SQL EF Core generates, copied from its command log) against the
seeded database and reports logical reads, CPU and elapsed time (warm cache, best of N) and the
plan operators. Uses sqlcmd inside the SQL Server container, so nothing has to be installed.

    python3 backend/tools/perf/measure.py
    python3 backend/tools/perf/measure.py --plans
"""
import argparse
import re
import subprocess

CONTAINER = "pniyot-sqlserver-1"
SQLCMD = ["/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "localhost", "-U", "sa", "-P", "Dev_Passw0rd!",
          "-d", "Pniyot", "-h", "-1", "-W"]

COLUMNS = "[r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], " \
          "[r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]"

QUERIES = [
    ("list: newest first, page 1",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "0, 20"),
    ("list: newest first, page 2,000",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "39980, 20"),
    ("list: sort by priority, high first",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[Priority] DESC, [r].[Id] DESC "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "0, 50"),
    ("list: sort by status",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[Status], [r].[Id] "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "0, 20"),
    ("list: sort by last update",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[UpdatedAt] DESC, [r].[Id] DESC "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "0, 20"),
    ("list: sort by title",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] ORDER BY [r].[Title], [r].[Id] "
     "OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY", "@p int, @p1 int", "0, 20"),
    ("list: count (no filter)", "SELECT COUNT(*) FROM [Requests] AS [r]", "", ""),
    ("list: status New or InProgress + priority High",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] WHERE [r].[Status] IN (@s1, @s2) AND [r].[Priority] = @pr "
     "ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY",
     "@s1 tinyint, @s2 tinyint, @pr tinyint, @p int, @p1 int", "1, 2, 3, 0, 20"),
    ("list: count by status + priority",
     "SELECT COUNT(*) FROM [Requests] AS [r] WHERE [r].[Status] IN (@s1, @s2) AND [r].[Priority] = @pr",
     "@s1 tinyint, @s2 tinyint, @pr tinyint", "1, 2, 3"),
    ("list: one assignee, by last update",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] WHERE [r].[AssignedTo] = @a "
     "ORDER BY [r].[UpdatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY",
     "@a nvarchar(100), @p int, @p1 int", "N'Lucius Crona', 0, 20"),
    ("list: organization name starts with",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] WHERE [r].[OrganizationName] LIKE @o ESCAPE N'\\' "
     "ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY",
     "@o nvarchar(200), @p int, @p1 int", "N'Hal%', 0, 20"),
    ("search: LIKE '%perm%' (count)",
     "SELECT COUNT(*) FROM [Requests] AS [r] WHERE [r].[Title] LIKE @q ESCAPE N'\\' OR [r].[OrganizationName] LIKE @q ESCAPE N'\\'",
     "@q nvarchar(4000)", "N'%perm%'"),
    ("search: LIKE '%perm%' (page)",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] WHERE [r].[Title] LIKE @q ESCAPE N'\\' OR [r].[OrganizationName] LIKE @q ESCAPE N'\\' "
     "ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY",
     "@q nvarchar(4000), @p int, @p1 int", "N'%perm%', 0, 20"),
    ("search: Full-Text \"perm*\" (count)",
     "SELECT COUNT(*) FROM [Requests] AS [r] WHERE CONTAINS([r].[Title], @c) OR CONTAINS([r].[OrganizationName], @c)",
     "@c nvarchar(4000)", "N'\"perm*\"'"),
    ("search: Full-Text \"perm*\" (page)",
     f"SELECT {COLUMNS} FROM [Requests] AS [r] WHERE CONTAINS([r].[Title], @c) OR CONTAINS([r].[OrganizationName], @c) "
     "ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY",
     "@c nvarchar(4000), @p int, @p1 int", "N'\"perm*\"', 0, 20"),
    ("summary: by status",
     "SELECT [r].[Status], COUNT(*) AS [Count] FROM [Requests] AS [r] GROUP BY [r].[Status]", "", ""),
    ("summary: by priority",
     "SELECT [r].[Priority], COUNT(*) AS [Count] FROM [Requests] AS [r] GROUP BY [r].[Priority]", "", ""),
    ("summary: top 5 assignees (open work)",
     "SELECT TOP(@p) [r].[AssignedTo], COUNT(*) AS [OpenCount] FROM [Requests] AS [r] "
     "WHERE [r].[Status] <> CAST(4 AS tinyint) AND [r].[AssignedTo] IS NOT NULL "
     "GROUP BY [r].[AssignedTo] ORDER BY COUNT(*) DESC, [r].[AssignedTo]", "@p int", "5"),
]

def batch(sql: str, decl: str, values: str) -> str:
    escaped = sql.replace("'", "''")
    if not decl:
        return f"EXEC sp_executesql N'{escaped}';"
    return f"EXEC sp_executesql N'{escaped}', N'{decl}', {values};"

def run(script: str) -> str:
    result = subprocess.run(["docker", "exec", CONTAINER, *SQLCMD, "-Q", script],
                            capture_output=True, text=True, check=True)
    return result.stdout

def measure(stmt: str, runs: int) -> tuple[int, int, int]:
    """Warm up once, then keep the fastest of `runs` runs (each in its own session)."""
    run(stmt)
    best = None
    for _ in range(runs):
        out = run("SET NOCOUNT ON; SET STATISTICS IO ON; SET STATISTICS TIME ON; " + stmt)
        reads = sum(int(x) for x in re.findall(r"Table 'Requests'\. Scan count \d+, logical reads (\d+)", out))
        cpu, elapsed = map(int, re.findall(r"CPU time = (\d+) ms,\s+elapsed time = (\d+) ms", out)[-1])
        if best is None or elapsed < best[2]:
            best = (reads, cpu, elapsed)
    return best

def plan(stmt: str) -> list[str]:
    """Operators of the actual execution plan, in plan order, e.g. 'Sort', 'Index Seek [IX_...]'."""
    out = subprocess.run(["docker", "exec", CONTAINER, *SQLCMD[:-3], "-y", "0", "-Q",
                          "SET NOCOUNT ON; SET STATISTICS XML ON; " + stmt],
                         capture_output=True, text=True, check=True).stdout
    ops = []
    for match in re.finditer(r'<RelOp [^>]*PhysicalOp="([^"]+)"(.*?)(?=<RelOp |\Z)', out, re.S):
        op, body = match.group(1), match.group(2)
        index = re.search(r'<Object [^>]*Index="\[([^\]]+)\]"', body)
        direction = ' backward' if 'ScanDirection="BACKWARD"' in body[:600] else ''
        parallel = ' (parallel)' if 'Parallel="true"' in match.group(0)[:400] else ''
        ops.append(op + (f" [{index.group(1)}]" if index and op not in ("Sort", "Top") else "") + direction + parallel)
    return ops

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--runs", type=int, default=5, help="runs per query")
    parser.add_argument("--plans", action="store_true", help="also print the execution plans")
    parser.add_argument("--only", help="only run queries whose name contains this text")
    args = parser.parse_args()

    rows = run("SET NOCOUNT ON; SELECT COUNT(*) FROM Requests").split()[0]
    print(f"Rows in Requests: {rows}\n")
    print("| Query | Logical reads | CPU (ms) | Elapsed (ms) | Plan (main operators) |")
    print("|---|---:|---:|---:|---|")
    for name, sql, decl, values in QUERIES:
        if args.only and args.only.lower() not in name.lower():
            continue
        stmt = batch(sql, decl, values)
        reads, cpu, elapsed = measure(stmt, args.runs)
        ops = plan(stmt)
        key = [o for o in ops if not o.startswith(("Compute Scalar", "Parallelism", "Nested Loops"))]
        print(f"| {name} | {reads:,} | {cpu} | {elapsed} | {' → '.join(dict.fromkeys(key))[:200]} |")
        if args.plans:
            print("\n```\n" + "\n".join(ops) + "\n```\n")

if __name__ == "__main__":
    main()
