#!/usr/bin/env bash
# SafeGo - start the backend and the Expo app, then print the Python command.
# The laptop LAN IP is printed so the phone knows which API to call.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# Find the LAN IPv4 address.
LAN_IP=""
if command -v ip >/dev/null 2>&1; then
    LAN_IP="$(ip -4 route get 1.1.1.1 2>/dev/null |
        awk '{ for (i = 1; i <= NF; i++) if ($i == "src") { print $(i + 1); exit } }')"
fi
if [ -z "$LAN_IP" ] && command -v hostname >/dev/null 2>&1; then
    LAN_IP="$(hostname -I 2>/dev/null | awk '{ print $1 }')"
fi
if [ -z "$LAN_IP" ]; then
    LAN_IP="YOUR-LAN-IP"
fi

echo
echo "SafeGo - starting backend and mobile app"
echo
echo "Laptop LAN IP: $LAN_IP"
echo "Put this in mobile/.env: EXPO_PUBLIC_API_URL=http://$LAN_IP:5000"
echo

# Terminal 1: backend (Swagger at http://localhost:5000/swagger).
(cd "$ROOT/backend" && dotnet run --project src/SafeGo.Api) &
BACKEND_PID=$!

# Terminal 2: Expo app (scan the QR code with Expo Go).
(cd "$ROOT/mobile" && npx expo start) &
MOBILE_PID=$!

cleanup() {
    kill "$BACKEND_PID" "$MOBILE_PID" 2>/dev/null || true
}
trap cleanup EXIT INT TERM

echo "Backend PID: $BACKEND_PID | Expo PID: $MOBILE_PID"
echo "Press Ctrl+C to stop both."
echo
echo "Analysis (run when you need fresh charts):"
echo "  cd '$ROOT/analysis'"
echo "  pip install -r requirements.txt"
echo "  python run_analysis.py"
echo

wait
