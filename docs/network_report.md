# SafeGo - Computer Networks Report

> Course: Computer Networks. Project: SafeGo (personal safety journey tracker).
> This report maps the SafeGo system to the Computer Networks concepts taught in the course.
> Measurements and screenshots that must be captured on the real machine are marked with
> `[RESULT: ...]` and `[SCREENSHOT: ...]` placeholders. They are filled in Part 2 after the
> backend latency middleware (Phase 7) is merged.
>
> Screenshots are stored in `docs/network_screenshots/`. Each screenshot file name is written
> next to its caption when the placeholder is replaced.

---

## 1. Overview and the system diagram

SafeGo is a 4-person university project: a mobile app that lets a user start a journey, share
live safety events (safe check, deviation, SOS) and view their journey history and data
insights. The system has four parts: a React Native app, a C# ASP.NET Core Web API, a hosted
Supabase PostgreSQL database, and a Python analysis job that produces chart images.

The mobile app only talks to the C# API. The API talks to Supabase over SQL and serves the
chart PNG files. Python reads Supabase directly and writes PNG files into the API's static
folder. This keeps one clear server entry point: the phone never sees database credentials.

```
                         Same Wi-Fi / LAN (HTTP, port 5000)
┌─────────────────────┐ ─────────────────────────────────► ┌───────────────────────────────┐
│  React Native App   │        REST + JSON                 │  C# ASP.NET Core API          │
│  (Expo Go on phone) │ ◄───────────────────────────────── │                               │
│                     │                                    │  Controllers (HTTP only)      │
│  Screens, theme,    │      GET /charts/*.png             │        │                      │
│  services/*.js      │ ◄───────────────────────────────── │  Services (use-cases)         │
└─────────────────────┘      (static files)                │        │            │         │
                                                           │  SafeGo.Core      Persistence │
                                                           │  (pure DSA)       (Npgsql)    │
                                                           └──────────────────────┬────────┘
                                                                                  │ SQL over TLS
                                                                                  ▼
                                                                    ┌──────────────────────────┐
                                                                    │  Supabase (PostgreSQL)   │
                                                                    └──────────────┬───────────┘
                                                                                   │ SQL (read)
                                                                    ┌──────────────▼───────────┐
                                  PNG files written to              │  Python analysis         │
                  backend/src/SafeGo.Api/wwwroot/charts/  ◄──────── │  pandas + matplotlib     │
                                                                    │  + seaborn               │
                                                                    └──────────────────────────┘
```

---

## 2. Client-server model

The **client** is the React Native app running in Expo Go on the student's phone. It sends
HTTP requests and renders JSON responses; it contains no business logic (sorting, filtering
and route finding happen on the server).

The **server** is the C# ASP.NET Core API running on the laptop and listening on port 5000.
It validates requests, runs the data structures (graph, queues, linked list, merge sort),
reads and writes Supabase, and serves chart images. Supabase and the Python job are support
services behind the server, not clients of the app.

The client is "thin" and the server is "fat": this is the classic two-tier client-server
model. One benefit is that the same API can later serve a web client without changing the
mobile app.

---

## 3. Application layer

SafeGo uses **HTTP/1.1** with **REST** conventions: resources are nouns, HTTP methods are
verbs, status codes describe the result, and bodies are JSON. The base address is
`http://<host>:5000`, and interactive documentation is at `/swagger`.

| Method | Path | Request | Success | Errors | Response example |
|---|---|---|---|---|---|
| GET | `/api/health` | none | 200 | - | `{"status":"ok"}` |
| GET | `/api/places` | none | 200 | - | `["Home","A","B","C","D","Uni"]` |
| POST | `/api/journeys` | `{userId,start,destination}` | 201 | 400 empty fields, 404 no route | `{"id":"J-101","route":["Home","B","D","Uni"],"etaMinutes":11,"status":"ACTIVE"}` |
| GET | `/api/journeys/{id}` | none | 200 | 404 | journey object |
| POST | `/api/journeys/{id}/events` | `{eventType,place?,note?}` | 202 | 400 bad type, 404 journey | `{"accepted":true}` |
| GET | `/api/journeys/{id}/timeline` | none | 200 | 404 | `[{"eventType":"SOS","priority":1,...}]` |
| GET | `/api/journeys?userId=&sort=&date=&place=` | query string | 200 | 400 | `[journey, ...]` |
| GET | `/api/dashboard/charts` | none | 200 | - | `{"generatedAt":"...","insights":[...],"charts":[...]}` |
| GET | `/charts/{file}.png` | none (static file) | 200 | 404 | PNG bytes |
| WS | `/hubs/alerts` (SignalR) | none | 101 Switching Protocols | - | live SOS message |

**Journey JSON**

```json
{
  "id": "J-101",
  "userId": "U-1",
  "start": "Home",
  "destination": "Uni",
  "route": ["Home", "B", "D", "Uni"],
  "etaMinutes": 11,
  "status": "ACTIVE",
  "createdAt": "2026-11-02T10:15:00Z"
}
```

**Timeline event JSON**

```json
{
  "eventType": "SOS",
  "priority": 1,
  "place": "D",
  "note": null,
  "timestamp": "2026-11-02T10:20:00Z"
}
```

**Dashboard JSON**

```json
{
  "generatedAt": "2026-11-02T10:00:00Z",
  "insights": ["SOS events peak between 22:00 and 23:00."],
  "charts": [
    { "name": "sos_per_hour", "title": "SOS events per hour", "url": "/charts/sos_per_hour.png" }
  ]
}
```

**Error JSON (all errors):** `{ "message": "No route found" }`

Status codes used: `200 OK` (read), `201 Created` (journey created), `202 Accepted` (event
queued), `400 Bad Request` (validation), `404 Not Found` (unknown journey or route),
`501 Not Implemented` (skeleton stubs).

---

## 4. Transport layer

HTTP runs over **TCP** because the app needs reliable, ordered delivery: a JSON body split
into TCP segments must arrive complete and in order, and lost packets are retransmitted.
UDP would be faster but could silently drop part of a request. A TCP connection starts with
the three-way handshake (SYN, SYN-ACK, ACK) seen in section 10.

| Service | Protocol | Port | Notes |
|---|---|---|---|
| SafeGo C# API | HTTP over TCP | 5000 | `http://<host>:5000`, LAN access |
| Expo / Metro bundler | HTTP + WebSocket | 8081 | Serves the JS bundle to Expo Go |
| Supabase PostgreSQL | PostgreSQL over TCP | 5432 | Direct database port |
| Supabase pooler (Supavisor) | PostgreSQL over TCP | 6543 (transaction) / 5432 (session) | Used by the API connection string |
| HTTPS (Supabase REST) | HTTPS over TCP | 443 | Not used by the app |

---

## 5. IP addressing and LAN

Every device on the Wi-Fi has a private IPv4 address (for example `192.168.1.5`). The phone
and the laptop must be on the **same Wi-Fi network** so they can reach each other directly.
The app cannot use `localhost` or `127.0.0.1`, because on the phone those addresses mean the
phone itself, not the laptop.

Steps to find the laptop address on Windows: run `ipconfig` and read the **IPv4 Address** of
the Wi-Fi adapter. Put it in `mobile/.env` as
`EXPO_PUBLIC_API_URL=http://192.168.1.5:5000` (never commit `.env`). The Android emulator has
a special alias, `http://10.0.2.2:5000`, that points back to the host machine. If the phone
cannot connect, allow inbound TCP 5000 in Windows Firewall for private networks.

[RESULT: paste the IPv4 address used during testing and the phone/emulator used]

---

## 6. DNS

The mobile app connects to the API by IP, so no DNS is needed for the app itself. DNS is used
when the C# API and the Python job connect to Supabase: the connection string contains a
host name (for example `<project-ref>.supabase.co`), and the resolver turns it into an IPv4 or
IPv6 address before the TCP connection to the pooler starts.

The command `nslookup <supabase-host>` prints the DNS server used and the resolved addresses.
This shows the DNS lookup step that happens before the TCP handshake to the database.

[RESULT: paste the nslookup output for the Supabase host]

---

## 7. Security

The connection from the API to Supabase uses **TLS** (`SSL Mode=Require` in the connection
string), so the SQL traffic is encrypted and cannot be read on the Wi-Fi. The database
password lives in user-secrets / `.env`, never in git: `.gitignore` excludes `.env` and
`appsettings.Development.json`.

**Row Level Security (RLS)** is enabled on every table. It blocks the public Supabase REST API
from reading rows; the C# backend connects with the owner role, so it still works. **CORS** is
a browser rule that decides which web origins may call the API; it is fully open in
development only, because a phone app does not send CORS headers but a browser test page does.

---

## 8. Real-time communication

The current app polls `GET /api/journeys/{id}` (and the timeline) every few seconds. Polling is
simple and works through any firewall, but it adds latency (up to one interval) and wastes
requests when nothing changes.

Phase 7 adds **SignalR** at `/hubs/alerts`: the server pushes an SOS message to connected
clients over a WebSocket. WebSockets keep one TCP connection open, so updates arrive
immediately and only when something happens. The cost is more server state (open connections)
and more complex reconnect handling. Polling stays as a fallback.

---

## 9. Performance

**Latency** is the time from sending a request to receiving the response; **throughput** is how
many requests the server completes per second. In Phase 7 a middleware measures each request
and appends a row to `backend/logs/latency.csv` with the columns
`timestampUtc,method,path,status,durationMs`.

The tool `docs/tools/latency_summary.py` reads that file, normalizes journey IDs
(`/api/journeys/J-101` becomes `/api/journeys/{id}`), and prints count, average, median, min,
max and 95th percentile per route. The 95th percentile matters because the average hides slow
outliers. Run it from the repository root with `python docs/tools/latency_summary.py`.

| Route | Count | Avg (ms) | Median (ms) | Min (ms) | Max (ms) | P95 (ms) |
|---|---|---|---|---|---|---|
| [RESULT: fill from latency_summary.py] | | | | | | |

---

## 10. Packet capture with Wireshark

1. Open Wireshark and select the active **Wi-Fi** interface, then start capture.
2. Apply the display filter `http && tcp.port == 5000` to hide unrelated traffic.
3. Trigger `POST /api/journeys` from the app, or from Swagger at `http://localhost:5000/swagger`.
4. Find the TCP **three-way handshake**: the client sends **SYN**, the server answers
   **SYN-ACK**, the client sends **ACK**. This proves a connection was opened before HTTP.
5. The next packet is the HTTP request `POST /api/journeys` with the JSON body; the response is
   `HTTP/1.1 201 Created` with the new journey JSON.
6. Stop the capture. Confirm the request and response appear in the same TCP stream
   (right-click a packet, "Follow > TCP Stream").

The handshake shows connection setup and the port numbers; the HTTP request shows the method,
path and headers; the 201 response shows the status line, `Content-Type: application/json` and
the created journey.

[SCREENSHOT: Wireshark capture showing SYN / SYN-ACK / ACK for port 5000 - caption "TCP three-way handshake to the SafeGo API"]

[SCREENSHOT: Wireshark capture showing POST /api/journeys and HTTP 201 response - caption "HTTP POST request and 201 Created response"]

[SCREENSHOT: Wireshark Follow TCP Stream view of the request and response - caption "Full HTTP conversation in one TCP stream"]

---

## 11. Tools and commands used

| Tool / command | Purpose |
|---|---|
| `ipconfig` | Find the laptop IPv4 address for `mobile/.env` |
| `ping <lan-ip>` | Check that the phone/laptop can reach each other on the LAN |
| `nslookup <supabase-host>` | Show DNS resolution of the Supabase host |
| `netstat -ano \| findstr :5000` | Check which process is listening on port 5000 |
| `curl http://localhost:5000/api/health` | Quick check that the API is up |
| `curl -X POST http://localhost:5000/api/journeys -H "Content-Type: application/json" -d "{\"userId\":\"U-1\",\"start\":\"Home\",\"destination\":\"Uni\"}"` | Create a journey from the terminal |
| `python docs/tools/latency_summary.py` | Summarise latency from `latency.csv` |
| Swagger / Postman | Send requests with a UI and inspect responses |
| Wireshark | Capture packets and inspect TCP/HTTP |

---

## 12. Conclusion

SafeGo demonstrates the main Computer Networks layers in one small system: a mobile client
talks to an HTTP/REST server over TCP on the LAN, the server reaches a hosted PostgreSQL
database through DNS and TLS, and a Python job produces static charts that the server delivers
over HTTP. Security is handled with TLS, RLS and secrets outside git; performance is measured
from real request latency; and real-time alerts use SignalR/WebSocket on top of the same
network. The packet capture and latency evidence in this report connect the design to what
actually happens on the wire.
