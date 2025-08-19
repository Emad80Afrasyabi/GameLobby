### Features

- Single lobby with capacity 64, concurrency-safe across N pods
- Atomic Redis Lua script handles joins and closure
- REST endpoints with OpenAPI/Swagger
- Docker Compose with Redis and 3 API replicas

### API

- POST `api/lobby/join` body: `{ "playerId": "<optional>" }`
  - 200: `{ lobbyId, message }` with message "You have joined the lobby with ID N"
  - 409: when lobby is closed
- GET `api/lobby/{lobbyId}/status`

### Run (Docker)

```bash
docker compose -f compose.yaml up --build -d --scale api=3
# Open Swagger at http://localhost:5080/swagger (via Nginx gateway)
```

### Design Notes

- Redis keys: `cluster:created` (1 when closed), `lobby:current:id`, `lobby:seq`, `lobby:<id>:count`, `lobby:<id>:players`
- High concurrency is handled with a single Lua script executed atomically on Redis.

### Quick test

```bash
# Join (player id optional)
curl -s -X POST http://localhost:5080/api/lobby/join -H "Content-Type: application/json" -d '{"playerId":"p1"}'

# Check status
curl -s http://localhost:5080/api/lobby/1/status
```
