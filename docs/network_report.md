# SafeGo - Computer Networks Report

> Course: Computer Networks. Project: SafeGo (personal safety journey tracker).
> This report maps the SafeGo system to the Computer Networks concepts taught in the course.
> All measurements and packet captures in this report were taken on the real system
> (development laptop, 10 December 2026) and are not estimated.
>
> Screenshots are stored in `docs/network_screenshots/`; each caption names its file.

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
queued), `400 Bad Request` (validation), `404 Not Found` (unknown journey or route) and
`101 Switching Protocols` (SignalR WebSocket upgrade).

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

**Result (10 Dec 2026):** The laptop used the `Wi-Fi` interface with IPv4 **`192.168.88.12`**
(gateway `192.168.88.1`), and the API listened on `0.0.0.0:5000`. The latency capture in section 9
was sent from the laptop to `http://localhost:5000`; a phone on the same Wi-Fi uses
`EXPO_PUBLIC_API_URL=http://192.168.88.12:5000`. The Android emulator alias is
`http://10.0.2.2:5000`. No physical phone was used for the latency capture.

---

## 6. DNS

The mobile app connects to the API by IP, so no DNS is needed for the app itself. DNS is used
when the C# API and the Python job connect to Supabase: the connection string contains a
host name (for example `<project-ref>.supabase.co`), and the resolver turns it into an IPv4 or
IPv6 address before the TCP connection to the pooler starts.

The command `nslookup <supabase-host>` prints the DNS server used and the resolved addresses.
This shows the DNS lookup step that happens before the TCP handshake to the database.

**Result (10 Dec 2026).** The project database host resolved like this:

```text
C:\> nslookup db.daivwvplvdglmzpkstwx.supabase.co
Server:  UnKnown
Address:  192.168.88.1

Name:    db.daivwvplvdglmzpkstwx.supabase.co
Address:  2406:da18:1f7e:b100:0:f8f1:7642:c758
```

The direct database host returned **only an IPv6 address**, and the laptop's Wi-Fi had no route
to it (`Test-NetConnection` to port 5432 failed). The backend therefore used the **Session
pooler**, whose host resolved to IPv4 addresses and connected successfully:

```text
C:\> nslookup aws-1-ap-southeast-1.pooler.supabase.com
Server:  UnKnown
Address:  192.168.88.1

Name:    pool-tcp-apse11-e760037-4cda240f562bd9b2.elb.ap-southeast-1.amazonaws.com
Addresses:  3.1.167.181
            13.213.241.248
            54.179.210.0
Aliases:  aws-1-ap-southeast-1.pooler.supabase.com
```

This is a useful real example of DNS returning both address families: the same Supabase project
was unreachable over IPv6 from this LAN but reachable over IPv4 through the pooler.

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

Phase 7 uses **SignalR** at `/hubs/alerts` (implemented as `AlertsHub` + `AlertService`): the
server pushes an SOS message to connected clients over a WebSocket. WebSockets keep one TCP
connection open, so updates arrive immediately and only when something happens. The cost is more
server state (open connections) and more complex reconnect handling. Polling stays as a fallback.

---

## 9. Performance

**Latency** is the time from sending a request to receiving the response; **throughput** is how
many requests the server completes per second. A latency middleware (`LatencyLoggingMiddleware`)
measures each request and appends a row to `backend/logs/latency.csv` with the columns
`timestampUtc,method,path,status,durationMs`. The file is created on the first request and
`/swagger` and `/charts` requests are skipped.

The tool `docs/tools/latency_summary.py` reads that file, normalizes journey IDs
(`/api/journeys/J-101` becomes `/api/journeys/{id}`), and prints count, average, median, min,
max and 95th percentile per route. The 95th percentile matters because the average hides slow
outliers. Run it from the repository root with `python docs/tools/latency_summary.py`.

**Result (10 Dec 2026, 163 real requests on the development laptop, API connected to Supabase,
including the 3 requests captured for the Wireshark section):**

| Route | Count | Avg (ms) | Median (ms) | Min (ms) | Max (ms) | P95 (ms) |
|---|---|---|---|---|---|---|
| GET /api/health | 9 | 0.2 | 0.2 | 0.1 | 0.3 | 0.3 |
| GET /api/places | 8 | 0.2 | 0.2 | 0.1 | 0.2 | 0.2 |
| GET /api/dashboard/charts | 8 | 0.7 | 0.6 | 0.5 | 1.1 | 1.1 |
| POST /api/journeys | 13 | 189.9 | 113.1 | 108.3 | 1058.8 | 505.7 |
| GET /api/journeys/{id} | 12 | 1.1 | 0.3 | 0.1 | 9.6 | 4.9 |
| GET /api/journeys | 17 | 0.3 | 0.3 | 0.2 | 0.9 | 0.7 |
| POST /api/journeys/{id}/events | 72 | 0.6 | 0.2 | 0.1 | 13.7 | 1.3 |
| GET /api/journeys/{id}/timeline | 24 | 96.6 | 0.4 | 0.1 | 1144.7 | 142.6 |

Two values stand out for a good reason. `POST /api/journeys` normally takes about 113 ms
(median) because it waits for the `INSERT` to Supabase in Singapore before answering. Its average
is higher only because the very first POST after the API started took 1058.8 ms while the request
path was being JIT-compiled; the wire capture in section 10 shows exactly that cold request.
`POST /api/journeys/{id}/events` takes under 1 ms because it only enqueues the event and returns
`202`; the background worker does the database write afterwards. The timeline average is pulled up
by the first cold read (1144.7 ms, all events fetched from the database); once the in-memory linked
list is warm, reads take about 0.4 ms. This is why the median and the 95th percentile are reported
next to the average.

---

## 10. Packet capture with Wireshark

1. Open Wireshark and select the capture interface. When the client and the API run on the same
   laptop (`curl` or Swagger to `http://localhost:5000`), Windows sends the traffic over the
   **loopback** interface, so the capture is taken on **Adapter for loopback traffic capture**.
   When the request comes from a phone or from the Android emulator, take the capture on the
   **Wi-Fi** interface instead and use `http://192.168.88.12:5000` or `http://10.0.2.2:5000`.
2. Apply the display filter `tcp.port == 5000` to hide unrelated traffic.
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

**Capture 1 - TCP three-way handshake to the SafeGo API.** Real capture taken on the loopback
adapter. Frame 1 is `SYN` from `127.0.0.1:53871` to `127.0.0.1:5000`, frame 2 is `SYN, ACK`
from the API back to the client, and frame 3 is the final `ACK` that completes the connection.
The following ACK/FIN packets belong to the closing of that connection and to the next request.

![TCP three-way handshake to the SafeGo API](network_screenshots/01-tcp-handshake.png)

*Screenshot file: `docs/network_screenshots/01-tcp-handshake.png`*

**Capture 2 - HTTP POST request and 201 Created response.** The same capture filtered to the
HTTP messages: frame 4 is `POST /api/journeys HTTP/1.1` with a JSON body, and frame 8 is the
reply `HTTP/1.1 201 Created` with `Content-Type: application/json`. The timestamps show the
request at 0.0003 s and the response at about 1.064 s. This was the first POST after the API
started, so JIT warm-up made it slower than the 113 ms median measured in section 9.

![HTTP POST request and 201 Created response](network_screenshots/02-http-post-201.png)

*Screenshot file: `docs/network_screenshots/02-http-post-201.png`*

**Capture 3 - the same conversation as one TCP stream.** After right-clicking the POST packet
and choosing **Follow > TCP Stream**, Wireshark reassembles the request and the response into one
readable conversation (505 bytes, 1 turn). The client request line, the `Host: localhost:5000`
header and the JSON body `{"userId":"U-1","start":"A","destination":"C"}` appear on top, and the
server reply `HTTP/1.1 201 Created`, `Content-Type: application/json` and the created journey
`J-114` follow below. This proves that the request and the response belong to the same TCP
connection.

![Full HTTP conversation in one TCP stream](network_screenshots/03-follow-stream.png)

*Screenshot file: `docs/network_screenshots/03-follow-stream.png`*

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
