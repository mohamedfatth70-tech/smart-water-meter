# Smart water meter (prototype)

A simulated water meter showing the data flow from device to dashboard.

    meter.py --MQTT (QoS 1)--> Mosquitto --> C# backend --> MongoDB --> dashboard

## Run (three terminals)
    docker compose up -d
    cd backend/Api && LEAK_WINDOW=5 dotnet run      # open the URL it prints
    cd meter && INTERVAL=5 uv run meter.py          # add LEAK=1 to simulate a leak

On PowerShell set variables first, e.g. `$env:INTERVAL=5`.

Tests: `dotnet run --project backend/Tests`

## Settings
Meter: MQTT_HOST, MQTT_PORT, METER_ID, INTERVAL, LEAK, BUFFER_FILE.
Backend: MQTT_HOST, MONGO_URL, LEAK_WINDOW. The dashboard shows meter M1.

## Requirements and verification
| ID | Requirement | How to verify |
|----|-------------|---------------|
| R1 | Send a reading every minute | Run without INTERVAL, check log |
| R2 | No readings lost in a network outage | `docker compose stop mqtt`, wait, start again |
| R3 | Reject invalid data | Unit tests |
| R4 | Continuous consumption raises a leak alarm | Unit tests, LEAK=1 |

## Design decisions and limits
- The meter keeps readings on disk until the broker acknowledges them.
- Duplicates are harmless: meter id plus time is the database key.
- Local test setup only: no authentication or TLS.
- The broker does not persist its queue across a broker restart.
