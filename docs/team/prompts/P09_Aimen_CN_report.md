# P10 - Aimen - Computer Networks report + latency tool

You are working on ONE part of **SafeGo**: the Computer Networks report for the university
submission.

> This prompt has two parts. You can do **Part 1** immediately (while waiting for the backend
> phases). Do **Part 2** only after Huzaifa's Phase 7 is pushed to `main` and `backend/logs/latency.csv`
> exists.

## Context you must read first
- `ARCHITECTURE.md` - section 10 (Computer Networks mapping) and section 6.6 (all endpoints).
- `docs/DESIGN_NOTES.md` is not needed here.

## Rules
- Work ONLY in these files:
  `docs/network_report.md`, `docs/tools/latency_summary.py`,
  `docs/network_screenshots/.gitkeep`
- **Do not invent measurements or screenshots.** Use clearly marked placeholders
  `[SCREENSHOT: ...]` and `[RESULT: ...]` for anything that must be captured on the real machine.
- Write real explanations in simple English, 1-3 short paragraphs per section, adapted to SafeGo.
- Standard library only in the Python tool (`csv`, `statistics`, `argparse`). No new packages.

## Task

### PART 1 - report sections that need no backend data

`docs/network_report.md` with these sections:
1. **Overview and the system diagram** - ASCII diagram from `ARCHITECTURE.md` section 3.
2. **Client-server model** - who is the client and who is the server (mobile app, C# API,
   Supabase, Python).
3. **Application layer** - HTTP and REST; a table of ALL endpoints with method, path, request,
   status codes and JSON examples.
4. **Transport layer** - TCP, ports table (API 5000, Expo/Metro 8081, PostgreSQL 5432 and the
   Supabase pooler port), why HTTP uses TCP.
5. **IP addressing and LAN** - why a phone cannot use `localhost`, LAN IP, same Wi-Fi,
   `10.0.2.2` for the Android emulator, steps to find the IP (`ipconfig`) and how the app uses it.
6. **DNS** - how the Supabase hostname becomes an IP (`nslookup <host>`); `[RESULT]` placeholder.
7. **Security** - TLS/HTTPS to Supabase (`SSL Mode=Require`), why secrets are not in git,
   Row Level Security, CORS explained.
8. **Real-time communication** - polling every 5 seconds vs SignalR/WebSocket (Phase 7), pros and
   cons.
9. **Performance** - latency and throughput, how `backend/logs/latency.csv` is produced, and a
   table to fill with the output of `latency_summary.py` (`[RESULT]` placeholder).
10. **Packet capture with Wireshark** - step by step: choose the Wi-Fi interface, filter
    `http && tcp.port == 5000`, send `POST /api/journeys` from the app or Swagger, find the TCP
    3-way handshake SYN / SYN-ACK / ACK, the HTTP request and the HTTP 201 response. Explain what
    each part shows and add `[SCREENSHOT]` placeholders with a caption for each.
11. **Tools and commands used** - `ping`, `nslookup`, `netstat -ano | findstr 5000`, `curl`
    examples, Postman/Swagger.
12. **Conclusion**.

### PART 1 - latency_summary.py
- Reads `backend/logs/latency.csv` (columns: `timestampUtc,method,path,status,durationMs`;
  default path relative to the repo root, `--file` to override).
- Normalizes paths (journey IDs like `J-101` -> `{id}`).
- Prints a table per `"METHOD path"`: count, average, median, min, max, 95th percentile (ms).
- Clear message if the file is missing or empty.
- Self check: `python latency_summary.py --self-test`.

### PART 1 - screenshots folder
- Keep `docs/network_screenshots/.gitkeep`.
- Add one short README line inside the report explaining where screenshots go.

### PART 2 - finish the report
After Phase 7 is pushed to `main`:
- Run `python latency_summary.py` and replace the `[RESULT]` placeholders with the real table.
- Capture the Wireshark screenshots, save them in `docs/network_screenshots/`, and replace the
  `[SCREENSHOT]` placeholders with the file names and captions.
- Fill the `nslookup` `[RESULT]` placeholder.
- Replace every remaining placeholder, then re-read the report for correctness.

## Definition of done
At the end of Part 1, list exactly what you must capture manually and summarize the files changed.
At the end of Part 2, confirm that no `[SCREENSHOT]` or `[RESULT]` placeholder is left.

## After Cursor finishes (run in terminal)
Part 1:
```
git pull --rebase origin main
git add .
git commit -m "docs(network): report part 1 and latency tool"
git push origin main
```
Part 2:
```
git pull --rebase origin main
git add .
git commit -m "docs(network): finish report with real results"
git push origin main
```
Do not commit screenshots that contain secrets or personal data.
