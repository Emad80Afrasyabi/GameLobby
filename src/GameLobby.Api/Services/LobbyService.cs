using GameLobby.Api.Models;
using StackExchange.Redis;
using System.Linq;

namespace GameLobby.Api.Services
{
    public interface ILobbyService
    {
        Task<JoinLobbyResult> JoinLobbyAsync(string playerId, CancellationToken cancellationToken);
        Task<LobbyStatus?> GetLobbyStatusAsync(string lobbyId, CancellationToken cancellationToken);
    }

    public enum JoinLobbyStatus
    {
        Joined = 0,
        LobbyClosed = 1
    }

    public sealed class JoinLobbyResult
    {
        public JoinLobbyStatus Status { get; init; }
        public string? LobbyId { get; init; }
    }

    public sealed class LobbyService : ILobbyService
    {
        private const int LobbyCapacity = 64;

        private readonly IConnectionMultiplexer _redis;

        // Lua script for atomic join operation
        // Returns:
        //  -2 => cluster already created/closed
        //  >0 => joined lobby id (as integer)
        private const string JoinScript = @"
local playerId = ARGV[1]
local capacity = tonumber(ARGV[2])

-- global flags/ids
local clusterKey = 'cluster:created'
local currentLobbyKey = 'lobby:current:id'
local lobbySeqKey = 'lobby:seq'

-- if cluster already created, reject
if redis.call('GET', clusterKey) == '1' then
  return -2
end

-- resolve current lobby id, or create first one
local lobbyId = redis.call('GET', currentLobbyKey)
if not lobbyId then
  lobbyId = tostring(redis.call('INCR', lobbySeqKey))
  redis.call('SET', currentLobbyKey, lobbyId)
end

local countKey = 'lobby:' .. lobbyId .. ':count'
local playersKey = 'lobby:' .. lobbyId .. ':players'

local count = tonumber(redis.call('GET', countKey) or '0')

-- if already full, close cluster and reject
if count >= capacity then
  redis.call('SET', clusterKey, '1')
  return -2
end

-- if already a member, simply return lobby id
if redis.call('SISMEMBER', playersKey, playerId) == 1 then
  return tonumber(lobbyId)
end

-- add player and increment count
count = count + 1
if count > capacity then
  redis.call('SET', clusterKey, '1')
  return -2
end

redis.call('SADD', playersKey, playerId)
redis.call('SET', countKey, tostring(count))

-- if became full, close cluster
if count >= capacity then
  redis.call('SET', clusterKey, '1')
end

return tonumber(lobbyId)
";

        public LobbyService(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<JoinLobbyResult> JoinLobbyAsync(string playerId, CancellationToken cancellationToken)
        {
            var db = _redis.GetDatabase();

            var result = await db.ScriptEvaluateAsync(JoinScript,
                values: new RedisValue[] { playerId, LobbyCapacity },
                flags: CommandFlags.DemandMaster).ConfigureAwait(false);

            if (result.Resp2Type == ResultType.Integer)
            {
                var value = (long)result;
                if (value < 0)
                {
                    return new JoinLobbyResult { Status = JoinLobbyStatus.LobbyClosed };
                }

                return new JoinLobbyResult { Status = JoinLobbyStatus.Joined, LobbyId = value.ToString() };
            }

            // Fallback: treat non-integer results as closed
            return new JoinLobbyResult { Status = JoinLobbyStatus.LobbyClosed };
        }

        public async Task<LobbyStatus?> GetLobbyStatusAsync(string lobbyId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(lobbyId))
            {
                return null;
            }

            var db = _redis.GetDatabase();
            var countKey = $"lobby:{lobbyId}:count";
            var playersKey = $"lobby:{lobbyId}:players";
            var clusterKey = "cluster:created";

            var countTask = db.StringGetAsync(countKey);
            var playersTask = db.SetMembersAsync(playersKey);
            var clusterTask = db.StringGetAsync(clusterKey);

            await Task.WhenAll(countTask, playersTask, clusterTask);

            var countVal = countTask.Result;
            if (!countVal.HasValue)
            {
                return null;
            }

            int playerCount;
            if (long.TryParse(countVal.ToString(), out var parsed))
            {
                playerCount = (int)parsed;
            }
            else
            {
                playerCount = 0;
            }

            var players = playersTask.Result.Select(v => (string)v!).ToArray();
            var isClosed = clusterTask.Result.HasValue && clusterTask.Result.ToString() == "1";

            return new LobbyStatus
            {
                LobbyId = lobbyId,
                PlayerCount = playerCount,
                Capacity = LobbyCapacity,
                IsClosed = isClosed,
                Players = players
            };
        }
    }
}


