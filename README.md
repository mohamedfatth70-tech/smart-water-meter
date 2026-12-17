# Smart water meter (prototype)

A simulated water meter showing the data flow from device to dashboard, including what happens when something fails. Built with AI assistance.

## Architecture

```mermaid
flowchart LR
    M[Meter<br>Python, disk buffer] -- MQTT QoS 1 --> B[Mosquitto]
    B --> A[C# backend<br>validation, leak rule]
    A --> D[(MongoDB)]
    A --> W[Web dashboard]
```

## Run
    docker compose up -d
    cd backend/Api && LEAK_WINDOW=5 dotnet run      # http://localhost:5000
    cd meter && INTERVAL=5 uv run meter.py          # add LEAK=1 to simulate a leak

With only .NET 9 installed, add `DOTNET_ROLL_FORWARD=Major` before `dotnet`.

## Tests
    dotnet run --project backend/Tests
    uv run --with "paho-mqtt>=2.0" tests/integration_test.py   # system must be running

## Requirements and results
| ID | Requirement | Verification | Result |
|----|-------------|--------------|--------|
| R1 | Send a reading every minute (configurable) | Default INTERVAL=60 | Run with 5 s interval |
| R2 | No readings lost in a broker outage | Stop and start the broker | Passed: 7 buffered, then sent |
| R3 | Reject invalid data | Unit and integration tests | Passed |
| R4 | Continuous consumption raises a leak alarm | Unit tests, LEAK=1 | Passed |

## Design decisions
- The meter keeps readings on disk until the broker acknowledges them.
- QoS 1 can deliver twice, so meter id plus time is the database key.
- The broker persists its queue, so it survives a restart.

## Limits and next steps
- No authentication or TLS yet (local test only).
- No alarm when a meter goes silent.
- Not load tested.
- No real hardware: an ESP32 with a flow sensor is the next step.
