"""Simuleret vandmåler. Gemmer målinger på disk, indtil brokeren har kvitteret."""
import json, logging, os, random, time
from datetime import datetime, timezone
from pathlib import Path
import paho.mqtt.client as mqtt

HOST = os.getenv("MQTT_HOST", "localhost")
PORT = int(os.getenv("MQTT_PORT", "1883"))
METER = os.getenv("METER_ID", "M1")
INTERVAL = float(os.getenv("INTERVAL", "60"))
LEAK = os.getenv("LEAK", "0") == "1"
BUFFER = Path(os.getenv("BUFFER_FILE", "buffer.json"))

def reading():
    # Normalt forbrug har pauser; en lækage løber hele tiden
    liters = random.uniform(0.1, 0.5) if LEAK else random.choice([0, 0, random.uniform(0, 8)])
    return {"meterId": METER, "time": datetime.now(timezone.utc).isoformat(), "liters": round(liters, 2)}

def save(buffer):
    tmp = BUFFER.with_suffix(".tmp")
    tmp.write_text(json.dumps(buffer))
    tmp.replace(BUFFER)

def flush(client, buffer):
    while buffer and client.is_connected():
        info = client.publish(f"meters/{METER}", json.dumps(buffer[0]), qos=1)
        try:
            info.wait_for_publish(timeout=5)
        except (RuntimeError, ValueError) as error:
            logging.warning("Afsendelse fejlede: %s", error)
        if not info.is_published():
            break
        buffer.pop(0)
        save(buffer)

def main():
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(message)s")
    buffer = json.loads(BUFFER.read_text()) if BUFFER.exists() else []
    client = mqtt.Client(mqtt.CallbackAPIVersion.VERSION2)
    client.connect_async(HOST, PORT)
    client.loop_start()
    time.sleep(1)
    while True:
        buffer.append(reading())
        save(buffer)
        flush(client, buffer)
        logging.info("Venter på afsendelse: %d", len(buffer))
        time.sleep(INTERVAL)

if __name__ == "__main__":
    main()
