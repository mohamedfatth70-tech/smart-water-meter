"""End-to-end: MQTT -> backend -> MongoDB -> API. Kræver at hele systemet kører."""
import json, time, urllib.request, uuid
from datetime import datetime, timezone
import paho.mqtt.client as mqtt

meter = "IT-" + uuid.uuid4().hex[:8]
client = mqtt.Client(mqtt.CallbackAPIVersion.VERSION2)
client.connect("localhost", 1883)
client.loop_start()

def send(liters):
    message = {"meterId": meter, "time": datetime.now(timezone.utc).isoformat(), "liters": liters}
    client.publish(f"meters/{meter}", json.dumps(message), qos=1).wait_for_publish(5)

send(-5)   # ugyldig: må ikke gemmes
send(1.5)  # gyldig

stored = []
for _ in range(20):
    time.sleep(1)
    with urllib.request.urlopen(f"http://localhost:5000/api/meters/{meter}", timeout=5) as response:
        stored = [r["liters"] for r in json.load(response)["readings"]]
    if stored:
        break
client.loop_stop()
assert stored == [1.5], f"Forventede [1.5], fik {stored}"
print("OK   gyldig måling gemt, ugyldig afvist")
