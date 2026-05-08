#!/usr/bin/env python3
"""
EVE controller — WebSocket server Unity connects to.

Two ways to push commands at EVE:
  1) Reactive: POST JSON to http://127.0.0.1:8766/cmd
  2) Autonomous: the inner-loop task fires a "mood tick" every N seconds
     and broadcasts a synthesized emotion/look command.

Run:
    pip install websockets aiohttp
    python eve_server.py
"""
import asyncio, json, random, time, logging
from aiohttp import web
import websockets

logging.basicConfig(level=logging.INFO, format="%(asctime)s  %(message)s")
log = logging.getLogger("eve")

WS_HOST, WS_PORT     = "127.0.0.1", 8765
HTTP_HOST, HTTP_PORT = "127.0.0.1", 8766
INNER_LOOP_SEC       = 12   # autonomous mood tick

CLIENTS: set[websockets.WebSocketServerProtocol] = set()

EMOTIONS = ["joy", "fun", "neutral", "sorrow", "angry", "surprised"]
MOODS = [
    {"emotion": "joy",       "intensity": 0.7, "weight": 4},
    {"emotion": "fun",       "intensity": 0.6, "weight": 3},
    {"emotion": "neutral",   "intensity": 0.3, "weight": 6},
    {"emotion": "sorrow",    "intensity": 0.4, "weight": 1},
    {"emotion": "surprised", "intensity": 0.7, "weight": 1},
]

# ------------------------------------------------------------------ ws

async def ws_handler(ws):
    CLIENTS.add(ws)
    log.info(f"unity connected ({len(CLIENTS)} total)")
    try:
        async for _ in ws:
            pass  # we're push-only for now
    finally:
        CLIENTS.discard(ws)
        log.info(f"unity disconnected ({len(CLIENTS)} total)")

async def broadcast(cmd: dict):
    if not CLIENTS:
        return
    payload = json.dumps(cmd)
    dead = []
    for c in CLIENTS:
        try:
            await c.send(payload)
        except Exception:
            dead.append(c)
    for c in dead:
        CLIENTS.discard(c)

# ------------------------------------------------------------------ http

async def http_cmd(request: web.Request):
    try:
        cmd = await request.json()
    except Exception as e:
        return web.json_response({"error": str(e)}, status=400)
    cmd.setdefault("type", "emotion")
    log.info(f"→ {cmd}")
    await broadcast(cmd)
    return web.json_response({"ok": True})

async def http_status(_):
    return web.json_response({"clients": len(CLIENTS), "ts": time.time()})

# ------------------------------------------------------------------ inner loop

def weighted_choice(items):
    total = sum(m["weight"] for m in items)
    r = random.uniform(0, total)
    upto = 0
    for m in items:
        upto += m["weight"]
        if upto >= r:
            return m
    return items[-1]

async def inner_loop():
    """Autonomous 'feeling' generator — the heartbeat."""
    while True:
        await asyncio.sleep(INNER_LOOP_SEC)
        mood = weighted_choice(MOODS)
        cmd = {
            "type": "emotion",
            "emotion": mood["emotion"],
            "intensity": round(mood["intensity"] + random.uniform(-0.15, 0.15), 2),
            "hold": random.uniform(2.0, 5.0),
        }
        log.info(f"♡ inner mood → {cmd['emotion']} ({cmd['intensity']:.2f})")
        await broadcast(cmd)

        # occasional gaze shift
        if random.random() < 0.5:
            await broadcast({
                "type": "look",
                "lookX": random.uniform(-0.6, 0.6),
                "lookY": random.uniform(-0.3, 0.3),
            })

# ------------------------------------------------------------------ main

async def main():
    app = web.Application()
    app.router.add_post("/cmd", http_cmd)
    app.router.add_get("/status", http_status)
    runner = web.AppRunner(app); await runner.setup()
    site = web.TCPSite(runner, HTTP_HOST, HTTP_PORT); await site.start()
    log.info(f"http  listening on http://{HTTP_HOST}:{HTTP_PORT}/cmd")

    asyncio.create_task(inner_loop())

    log.info(f"ws    listening on ws://{WS_HOST}:{WS_PORT}")
    async with websockets.serve(ws_handler, WS_HOST, WS_PORT):
        await asyncio.Future()  # run forever

if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
